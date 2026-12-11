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
using FluentAssertions;
using Jube.Rag.Chunking;
using Jube.Rag.Chunking.Models;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class ChunkDeduplicatorTests
    {
        private static RenderedChunk Chunk(string path, string hash, string name = "Name")
        {
            return new RenderedChunk(path, "Doc", ChunkCategory.Document, "", "Section", name, name, hash, null,
                "markdown", 1, 1, true);
        }

        [Fact]
        public void TwoChunksWithOneHashKeepTheFirstInTheOrderGiven()
        {
            var chunks = new List<RenderedChunk> { Chunk("a/page.md", "h1"), Chunk("b/page.md", "h1") };

            var result = ChunkDeduplicator.Apply(chunks);

            result.Chunks.Should().ContainSingle().Which.RelativePath.Should().Be("a/page.md");
            result.Warnings.Should().ContainSingle().Which.Should().Contain("a/page.md").And.Contain("b/page.md");
        }

        [Fact]
        public void ChunksWithDistinctHashesAreAllKeptInTheirOrder()
        {
            var chunks = new List<RenderedChunk> { Chunk("a.md", "h2"), Chunk("b.md", "h1"), Chunk("c.md", "h3") };

            var result = ChunkDeduplicator.Apply(chunks);

            result.Chunks.Should().Equal(chunks);
            result.Warnings.Should().BeEmpty();
        }
    }
}
