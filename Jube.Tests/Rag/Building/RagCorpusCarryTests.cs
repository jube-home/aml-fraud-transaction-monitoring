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

using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.Rag.Building;
using Jube.Rag.Building.Models;
using Jube.Rag.Chunking;
using Jube.Rag.Chunking.Models;
using Jube.Test.Rag.Embedding;
using Xunit;

namespace Jube.Test.Rag.Building
{
    [Trait("Category", "Unit")]
    public sealed class RagCorpusCarryTests
    {
        private static RenderedChunk Chunk(string source, string content, int line)
        {
            return new RenderedChunk(source, "Doc", "Document", "Guide", "Section", "n", "q",
                Hashing.Md5Hex(content), null, content, line, line + 1, true);
        }

        private static void Embed(RagCorpusSandbox sandbox, RenderedChunk chunk)
        {
            RagCorpusWriteBack.Apply(sandbox.CorpusDirectory, chunk.RelativePath,
                new Dictionary<string, IReadOnlyList<float>>
                    { [chunk.Hash] = FakeEmbeddingEngine.VectorFor(chunk.Markdown) });
        }

        private static RagPayloadRow RowOf(RagCorpusSandbox sandbox, RenderedChunk chunk)
        {
            return sandbox.Read(chunk.RelativePath).Rows.Single(r => r.Hash == chunk.Hash);
        }

        [Fact]
        public void AChunkMovedFromADeletedSourceToANewOneTakesItsVectorWithIt()
        {
            using var sandbox = new RagCorpusSandbox(false);
            var moving = Chunk("docs/A.md", "a paragraph that moves from one page to another", 1);
            RagCorpusBuilder.Apply([moving], sandbox.Options());
            Embed(sandbox, moving);
            var vector = RowOf(sandbox, moving).Embedding;
            var moved = moving with { RelativePath = "docs/B.md" };

            var report = RagCorpusBuilder.Apply([moved], sandbox.Options());

            report.CarriedVectorCount.Should().Be(1);
            report.ReusedVectorCount.Should().Be(0);
            report.PendingCount.Should().Be(0);
            report.FilesWritten.Should().Be(1);
            report.FilesDeleted.Should().Be(1);
            File.Exists(sandbox.PathOf("docs/A.md")).Should().BeFalse();
            RowOf(sandbox, moved).EmbeddingStateId.Should().Be((byte)RagEmbeddingState.Embedded);
            RowOf(sandbox, moved).Embedding.Should().Equal(vector);
        }

        [Fact]
        public void AChunkMovedOutOfASourceThatStaysTakesItsVectorWithItAndTheRestKeepTheirs()
        {
            using var sandbox = new RagCorpusSandbox(false);
            var staying = Chunk("docs/A.md", "a paragraph that stays where it is", 1);
            var moving = Chunk("docs/A.md", "a paragraph that moves from one page to another", 5);
            var other = Chunk("docs/B.md", "a paragraph already on the other page", 1);
            RagCorpusBuilder.Apply([staying, moving, other], sandbox.Options());
            Embed(sandbox, staying);
            Embed(sandbox, moving);
            var vector = RowOf(sandbox, moving).Embedding;
            var moved = moving with { RelativePath = "docs/B.md", StartLine = 9, EndLine = 10 };

            var report = RagCorpusBuilder.Apply([staying, other, moved], sandbox.Options());

            report.CarriedVectorCount.Should().Be(1);
            report.ReusedVectorCount.Should().Be(1);
            report.PendingCount.Should().Be(1);
            report.FilesWritten.Should().Be(2);
            sandbox.Read("docs/A.md").Rows.Select(r => r.Hash).Should().Equal(staying.Hash);
            RowOf(sandbox, staying).EmbeddingStateId.Should().Be((byte)RagEmbeddingState.Embedded);
            RowOf(sandbox, moved).Embedding.Should().Equal(vector);
            RowOf(sandbox, other).EmbeddingStateId.Should().Be((byte)RagEmbeddingState.Pending);
        }

        [Fact]
        public void AVectorIsNotCarriedToAChunkWhoseContentChanged()
        {
            using var sandbox = new RagCorpusSandbox(false);
            var original = Chunk("docs/A.md", "the original wording", 1);
            RagCorpusBuilder.Apply([original], sandbox.Options());
            Embed(sandbox, original);
            var reworded = Chunk("docs/B.md", "the original wording, reworded", 1);

            var report = RagCorpusBuilder.Apply([reworded], sandbox.Options());

            report.CarriedVectorCount.Should().Be(0);
            report.PendingCount.Should().Be(1);
            RowOf(sandbox, reworded).Embedding.Should().BeNull();
        }
    }
}