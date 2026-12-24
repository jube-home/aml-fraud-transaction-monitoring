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
using System.Threading;
using System.Threading.Tasks;
using MessagePack;
using MessagePack.Formatters;
using MessagePack.Resolvers;

namespace Svirfd.Feed
{
    /// <summary>
    /// Reads a snapshot file the way <see cref="SnapshotWriter"/> writes it, without holding it whole. The serializer reads the whole
    /// compressed file, decompresses it into one buffer the size of the payload and only then builds the tables, so reading a snapshot
    /// costs the index plus a payload's worth (and the buffers it rents stay pooled). This reads the LZ4 block array one block at a
    /// time, keeps a window of about a megabyte of decompressed bytes and builds each table's arrays element by element. Files from
    /// the old writer (which wrote the payload as one block) read too, but cost their one block. The result is the same
    /// <see cref="SnapshotDto"/> the serializer builds, and is unchanged for readers that use the serializer.
    /// </summary>
    public static class SnapshotReader
    {
        private const int Ahead = 1 << 20;

        private const int StartCapacity = 1 << 16;

        private const int MaxDepth = 64;

        private static readonly MessagePackSerializerOptions plain =
            FeedCodec.Options.WithCompression(MessagePackCompression.None);

        private static readonly MessagePackSerializerOptions blockOptions = MessagePackSerializerOptions.Standard
            .WithResolver(CompositeResolver.Create([new RawFormatter()], [StandardResolver.Instance]))
            .WithCompression(MessagePackCompression.Lz4Block);

        /// <summary>What a block decompresses to, taken whole out of the reader the library hands over.</summary>
        internal sealed class Raw(byte[] bytes)
        {
            public readonly byte[] Bytes = bytes;
        }

        internal sealed class RawFormatter : IMessagePackFormatter<Raw?>
        {
            public void Serialize(ref MessagePackWriter writer, Raw? value, MessagePackSerializerOptions options)
            {
                throw new NotSupportedException();
            }

            public Raw Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
            {
                return new Raw(reader.ReadRaw(reader.Sequence.Length - reader.Consumed).ToArray());
            }
        }

        /// <summary>Where the uncompressed bytes come from: block after block, or the stream as it is when the file is not compressed.</summary>
        private abstract class Source
        {
            public abstract byte[]? Next();

            /// <summary>Decompressed bytes not yet handed out, or -1 when the source cannot say.</summary>
            public virtual long Pending { get; protected set; } = -1;
        }

        private sealed class PlainSource(Stream input, byte[] first, int firstLength) : Source
        {
            private bool given;

            public override byte[]? Next()
            {
                if (!given)
                {
                    given = true;
                    return [.. first.AsSpan(0, firstLength)];
                }

                var buffer = new byte[SnapshotWriter.ChunkSize];
                var n = input.Read(buffer, 0, buffer.Length);
                return n == 0 ? null : n == buffer.Length ? buffer : [.. buffer.AsSpan(0, n)];
            }
        }

        private sealed class BlockSource(Stream input, List<int> lengths) : Source
        {
            private int next;

            public override long Pending { get; protected set; } = lengths.Sum(static n => (long)n);

            public override byte[]? Next()
            {
                if (next >= lengths.Count)
                {
                    return null;
                }

                var size = ReadBinHeader(input);
                if (size > MaxBlockBytes || lengths[next] > 255L * size + 16)
                {
                    throw new InvalidDataException("A snapshot block declares a size it cannot have.");
                }

                var compressed = new byte[size];
                input.ReadExactly(compressed);
                Pending -= lengths[next];
                return Decompress(compressed, lengths[next++]);
            }
        }

        private const int MaxBlockBytes = 1 << 28;
        private const int MaxBlocks = 100_000;
        private const long MaxUncompressedBytes = 1L << 31;
        private const int MaxEntries = 100_000_000;

        private static uint ReadBinHeader(Stream s)
        {
            var b = s.ReadByte();
            return b switch
            {
                0xc4 => (uint)s.ReadByte(),
                0xc5 => ReadBig(s, 2),
                0xc6 => ReadBig(s, 4),
                _ => throw new InvalidDataException($"Snapshot block is not a MessagePack binary (byte {b:X2}).")
            };
        }

        private static uint ReadBig(Stream s, int bytes)
        {
            Span<byte> b = stackalloc byte[4];
            s.ReadExactly(b[..bytes]);
            uint v = 0;
            for (var i = 0; i < bytes; i++)
            {
                v = (v << 8) | b[i];
            }

            return v;
        }

        /// <summary>One block through the library's own LZ4 decoder, by wrapping it as the extension the library reads for a single block.</summary>
        private static byte[] Decompress(byte[] block, int uncompressed)
        {
            var scratch = new ArrayBufferWriter<byte>(block.Length + 16);
            var w = new MessagePackWriter(scratch);
            var lengthBytes = new ArrayBufferWriter<byte>(8);
            var lw = new MessagePackWriter(lengthBytes);
            lw.Write(uncompressed);
            lw.Flush();
            w.WriteExtensionFormatHeader(new ExtensionHeader(99, (uint)(lengthBytes.WrittenCount + block.Length)));
            w.WriteRaw(lengthBytes.WrittenSpan);
            w.WriteRaw(block);
            w.Flush();
            var raw = MessagePackSerializer.Deserialize<Raw>(scratch.WrittenMemory, blockOptions).Bytes;
            return raw.Length != uncompressed
                ? throw new InvalidDataException("A snapshot block decompressed to the wrong length.")
                : raw;
        }

        /// <summary>The block lengths and the stream positioned at the first block, or null when the file is not an LZ4 block array.</summary>
        private static Source Open(Stream input)
        {
            var first = new byte[1];
            if (input.Read(first, 0, 1) == 0)
            {
                throw new EndOfStreamException("The snapshot file is empty.");
            }

            var b = first[0];
            if (b is not (>= 0x90 and <= 0x9f or 0xdc or 0xdd))
            {
                return new PlainSource(input, first, 1);
            }

            var count = b <= 0x9f ? b & 0xf : (int)ReadBig(input, b == 0xdc ? 2 : 4);
            var e = input.ReadByte();
            long len = e switch
            {
                >= 0xd4 and <= 0xd8 => 1 << (e - 0xd4),
                0xc7 => input.ReadByte(),
                0xc8 => ReadBig(input, 2),
                0xc9 => ReadBig(input, 4),
                _ => throw new InvalidDataException($"Snapshot is not an LZ4 block array (byte {e:X2}).")
            };

            if (input.ReadByte() != 98)
            {
                throw new InvalidDataException("Snapshot is not an LZ4 block array.");
            }

            if (count is < 1 or > MaxBlocks || len is < 0 or > MaxBlocks * 5)
            {
                throw new InvalidDataException("The snapshot declares more blocks than it can have.");
            }

            var list = new byte[len];
            input.ReadExactly(list);
            var r = new MessagePackReader(list);
            var lengths = new List<int>(count - 1);
            while (!r.End)
            {
                lengths.Add(r.ReadInt32());
            }

            if (lengths.Any(static n => n <= 0) || lengths.Sum(static n => (long)n) > MaxUncompressedBytes)
            {
                throw new InvalidDataException("The snapshot declares a size it cannot have.");
            }

            return lengths.Count != count - 1
                ? throw new InvalidDataException("Snapshot block list does not match its blocks.")
                : new BlockSource(input, lengths);
        }

        /// <summary>The decompressed bytes not yet read, as a sequence that grows at the back and is trimmed at the front.</summary>
        private sealed class Window(Source source, CancellationToken ct)
        {
            private sealed class Seg : ReadOnlySequenceSegment<byte>
            {
                public Seg(ReadOnlyMemory<byte> memory, long runningIndex)
                {
                    Memory = memory;
                    RunningIndex = runningIndex;
                }

                public void Link(Seg next)
                {
                    Next = next;
                }
            }

            private Seg? first;
            private Seg? last;
            private int firstOffset;
            private long available;
            private bool ended;

            private bool Pull()
            {
                if (ended)
                {
                    return false;
                }

                ct.ThrowIfCancellationRequested();
                var block = source.Next();
                if (block is null)
                {
                    ended = true;
                    return false;
                }

                var seg = new Seg(block, last is null ? 0 : last.RunningIndex + last.Memory.Length);
                if (last is null)
                {
                    first = last = seg;
                    firstOffset = 0;
                }
                else
                {
                    last.Link(seg);
                    last = seg;
                }

                available += block.Length;
                return true;
            }

            /// <summary>Decompressed bytes still to come, in the window and behind it, or -1 when the source cannot say.</summary>
            public long Remaining => source.Pending < 0 ? -1 : available + source.Pending;

            public void Ensure(long ahead)
            {
                while (available < ahead && Pull())
                {
                    continue;
                }
            }

            private ReadOnlySequence<byte> Sequence =>
                first is null
                    ? ReadOnlySequence<byte>.Empty
                    : new ReadOnlySequence<byte>(first, firstOffset, last!, last!.Memory.Length);

            private void Advance(long consumed)
            {
                available -= consumed;
                var left = consumed + firstOffset;
                while (first is not null && left >= first.Memory.Length)
                {
                    left -= first.Memory.Length;
                    var drop = first;
                    first = (Seg?)drop.Next;
                    if (first is null)
                    {
                        last = null;
                    }
                }

                firstOffset = (int)left;
            }

            /// <summary>Reads one value with <paramref name="read"/>, topping the window up first and retrying with more when the value is larger than what was there.</summary>
            public T Read<T>(ReadFunc<T> read)
            {
                var ahead = (long)Ahead;
                while (true)
                {
                    Ensure(ahead);
                    var more = !ended;
                    var reader = new MessagePackReader(Sequence);
                    try
                    {
                        var value = read(ref reader);
                        Advance(reader.Consumed);
                        return value;
                    }
                    catch (Exception ex) when (more && (ex is EndOfStreamException ||
                                                        ex.InnerException is EndOfStreamException))
                    {
                        ahead *= 4;
                        if (ahead > 1L << 31)
                        {
                            throw;
                        }
                    }
                }
            }
        }

        private delegate T ReadFunc<out T>(ref MessagePackReader reader);

        private static T One<T>(Window w)
        {
            var f = plain.Resolver.GetFormatterWithVerify<T>();
            return w.Read((ref r) => f.Deserialize(ref r, plain));
        }

        private static int Count(Window w, bool map)
        {
            return w.Read((ref r) => Header(ref r, map));
        }

        /// <summary>
        /// An array or map header by hand: the reader's own refuses a count larger than the bytes it was handed, and this reader is handed a
        /// window, not the file.
        /// </summary>
        private static int Header(ref MessagePackReader r, bool map)
        {
            var code = r.NextCode;
            var fix = map ? MessagePackCode.MinFixMap : MessagePackCode.MinFixArray;
            var max = map ? MessagePackCode.MaxFixMap : MessagePackCode.MaxFixArray;
            if (code >= fix && code <= max)
            {
                return map ? r.ReadMapHeader() : r.ReadArrayHeader();
            }

            if (code != (map ? MessagePackCode.Map16 : MessagePackCode.Array16) &&
                code != (map ? MessagePackCode.Map32 : MessagePackCode.Array32))
            {
                throw new InvalidDataException(
                    $"Expected {(map ? "a map" : "an array")} in the snapshot, found {code:X2}.");
            }

            var width = code == (map ? MessagePackCode.Map16 : MessagePackCode.Array16) ? 2 : 4;
            Span<byte> b = stackalloc byte[5];
            r.ReadRaw(1 + width).CopyTo(b);
            uint v = 0;
            for (var i = 1; i <= width; i++)
            {
                v = (v << 8) | b[i];
            }

            return v > int.MaxValue
                ? throw new MessagePackSerializationException($"The snapshot declares {v} entries.")
                : (int)v;
        }

        /// <summary>
        /// How many slots to allocate for a declared count. Every entry takes at least a byte, so a count above what is left to read is
        /// refused; a source that cannot say what is left gets a capped start and the caller grows from there. Memory follows the data
        /// that was really read, not the number the file claims. A count that passes the check is allocated exactly: the check bounds it by
        /// the file's own decompressed size, which no real table exceeds, and growing by doubling would copy the big tables and double
        /// their peak.
        /// </summary>
        private static int Capacity(Window w, int n)
        {
            var left = w.Remaining;
            return left < 0
                ? Math.Min(n, StartCapacity)
                : n > left || n > MaxEntries
                    ? throw new MessagePackSerializationException(
                        $"The snapshot declares {n} entries and has {left} bytes left.")
                    : n;
        }

        private static void Room<T>(ref T[] a, int need, int n)
        {
            if (need > a.Length)
            {
                System.Array.Resize(ref a, (int)Math.Min(n, Math.Max(need, a.Length * 2L)));
            }
        }

        private static T[] Array<T>(Window w)
        {
            var n = Count(w, false);
            var f = plain.Resolver.GetFormatterWithVerify<T>();
            var a = new T[Capacity(w, n)];
            for (var i = 0; i < n; i++)
            {
                Room(ref a, i + 1, n);
                a[i] = w.Read((ref r) => f.Deserialize(ref r, plain));
            }

            return a;
        }

        private static uint[] UInts(Window w)
        {
            var n = Count(w, false);
            var a = new uint[Capacity(w, n)];
            for (var i = 0; i < n;)
            {
                var take = Math.Min(4096, n - i);
                var from = i;
                Room(ref a, i + take, n);
                var into = a;
                w.Read((ref r) =>
                {
                    for (var j = 0; j < take; j++)
                    {
                        into[from + j] = r.ReadUInt32();
                    }

                    return 0;
                });
                i += take;
            }

            return a;
        }

        private static ulong[] ULongs(Window w)
        {
            var n = Count(w, false);
            var a = new ulong[Capacity(w, n)];
            for (var i = 0; i < n;)
            {
                var take = Math.Min(4096, n - i);
                var from = i;
                Room(ref a, i + take, n);
                var into = a;
                w.Read((ref r) =>
                {
                    for (var j = 0; j < take; j++)
                    {
                        into[from + j] = r.ReadUInt64();
                    }

                    return 0;
                });
                i += take;
            }

            return a;
        }

        /// <summary>The length bytes: a binary of one byte per entry (what the serializer writes for a byte array), or an array of numbers.</summary>
        private static byte[] ByteArray(Window w)
        {
            var type = w.Read((ref r) => r.NextMessagePackType);
            if (type != MessagePackType.Binary)
            {
                return Array<byte>(w);
            }

            // One bin header, then its bytes: the header is looked at first so the window can be topped up to the whole run.
            var size = w.Read((ref r) =>
            {
                var peek = r.CreatePeekReader();
                return peek.ReadBytes()!.Value.Length;
            });
            w.Ensure(size + 16);
            return w.Read((ref r) => r.ReadBytes()!.Value.ToArray());
        }

        private static Table4<T> Table4<T>(Window w)
        {
            var t = new Table4<T>();
            var n = Count(w, true);
            for (var i = 0; i < n; i++)
            {
                switch (One<string>(w))
                {
                    case "Nets": t.Nets = UInts(w); break;
                    case "Lens": t.Lens = ByteArray(w); break;
                    case "Values": t.Values = Array<T>(w); break;
                    default: Skip(w); break;
                }
            }

            return t;
        }

        private static Table6<T> Table6<T>(Window w)
        {
            var t = new Table6<T>();
            var n = Count(w, true);
            for (var i = 0; i < n; i++)
            {
                switch (One<string>(w))
                {
                    case "Hi": t.Hi = ULongs(w); break;
                    case "Lo": t.Lo = ULongs(w); break;
                    case "Lens": t.Lens = ByteArray(w); break;
                    case "Values": t.Values = Array<T>(w); break;
                    default: Skip(w); break;
                }
            }

            return t;
        }

        private static Dictionary<TKey, TValue> Dictionary<TKey, TValue>(Window w) where TKey : notnull
        {
            var n = Count(w, true);
            var d = new Dictionary<TKey, TValue>(Math.Min(Capacity(w, n), StartCapacity));
            var fk = plain.Resolver.GetFormatterWithVerify<TKey>();
            var fv = plain.Resolver.GetFormatterWithVerify<TValue>();
            for (var i = 0; i < n; i++)
            {
                var (k, v) = w.Read((ref r) => (fk.Deserialize(ref r, plain), fv.Deserialize(ref r, plain)));
                d[k] = v;
            }

            return d;
        }

        /// <summary>A value this reader does not know (a table a newer writer added), passed over one element at a time.</summary>
        // ReSharper disable once ParameterOnlyUsedForPreconditionCheck.Local
        private static void Skip(Window w, int depth = 0)
        {
            if (depth >= MaxDepth)
            {
                throw new MessagePackSerializationException($"The snapshot nests deeper than {MaxDepth} levels.");
            }

            var (kind, n) = w.Read((ref r) =>
            {
                // ReSharper disable once SwitchStatementHandlesSomeKnownEnumValuesWithDefault
                switch (r.NextMessagePackType)
                {
                    case MessagePackType.Array:
                        return (1, r.ReadArrayHeader());
                    case MessagePackType.Map:
                        return (2, r.ReadMapHeader());
                    default:
                        r.Skip();
                        return (0, 0);
                }
            });
            for (long i = 0; i < (long)n * (kind == 2 ? 2 : 1); i++)
            {
                Skip(w, depth + 1);
            }
        }

        public static SnapshotDto Read(Stream input)
        {
            return Read(input, CancellationToken.None);
        }

        private static SnapshotDto Read(Stream input, CancellationToken ct)
        {
            var window = new Window(Open(input), ct);
            var dto = new SnapshotDto();
            var n = Count(window, true);
            for (var i = 0; i < n; i++)
            {
                switch (One<string>(window))
                {
                    case "Version": dto.Version = One<int>(window); break;
                    case "MinReaderVersion": dto.MinReaderVersion = One<int>(window); break;
                    case "Attribution": dto.Attribution = One<string>(window); break;
                    case "LicenceUrl": dto.LicenceUrl = One<string>(window); break;
                    case "LastSeq": dto.LastSeq = One<long>(window); break;
                    case "LoadedAt": dto.LoadedAt = One<DateTime>(window); break;
                    case "RoutingAsOf": dto.RoutingAsOf = One<DateTime?>(window); break;
                    case "RegistryAsOf": dto.RegistryAsOf = One<DateTime?>(window); break;
                    case "Routes4": dto.Routes4 = Table4<Store.RouteInfo>(window); break;
                    case "Routes6": dto.Routes6 = Table6<Store.RouteInfo>(window); break;
                    case "Delegations4": dto.Delegations4 = Table4<Store.DelegationInfo>(window); break;
                    case "Delegations6": dto.Delegations6 = Table6<Store.DelegationInfo>(window); break;
                    case "Ptr4": dto.Ptr4 = Table4<Store.PtrInfo>(window); break;
                    case "Ptr6": dto.Ptr6 = Table6<Store.PtrInfo>(window); break;
                    case "Lists4": dto.Lists4 = Table4<Store.ListEntry[]>(window); break;
                    case "Lists6": dto.Lists6 = Table6<Store.ListEntry[]>(window); break;
                    case "Roas4": dto.Roas4 = Table4<Store.RoaInfo[]>(window); break;
                    case "Roas6": dto.Roas6 = Table6<Store.RoaInfo[]>(window); break;
                    case "Measured4": dto.Measured4 = Table4<Store.MeasuredInfo>(window); break;
                    case "Density4": dto.Density4 = Table4<Store.DensityInfo>(window); break;
                    case "Observed4": dto.Observed4 = Table4<Store.ObservedInfo>(window); break;
                    case "Observed6": dto.Observed6 = Table6<Store.ObservedInfo>(window); break;
                    case "AsnNames": dto.AsnNames = Dictionary<long, Store.AsnInfo>(window); break;
                    case "ObservedAsns": dto.ObservedAsns = Dictionary<long, Store.ObservedAsnInfo>(window); break;
                    case "CountryPrior": dto.CountryPrior = Dictionary<string, Store.CityInfo>(window); break;
                    case "Vantages": dto.Vantages = Dictionary<string, Store.VantageInfo>(window); break;
                    case "CityCoords": dto.CityCoords = Dictionary<string, double[]>(window); break;
                    default: Skip(window); break;
                }
            }

            return dto;
        }

        /// <summary>
        /// Reads off the caller's thread. Cancelling stops the read between blocks and, because a read blocked on a stalled connection
        /// does not look at a token, disposes <paramref name="input"/> to break it: the stream is not usable afterwards.
        /// </summary>
        public static async Task<SnapshotDto> ReadAsync(Stream input, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            await using var abort = ct.Register(static s => ((Stream)s!).Dispose(), input);
            try
            {
                // WaitAsync lets the caller go at once even if the read thread is still unwinding.
                return await Task.Run(() => Read(input, ct), ct).WaitAsync(ct);
            }
            catch (Exception ex) when (ct.IsCancellationRequested && ex is not OperationCanceledException)
            {
                throw new OperationCanceledException(ct);
            }
        }
    }
}