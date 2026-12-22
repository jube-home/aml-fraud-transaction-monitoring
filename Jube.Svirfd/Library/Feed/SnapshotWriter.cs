/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MessagePack;
using MessagePack.Formatters;
using MessagePack.Resolvers;
using Svirfd.Index;
using Svirfd.Store;

namespace Svirfd.Feed
{
    /// <summary>
    /// Writes a snapshot in the feed's format without ever holding it in memory twice. The bytes are what
    /// <c>MessagePackSerializer.Serialize(FeedCodec.ToDto(s), FeedCodec.Options)</c> writes: the same MessagePack map, inside the same
    /// LZ4 block array (an array of an extension that lists each block's uncompressed length, then the compressed blocks), so every
    /// existing reader reads it. What differs is the route there. The serializer flattens every table into arrays and buffers the whole
    /// uncompressed payload (a gigabyte for the live index) before it compresses a byte; this writes each table's entries straight into
    /// the writer and compresses a small chunk at a time, setting each compressed block aside in a spool file because the header that
    /// precedes them has to list every block's length. Memory is the chunk, the block lengths and a copy buffer, whatever the index size.
    /// </summary>
    public static class SnapshotWriter
    {
        /// <summary>Uncompressed bytes per block: under the large-object threshold, so a chunk and its compressed block never reach the large heap.</summary>
        public const int ChunkSize = 80_000;

        private const sbyte Lz4BlockArrayCode = 98;

        private static readonly MessagePackSerializerOptions plain =
            FeedCodec.Options.WithCompression(MessagePackCompression.None);

        /// <summary>Compresses one chunk the way the library does a whole payload (extension 99: the length, then the LZ4 block).</summary>
        private static readonly MessagePackSerializerOptions blockOptions = MessagePackSerializerOptions.Standard
            .WithResolver(CompositeResolver.Create([new ChunkFormatter()], [StandardResolver.Instance]))
            .WithCompression(MessagePackCompression.Lz4Block).WithCompressionMinLength(64);

        internal sealed class Chunk(byte[] buffer, int length)
        {
            public readonly byte[] Buffer = buffer;
            public readonly int Length = length;
        }

        internal sealed class ChunkFormatter : IMessagePackFormatter<Chunk?>
        {
            public void Serialize(ref MessagePackWriter writer, Chunk? value, MessagePackSerializerOptions options)
            {
                writer.WriteRaw(value!.Buffer.AsSpan(0, value.Length));
            }

            public Chunk Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
            {
                throw new NotSupportedException();
            }
        }

        /// <summary>The uncompressed stream, cut into blocks as it is written; each compressed block goes to the spool.</summary>
        private sealed class BlockSink(Stream spool) : IBufferWriter<byte>
        {
            private readonly byte[] chunk = new byte[ChunkSize];
            private readonly ArrayBufferWriter<byte> scratch = new(ChunkSize + 1024);
            private readonly byte[] literal = new byte[80];
            private byte[]? big;
            private int used;

            public readonly List<int> Uncompressed = [];
            public readonly List<int> Compressed = [];

            public void Advance(int count)
            {
                if (big is not null)
                {
                    var data = big.AsSpan(0, count);
                    big = null;
                    Append(data);
                    return;
                }

                used += count;
            }

            public Memory<byte> GetMemory(int sizeHint = 0)
            {
                if (sizeHint > ChunkSize)
                {
                    // A value larger than a chunk (a very long string): written aside and then fed through in pieces.
                    big = new byte[sizeHint];
                    return big;
                }

                if (used >= ChunkSize || ChunkSize - used < Math.Max(sizeHint, 1))
                {
                    Cut();
                }

                return chunk.AsMemory(used);
            }

            public Span<byte> GetSpan(int sizeHint = 0)
            {
                return GetMemory(sizeHint).Span;
            }

            private void Append(ReadOnlySpan<byte> data)
            {
                while (!data.IsEmpty)
                {
                    var room = ChunkSize - used;
                    var n = Math.Min(room, data.Length);
                    data[..n].CopyTo(chunk.AsSpan(used));
                    used += n;
                    data = data[n..];
                    if (used == ChunkSize)
                    {
                        Cut();
                    }
                }
            }

            private void Cut()
            {
                if (used == 0)
                {
                    return;
                }

                var block = Compress(chunk, used, scratch, literal);
                spool.Write(block);
                Uncompressed.Add(used);
                Compressed.Add(block.Length);
                used = 0;
            }

            public void Finish()
            {
                Cut();
            }
        }

        /// <summary>
        /// One LZ4 block (the raw block format, as inside the library's extension) for the first <paramref name="length"/> bytes. The result is
        /// a span of <paramref name="scratch"/>, valid until the next call, so a snapshot's worth of blocks allocates nothing per block.
        /// </summary>
        private static ReadOnlySpan<byte> Compress(byte[] buffer, int length, ArrayBufferWriter<byte> scratch,
            byte[] literal)
        {
            if (length < 64)
            {
                // Below the minimum the library stores the bytes as they are; as an LZ4 block that is a token and the literals.
                var at = 0;
                if (length >= 15)
                {
                    literal[at++] = 0xF0;
                    literal[at++] = (byte)(length - 15);
                }
                else
                {
                    literal[at++] = (byte)(length << 4);
                }

                buffer.AsSpan(0, length).CopyTo(literal.AsSpan(at));
                return literal.AsSpan(0, at + length);
            }

            scratch.Clear();
            var w = new MessagePackWriter(scratch);
            MessagePackSerializer.Serialize(ref w, new Chunk(buffer, length), blockOptions);
            w.Flush();
            var packed = scratch.WrittenSpan;
            var reader = new MessagePackReader(scratch.WrittenMemory);
            var header = reader.ReadExtensionFormatHeader();
            if (header.TypeCode != 99)
            {
                throw new InvalidOperationException("The block compressor wrote an unexpected extension type.");
            }

            var start = (int)reader.Consumed;
            var inner = new MessagePackReader(scratch.WrittenMemory.Slice(start, (int)header.Length));
            var uncompressed = inner.ReadInt32();
            return uncompressed != length
                ? throw new InvalidOperationException("The block compressor changed the length.")
                : packed.Slice(start + (int)inner.Consumed, (int)header.Length - (int)inner.Consumed);
        }

        /// <summary>
        /// Writes <paramref name="s"/> to <paramref name="output"/>. <paramref name="spool"/> is a stream (a temporary file) that holds
        /// the compressed blocks until their lengths are known; it is read back from its start, so it must be readable and seekable.
        /// </summary>
        public static void Write(Snapshot s, string attribution, string licenceUrl, Stream output, Stream spool)
        {
            var sink = new BlockSink(spool);
            var writer = new MessagePackWriter(sink);
            WriteSnapshot(ref writer, s, attribution, licenceUrl);
            writer.Flush();
            sink.Finish();
            spool.Flush();

            // The header: the array of the length list and the blocks, the list as one extension.
            var head = new ArrayBufferWriter<byte>(64 + sink.Uncompressed.Count * 6);
            var hw = new MessagePackWriter(head);
            hw.WriteArrayHeader(sink.Uncompressed.Count + 1);
            var lengths = new ArrayBufferWriter<byte>(sink.Uncompressed.Count * 5);
            var lw = new MessagePackWriter(lengths);
            foreach (var n in sink.Uncompressed)
            {
                lw.Write(n);
            }

            lw.Flush();
            hw.WriteExtensionFormatHeader(new ExtensionHeader(Lz4BlockArrayCode, (uint)lengths.WrittenCount));
            hw.WriteRaw(lengths.WrittenSpan);
            hw.Flush();
            output.Write(head.WrittenSpan);

            spool.Position = 0;
            var copy = new byte[ChunkSize + ChunkSize / 255 + 16];
            var frame = new ArrayBufferWriter<byte>(8);
            foreach (var n in sink.Compressed)
            {
                frame.Clear();
                var fw = new MessagePackWriter(frame);
                fw.WriteBinHeader(n);
                fw.Flush();
                output.Write(frame.WrittenSpan);
                spool.ReadExactly(copy, 0, n);
                output.Write(copy, 0, n);
            }
        }

        /// <summary>The uncompressed MessagePack the snapshot is written as, for a test that holds it to the serializer's bytes.</summary>
        internal static void WriteUncompressed(Snapshot s, string attribution, string licenceUrl,
            IBufferWriter<byte> into)
        {
            var w = new MessagePackWriter(into);
            WriteSnapshot(ref w, s, attribution, licenceUrl);
            w.Flush();
        }

        private static void WriteSnapshot(ref MessagePackWriter w, Snapshot s, string attribution, string licenceUrl)
        {
            // The properties of SnapshotDto, in its order; a test compares the uncompressed result with the serializer's.
            w.WriteMapHeader(27);
            Key(ref w, "Version");
            w.Write(FeedCodec.Version);
            Key(ref w, "MinReaderVersion");
            w.Write(FeedCodec.MinReaderVersion);
            Key(ref w, "Attribution");
            w.Write(attribution);
            Key(ref w, "LicenceUrl");
            w.Write(licenceUrl);
            Key(ref w, "LastSeq");
            w.Write(s.LastSeq);
            Key(ref w, "LoadedAt");
            MessagePackSerializer.Serialize(ref w, s.LoadedAt, plain);
            Key(ref w, "RoutingAsOf");
            MessagePackSerializer.Serialize(ref w, s.RoutingAsOf, plain);
            Key(ref w, "RegistryAsOf");
            MessagePackSerializer.Serialize(ref w, s.RegistryAsOf, plain);
            Key(ref w, "Routes4");
            Table(ref w, s.Routes4);
            Key(ref w, "Routes6");
            Table(ref w, s.Routes6);
            Key(ref w, "Delegations4");
            Table(ref w, s.Delegations4);
            Key(ref w, "Delegations6");
            Table(ref w, s.Delegations6);
            Key(ref w, "Ptr4");
            Table(ref w, s.Ptr4);
            Key(ref w, "Ptr6");
            Table(ref w, s.Ptr6);
            Key(ref w, "Lists4");
            Table(ref w, s.Lists4);
            Key(ref w, "Lists6");
            Table(ref w, s.Lists6);
            Key(ref w, "Roas4");
            Table(ref w, s.Roas4);
            Key(ref w, "Roas6");
            Table(ref w, s.Roas6);
            Key(ref w, "Measured4");
            Table(ref w, s.Measured4);
            Key(ref w, "Density4");
            Table(ref w, s.Density4);
            Key(ref w, "Observed4");
            Table(ref w, s.Observed4);
            Key(ref w, "Observed6");
            Table(ref w, s.Observed6);
            Key(ref w, "AsnNames");
            MessagePackSerializer.Serialize(ref w, s.AsnNames, plain);
            Key(ref w, "ObservedAsns");
            MessagePackSerializer.Serialize(ref w, s.ObservedAsns, plain);
            Key(ref w, "CountryPrior");
            MessagePackSerializer.Serialize(ref w, s.CountryPrior, plain);
            Key(ref w, "Vantages");
            MessagePackSerializer.Serialize(ref w, s.Vantages, plain);
            Key(ref w, "CityCoords");
            MessagePackSerializer.Serialize(ref w,
                s.CityCoords.ToDictionary(kv => kv.Key, kv => new[] { kv.Value.Lat, kv.Value.Lon },
                    StringComparer.Ordinal), plain);
        }

        private static void Key(ref MessagePackWriter w, string name)
        {
            w.Write(name);
        }

        private static void Table<T>(ref MessagePackWriter w, PrefixTable<uint, T> t)
        {
            w.WriteMapHeader(3);
            Key(ref w, "Nets");
            w.WriteArrayHeader(t.Count);
            foreach (var (net, _, _) in t.Entries())
            {
                w.Write(net);
            }

            Lens(ref w, t.Entries().Select(e => e.Len), t.Count);
            Values(ref w, t.Entries().Select(e => e.Value), t.Count);
        }

        private static void Table<T>(ref MessagePackWriter w, PrefixTable<UInt128, T> t)
        {
            w.WriteMapHeader(4);
            Key(ref w, "Hi");
            w.WriteArrayHeader(t.Count);
            foreach (var (net, _, _) in t.Entries())
            {
                w.Write((ulong)(net >> 64));
            }

            Key(ref w, "Lo");
            w.WriteArrayHeader(t.Count);
            foreach (var (net, _, _) in t.Entries())
            {
                w.Write((ulong)net);
            }

            Lens(ref w, t.Entries().Select(e => e.Len), t.Count);
            Values(ref w, t.Entries().Select(e => e.Value), t.Count);
        }

        private static void Lens(ref MessagePackWriter w, IEnumerable<int> lens, int count)
        {
            Key(ref w, "Lens");
            w.WriteBinHeader(count);
            var part = new byte[512];
            var n = 0;
            foreach (var len in lens)
            {
                part[n++] = (byte)len;
                if (n != part.Length)
                {
                    continue;
                }

                w.WriteRaw(part.AsSpan());
                n = 0;
            }

            w.WriteRaw(part.AsSpan(0, n));
        }

        private static void Values<T>(ref MessagePackWriter w, IEnumerable<T> values, int count)
        {
            Key(ref w, "Values");
            w.WriteArrayHeader(count);
            var formatter = plain.Resolver.GetFormatterWithVerify<T>();
            foreach (var value in values)
            {
                formatter.Serialize(ref w, value, plain);
            }
        }
    }
}