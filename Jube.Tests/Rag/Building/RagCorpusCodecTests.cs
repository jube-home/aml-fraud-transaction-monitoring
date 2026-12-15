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
using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.Rag.Building;
using Jube.Rag.Building.Models;
using Jube.Rag.Chunking;
using MessagePack;
using Xunit;

namespace Jube.Test.Rag.Building
{
    [Trait("Category", "Unit")]
    public sealed class RagCorpusCodecTests
    {
        private static RagPayloadRow Row(string content = "the content", float[]? vector = null, int startLine = 1)
        {
            return new RagPayloadRow
            {
                Hash = Hashing.Md5Hex(content),
                ParentHash = null,
                CategoryId = 2,
                KindId = 10,
                RoutingDomainId = 4,
                SourceRoute = "Jube.Sample > Widget",
                StartLine = startLine,
                EndLine = startLine + 3,
                QualifiedName = "A.B",
                Content = content,
                EmbeddingStateId = (byte)(vector is null ? RagEmbeddingState.Pending : RagEmbeddingState.Embedded),
                Embedding = vector is null ? null : RagHalfVector.Encode(vector)
            };
        }

        private static RagCorpusSourceFile CorpusFile(params RagPayloadRow[] rows)
        {
            return new RagCorpusSourceFile
            {
                FormatVersion = RagCorpusCodec.FormatVersion,
                SourceFile = "Jube.Sample/Widget.cs",
                SourceHash = new string('e', 64),
                Dimensions = RagTestVectors.Width,
                Rows = [.. rows]
            };
        }

        [Fact]
        public void AFileIsReadBackWithItsHeaderAndEveryRowAndVectorExactlyAsWritten()
        {
            var vector = RagTestVectors.EdgeVector();
            var embedded = Row(vector: vector);
            var pending = Row("other content", startLine: 9);

            var read = RagCorpusCodec.ReadFile(RagCorpusCodec.WriteFile(CorpusFile(embedded, pending)));

            read.FormatVersion.Should().Be(RagCorpusCodec.FormatVersion);
            read.SourceFile.Should().Be("Jube.Sample/Widget.cs");
            read.SourceHash.Should().Be(new string('e', 64));
            read.Dimensions.Should().Be(RagTestVectors.Width);
            read.Rows.Should().HaveCount(2);
            read.Rows[0].Should().BeEquivalentTo(embedded);
            read.Rows[1].Should().BeEquivalentTo(pending);
            RagHalfVector.Decode(read.Rows[0].Embedding!).Should().Equal(vector);
            read.Rows[1].Embedding.Should().BeNull();
        }

        [Fact]
        public void ManyRowsRoundTripInOrder()
        {
            var rows = Enumerable.Range(0, 50).Select(i => Row("x" + i, startLine: i)).ToArray();

            var read = RagCorpusCodec.ReadFile(RagCorpusCodec.WriteFile(CorpusFile(rows)));

            read.Rows.Select(r => r.Hash).Should().Equal(rows.Select(r => r.Hash));
            read.Rows.Select(r => r.StartLine).Should().Equal(rows.Select(r => r.StartLine));
        }

        [Fact]
        public void TheSameFileAlwaysSerialisesToTheSameBytes()
        {
            var vector = RagTestVectors.Vector(3);

            RagCorpusCodec.WriteFile(CorpusFile(Row(vector: vector)))
                .Should().Equal(RagCorpusCodec.WriteFile(CorpusFile(Row(vector: vector))));
        }

        [Fact]
        public void AVectorTakesTwoBytesADimensionAndTheFileIsNotCompressed()
        {
            var text = string.Join(' ', Enumerable.Repeat("a long and rather repetitive sentence about archives", 200));

            var plain = RagCorpusCodec.WriteFile(CorpusFile(Row(text)));
            var withVector = RagCorpusCodec.WriteFile(CorpusFile(Row(text, RagTestVectors.Vector(5))));

            plain.Length.Should().BeGreaterThan(text.Length);
            (withVector.Length - plain.Length).Should()
                .BeInRange(2 * RagTestVectors.Width, 2 * RagTestVectors.Width + 8);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void AFileOfAnotherFormatVersionIsRejected(int formatVersion)
        {
            var file = CorpusFile(Row());
            file.FormatVersion = formatVersion;

            var act = () => RagCorpusCodec.ReadFile(RagCorpusCodec.WriteFile(file));

            act.Should().Throw<InvalidDataException>();
        }

        [Fact]
        public void AFileWithNoSourcePathOrARowWithNoHashIsRejected()
        {
            var noSource = CorpusFile(Row());
            noSource.SourceFile = "";
            var noHash = CorpusFile(new RagPayloadRow { Hash = "" });

            var withoutSource = () => RagCorpusCodec.ReadFile(RagCorpusCodec.WriteFile(noSource));
            var withoutHash = () => RagCorpusCodec.ReadFile(RagCorpusCodec.WriteFile(noHash));

            withoutSource.Should().Throw<InvalidDataException>();
            withoutHash.Should().Throw<InvalidDataException>();
        }

        [Fact]
        public void ATruncatedFileOrAFileOfThePerChunkLayoutIsRejected()
        {
            var bytes = RagCorpusCodec.WriteFile(CorpusFile(Row(vector: RagTestVectors.Vector(2))));
            var legacy = MessagePackSerializer.Serialize(new[] { Row() });

            var truncated = () => RagCorpusCodec.ReadFile(bytes[..(bytes.Length / 2)]);
            var perChunk = () => RagCorpusCodec.ReadFile(legacy);

            truncated.Should().Throw<Exception>();
            perChunk.Should().Throw<Exception>();
        }
    }
}