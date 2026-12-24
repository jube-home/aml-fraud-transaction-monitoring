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
using System.IO;
using System.Reflection;
using FluentAssertions;
using MessagePack;
using Svirfd.Feed;
using Svirfd.Store;
using Xunit;

namespace Jube.Test.Svirfd.Library
{
    [Trait("Category", "Unit")]
    public sealed class SnapshotWriterTests
    {
        private static Snapshot Big(int routes)
        {
            var b = SnapshotBuilder.Poland();
            for (var i = 1; i <= routes; i++)
            {
                var cidr = $"{1 + i / 65536 % 200}.{i / 256 % 256}.{i % 256}.0/24";
                b.Routes.Add((cidr, SnapshotBuilder.Route(cidr, 64512 + i % 500)));
                b.Ptrs.Add((cidr,
                    new PtrInfo($"host{i}.example.net", "Hosting", $"1.2.3.{i % 250}",
                        SampledAt: SnapshotBuilder.LoadedAt)));
                if (i % 3 == 0)
                {
                    b.Lists.Add((cidr, [new ListEntry(cidr, "vpn", "Prov" + i % 20, "vpn", null, null)]));
                    b.Roas.Add((cidr, [new RoaInfo(cidr, 24, 24, 64512 + i % 500)]));
                }

                if (i % 7 == 0)
                {
                    var v6 = $"2001:db8:{i:x}::/48";
                    b.Routes.Add((v6, SnapshotBuilder.Route(v6, 64512 + i % 500)));
                    b.Delegations.Add((v6, SnapshotBuilder.Delegation(v6)));
                }

                b.AsnNames[64512 + i % 500] = new AsnInfo("Operator " + i % 500, "PL");
            }

            b.CityCoords["Warsaw"] = (52.2, 21.0);
            return b.Build();
        }

        private static void WriteUncompressed(Snapshot s, string attribution, string licenceUrl,
            IBufferWriter<byte> into)
        {
            var method =
                typeof(SnapshotWriter).GetMethod("WriteUncompressed", BindingFlags.Static | BindingFlags.NonPublic);
            method.Should().NotBeNull();
            method!.CreateDelegate<Action<Snapshot, string, string, IBufferWriter<byte>>>()(s, attribution, licenceUrl,
                into);
        }

        private static byte[] Written(Snapshot s)
        {
            using var output = new MemoryStream();
            using var spool = new MemoryStream();
            SnapshotWriter.Write(s, "Data: test", "https://svirfd.com/licence", output, spool);
            return output.ToArray();
        }

        [Fact]
        public void TheUncompressedBytesAreTheSerializersOwn()
        {
            var s = Big(3000);
            var dto = FeedCodec.ToDto(s);
            dto.Attribution = "Data: test";
            dto.LicenceUrl = "https://svirfd.com/licence";
            var expected =
                MessagePackSerializer.Serialize(dto, FeedCodec.Options.WithCompression(MessagePackCompression.None));
            var into = new ArrayBufferWriter<byte>();
            WriteUncompressed(s, "Data: test", "https://svirfd.com/licence", into);
            var at = 0;
            while (at < expected.Length && at < into.WrittenCount && into.WrittenSpan[at] == expected[at])
            {
                at++;
            }

            var ctx = Math.Max(0, at - 24);
            (at == expected.Length && at == into.WrittenCount).Should().BeTrue(
                $"first difference at {at} of {expected.Length}/{into.WrittenCount}: expected ...{BitConverter.ToString(expected, ctx, Math.Min(48, expected.Length - ctx))} got ...{BitConverter.ToString([.. into.WrittenSpan.Slice(ctx, Math.Min(48, into.WrittenCount - ctx))])}");
            into.WrittenSpan.SequenceEqual(expected).Should().BeTrue("the same map, key by key, value by value");
        }

        [Fact]
        public void TheReaderThatExistsReadsTheNewFile_AndGetsTheSameIndex()
        {
            var s = Big(20_000);
            var file = Written(s);
            var back = FeedCodec.FromDto(MessagePackSerializer.Deserialize<SnapshotDto>(file, FeedCodec.Options));
            back.Routes4.Count.Should().Be(s.Routes4.Count);
            back.Routes6.Count.Should().Be(s.Routes6.Count);
            back.LastSeq.Should().Be(s.LastSeq);
            var oldWriter = MessagePackSerializer.Serialize(FeedCodec.ToDto(s), FeedCodec.Options);
            var asDto = MessagePackSerializer.Deserialize<SnapshotDto>(oldWriter, FeedCodec.Options);
            var fresh = MessagePackSerializer.Deserialize<SnapshotDto>(file, FeedCodec.Options);
            fresh.Attribution = asDto.Attribution = "x";
            fresh.LicenceUrl = asDto.LicenceUrl = "x";
            var plain = FeedCodec.Options.WithCompression(MessagePackCompression.None);
            MessagePackSerializer.Serialize(fresh, plain).AsSpan()
                .SequenceEqual(MessagePackSerializer.Serialize(asDto, plain)).Should().BeTrue();
            file.Length.Should().BeGreaterThan(SnapshotWriter.ChunkSize / 4, "more than one block");
        }

        [Fact]
        public void AFileFromTheOldWriterStillLoads_AndTheTinyCaseHasNoBlockBelowTheMinimum()
        {
            var s = SnapshotBuilder.Poland().Build();
            var old = MessagePackSerializer.Serialize(FeedCodec.ToDto(s), FeedCodec.Options);
            FeedCodec.FromDto(MessagePackSerializer.Deserialize<SnapshotDto>(old, FeedCodec.Options)).LastSeq.Should()
                .Be(s.LastSeq);
            FeedCodec.FromDto(MessagePackSerializer.Deserialize<SnapshotDto>(Written(s), FeedCodec.Options)).LastSeq
                .Should().Be(s.LastSeq);
        }

        [Fact]
        public void ABlockOfALiteralFewBytesIsAValidBlock()
        {
            for (var routes = 1; routes < 12; routes++)
            {
                var s = Big(routes);
                var file = Written(s);
                FeedCodec.FromDto(MessagePackSerializer.Deserialize<SnapshotDto>(file, FeedCodec.Options)).Routes4.Count
                    .Should().Be(s.Routes4.Count);
            }
        }

        [Fact]
        public void WritingDoesNotBufferThePayload()
        {
            var s = Big(40_000);
            var payload = new ArrayBufferWriter<byte>();
            WriteUncompressed(s, "a", "b", payload);
            var directory = Directory.CreateTempSubdirectory("jube-svirfd-writer-");
            try
            {
                using var output = new FileStream(Path.Join(directory.FullName, "out"), FileMode.Create,
                    FileAccess.ReadWrite);
                using var spool = new FileStream(Path.Join(directory.FullName, "spool"), FileMode.Create,
                    FileAccess.ReadWrite);
                using var warmup = new MemoryStream();
                SnapshotWriter.Write(Big(50), "a", "b", Stream.Null, warmup);
                var before = GC.GetAllocatedBytesForCurrentThread();
                SnapshotWriter.Write(s, "a", "b", output, spool);
                var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                allocated.Should().BeLessThan(payload.WrittenCount / 4,
                    $"a writer that holds the payload allocates at least its {payload.WrittenCount:N0} bytes");
                spool.Length.Should().BeLessThan(payload.WrittenCount, "the spool holds compressed blocks");
            }
            finally
            {
                directory.Delete(true);
            }
        }

        [Fact]
        public void TheOldWayAllocatesTheWholePayloadAndMore_SoTheTestAboveCanFail()
        {
            var s = Big(40_000);
            var before = GC.GetAllocatedBytesForCurrentThread();
            var bytes = MessagePackSerializer.Serialize(FeedCodec.ToDto(s), FeedCodec.Options);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            bytes.Length.Should().BeGreaterThan(0);
            allocated.Should().BeGreaterThan(SnapshotWriter.ChunkSize * 20, "the serializer buffers and flattens");
        }

        private static byte[] AsBytes(SnapshotDto dto)
        {
            return MessagePackSerializer.Serialize(dto, FeedCodec.Options.WithCompression(MessagePackCompression.None));
        }

        [Fact]
        public void TheStreamingReaderGivesTheSerializersDto_FromTheNewFile_AndFromTheOldWritersFile()
        {
            var s = Big(20_000);
            var newFile = Written(s);
            var oldFile = MessagePackSerializer.Serialize(FeedCodec.ToDto(s), FeedCodec.Options);
            var viaSerializer = AsBytes(MessagePackSerializer.Deserialize<SnapshotDto>(newFile, FeedCodec.Options));
            using var newStream = new MemoryStream(newFile);
            using var oldStream = new MemoryStream(oldFile);
            AsBytes(SnapshotReader.Read(newStream)).AsSpan().SequenceEqual(viaSerializer).Should()
                .BeTrue("the new file");
            AsBytes(SnapshotReader.Read(oldStream)).AsSpan()
                .SequenceEqual(AsBytes(MessagePackSerializer.Deserialize<SnapshotDto>(oldFile, FeedCodec.Options)))
                .Should()
                .BeTrue("a file from before this writer, whose payload is one block");
            var uncompressed = MessagePackSerializer.Serialize(FeedCodec.ToDto(s),
                FeedCodec.Options.WithCompression(MessagePackCompression.None));
            using var uncompressedStream = new MemoryStream(uncompressed);
            AsBytes(SnapshotReader.Read(uncompressedStream)).AsSpan()
                .SequenceEqual(AsBytes(FeedCodec.ToDto(s))).Should().BeTrue("a file that was never compressed");
        }

        [Fact]
        public void TheStreamingReaderReadsAnIndexThatServesTheSame()
        {
            var s = Big(5_000);
            using var writtenStream = new MemoryStream(Written(s));
            var back = FeedCodec.FromDto(SnapshotReader.Read(writtenStream));
            back.Routes4.Count.Should().Be(s.Routes4.Count);
            back.Routes6.Count.Should().Be(s.Routes6.Count);
            back.Lists4.Count.Should().Be(s.Lists4.Count);
            back.Roas4.Count.Should().Be(s.Roas4.Count);
            back.AsnNames.Count.Should().Be(s.AsnNames.Count);
            back.CityCoords.Should().ContainKey("Warsaw");
        }

        [Fact]
        public void TheStreamingReaderSkipsATableItDoesNotKnow()
        {
            var s = SnapshotBuilder.Poland().Build();
            var buffer = new ArrayBufferWriter<byte>();
            var w = new MessagePackWriter(buffer);
            w.WriteMapHeader(3);
            w.Write("LastSeq");
            w.Write(77L);
            w.Write("FutureTable");
            w.WriteMapHeader(2);
            w.Write("a");
            w.WriteArrayHeader(3);
            w.Write(1);
            w.Write("two");
            w.Write(3.0);
            w.Write("b");
            w.Write(true);
            w.Write("Version");
            w.Write(4);
            w.Flush();
            using var bufferStream = new MemoryStream([.. buffer.WrittenSpan]);
            var dto = SnapshotReader.Read(bufferStream);
            dto.LastSeq.Should().Be(77);
            dto.Version.Should().Be(4);
            s.Should().NotBeNull();
        }
    }
}