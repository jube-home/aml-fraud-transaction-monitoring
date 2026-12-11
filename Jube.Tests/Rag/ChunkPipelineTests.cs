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

using System.Linq;
using System.Threading;
using FluentAssertions;
using Jube.Rag.Chunking;
using Jube.Rag.Chunking.Models;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class ChunkPipelineTests
    {
        private const string RepeatedSections =
            "# Page\n\n## Same\n\nIdentical words.\n\n## Same\n\nIdentical words.\n";

        [Fact]
        public void TwoIdenticalSectionsOfOnePageKeepTheFirstAndReportTheDuplicate()
        {
            using var tree = new TemporaryTree();
            tree.Write("docs/Page.md", RepeatedSections);

            var result = ChunkPipeline.Run(tree.Root, new ChunkingOptions(), CancellationToken.None);

            result.Chunks.Count(c => c is { Kind: "Section", Name: "Same" }).Should().Be(1);
            result.DuplicateCount.Should().Be(1);
            result.Warnings.Should().ContainSingle().Which.Should().Contain("Duplicate Hash");
        }

        [Fact]
        public void RunningThePipelineTwiceGivesTheSameHashesInTheSameOrder()
        {
            using var tree = new TemporaryTree();
            tree.Write("b/Second.cs", "namespace N { public class Second { public int A() => 1; } }");
            tree.Write("a/First.md", RepeatedSections);

            var first = ChunkPipeline.Run(tree.Root, new ChunkingOptions(), CancellationToken.None);
            var second = ChunkPipeline.Run(tree.Root, new ChunkingOptions(), CancellationToken.None);

            second.Chunks.Select(c => c.Hash).Should().Equal(first.Chunks.Select(c => c.Hash));
            second.Warnings.Should().Equal(first.Warnings);
        }

        [Fact]
        public void AnOversizedMatchTargetIsDemotedAndItsContinuationPartsAreCounted()
        {
            using var tree = new TemporaryTree();
            var longFence = "```text\n" + string.Join("\n", Enumerable.Range(0, 400).Select(i => $"line number {i}"))
                                       + "\n```\n";
            tree.Write("docs/Big.md", "# Big\n\n" + longFence);

            var result = ChunkPipeline.Run(tree.Root, new ChunkingOptions(), CancellationToken.None);

            result.ContinuationPartCount.Should().BeGreaterThan(1);
            result.Chunks.Where(c => c.IsMatchTarget).Should()
                .OnlyContain(c => c.Markdown.Length <= OversizedChunkSplitter.MaxMatchTargetChars + 200);
        }

        [Fact]
        public void AdditionalChunksJoinTheCorpusAfterTheExtractedOnes()
        {
            using var tree = new TemporaryTree();
            tree.Write("Foo.cs", "namespace N { public class Foo { } }");
            var extra = new RenderedChunk("schema/T.json", "Schema", ChunkCategory.Schema, "", "Table", "T", "T",
                Hashing.Md5Hex("table"), null, "table", 1, 1, true);

            var result = ChunkPipeline.Run(tree.Root, new ChunkingOptions(), [extra], CancellationToken.None);

            result.Chunks[^1].Should().Be(extra);
        }
    }
}
