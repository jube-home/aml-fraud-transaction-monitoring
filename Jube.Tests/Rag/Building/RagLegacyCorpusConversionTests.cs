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

using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.Rag.Building;
using Jube.Rag.Building.Legacy.Models;
using Jube.Rag.Building.Models;
using Jube.Rag.Chunking;
using Jube.Rag.Chunking.Models;
using MessagePack;
using Xunit;

namespace Jube.Test.Rag.Building
{
    [Trait("Category", "Unit")]
    public sealed class RagLegacyCorpusConversionTests
    {
        private static readonly MessagePackSerializerOptions legacyFormat =
            MessagePackSerializerOptions.Standard.WithCompression(MessagePackCompression.Lz4Block);

        private static readonly float[] vector = [0.5f, -0.25f, 0.125f, 1f, -1f, 0.75f, 0f, 0.0625f];

        private static RenderedChunk Chunk(string source, string content)
        {
            return new RenderedChunk(source, "Doc", "Document", "Guide", "Section", "n", "q",
                Hashing.Md5Hex(content), null, content, 1, 2, true);
        }

        private static string WriteLegacyDirectory(RagCorpusSandbox sandbox, string source, RenderedChunk chunk,
            float[] embedding)
        {
            var directory = Path.Combine(sandbox.CorpusDirectory, source);
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(Path.Combine(directory, "index.msgpack"), [0x90]);
            File.WriteAllBytes(Path.Combine(directory, chunk.Hash + ".msgpack"), MessagePackSerializer.Serialize(
                new RagLegacyChunkRow
                    { Hash = chunk.Hash, Embedding = embedding, EmbeddingStateId = 1 }, legacyFormat));

            return directory;
        }

        [Fact]
        public void AFolderOfThePerChunkLayoutIsConvertedToOneFileWithItsVectorKeptAndTheFolderIsRemoved()
        {
            using var sandbox = new RagCorpusSandbox(false);
            var chunk = Chunk("docs/A.md", "a paragraph embedded under the old layout");
            var directory = WriteLegacyDirectory(sandbox, "docs/A.md", chunk, vector);

            var report = RagCorpusBuilder.Apply([chunk], sandbox.Options());

            report.LegacyDirectoriesRemoved.Should().Be(1);
            report.ReusedVectorCount.Should().Be(1);
            report.PendingCount.Should().Be(0);
            report.FilesWritten.Should().Be(1);
            Directory.Exists(directory).Should().BeFalse();
            var row = sandbox.Read("docs/A.md").Rows.Single();
            row.EmbeddingStateId.Should().Be((byte)RagEmbeddingState.Embedded);
            RagHalfVector.Decode(row.Embedding!).Should().Equal(vector);
            sandbox.Files().Keys.Should().Equal("docs/A.md.msgpack");
        }

        [Fact]
        public void AVectorInTheFolderOfASourceThatIsGoneIsCarriedToTheSourceTheChunkMovedTo()
        {
            using var sandbox = new RagCorpusSandbox(false);
            var chunk = Chunk("docs/B.md", "a paragraph that moved when the layout changed");
            var directory = WriteLegacyDirectory(sandbox, "docs/A.md", chunk, vector);

            var report = RagCorpusBuilder.Apply([chunk], sandbox.Options());

            report.LegacyDirectoriesRemoved.Should().Be(1);
            report.CarriedVectorCount.Should().Be(1);
            Directory.Exists(directory).Should().BeFalse();
            RagHalfVector.Decode(sandbox.Read("docs/B.md").Rows.Single().Embedding!).Should().Equal(vector);
        }

        [Fact]
        public void AVectorOfTheWrongWidthInAFolderIsDroppedAndTheChunkIsPending()
        {
            using var sandbox = new RagCorpusSandbox(false);
            var chunk = Chunk("docs/A.md", "a paragraph with a vector of another width");
            WriteLegacyDirectory(sandbox, "docs/A.md", chunk, [1f, 2f, 3f]);

            var report = RagCorpusBuilder.Apply([chunk], sandbox.Options());

            report.LegacyDirectoriesRemoved.Should().Be(1);
            report.PendingCount.Should().Be(1);
            sandbox.Read("docs/A.md").Rows.Single().Embedding.Should().BeNull();
        }

        [Fact]
        public void CheckModeFindsAFolderOfThePerChunkLayoutStaleAndLeavesIt()
        {
            using var sandbox = new RagCorpusSandbox(false);
            var chunk = Chunk("docs/A.md", "a paragraph embedded under the old layout");
            RagCorpusBuilder.Apply([chunk], sandbox.Options());
            var directory = WriteLegacyDirectory(sandbox, "docs/Old.md", chunk, vector);

            var report = RagCorpusBuilder.Apply([chunk], sandbox.Options(check: true));

            report.IsStale.Should().BeTrue();
            report.LegacyDirectoriesRemoved.Should().Be(0);
            Directory.Exists(directory).Should().BeTrue();
        }
    }
}