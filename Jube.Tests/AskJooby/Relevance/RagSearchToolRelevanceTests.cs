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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Rag;
using Jube.AskJooby.Rag.Models;
using Jube.AskJooby.Tools.Rag;
using Jube.AskJooby.Tools.Rag.Interfaces;
using Xunit;

namespace Jube.Test.AskJooby.Relevance
{
    [Trait("Category", "AskJooby")]
    public sealed class RagSearchToolRelevanceTests
    {
        private static RagChunk Bite(string name, double score, bool reranked = true)
        {
            return new RagChunk("h" + name, null, "Document", "Concept", name + ".md", name, "content " + name, score,
                reranked);
        }

        [Fact]
        public async Task ABiteBelowTheFloorIsLeftOutAndTheOthersCarryTheirScoreAsync()
        {
            var tool = new RagSearchTool(new FakeRagClient([Bite("keep", 2.5), Bite("drop", -4.2)]),
                relevanceFloor: 0);

            var result = await tool.SearchRag("velocity rule");

            result.Should().Contain("content keep").And.NotContain("content drop");
            result.Should().Contain("Relevance score: 2.5");
            result.Should().Contain("1 lower scoring Bite was left out as not relevant enough");
        }

        [Fact]
        public async Task WhenNothingClearsTheFloorTheToolSaysNoSufficientlyRelevantBitesAsync()
        {
            var tool = new RagSearchTool(new FakeRagClient([Bite("a", -3.1), Bite("b", -5)]), relevanceFloor: 0);

            var result = await tool.SearchRag("something the Pasture does not cover");

            result.Should().StartWith("No sufficiently relevant Bites.");
            result.Should().Contain("best relevance score was -3.1").And.Contain("floor of 0");
            result.Should().NotContain("content a").And.NotContain("content b");
        }

        [Fact]
        public async Task WithoutAFloorEveryBiteIsReturnedWhateverItsScoreAsync()
        {
            var tool = new RagSearchTool(new FakeRagClient([Bite("a", -9), Bite("b", -10)]));

            var result = await tool.SearchRag("anything");

            result.Should().Contain("content a").And.Contain("content b");
            result.Should().NotContain("No sufficiently relevant");
        }

        [Fact]
        public async Task ABiteThatTheRerankerNeverScoredIsNotJudgedAgainstTheFloorAsync()
        {
            var tool = new RagSearchTool(new FakeRagClient([Bite("fused", 0.02, false)]), relevanceFloor: 5);

            var result = await tool.SearchRag("anything");

            result.Should().Contain("content fused");
            result.Should().NotContain("Relevance score");
        }

        [Fact]
        public async Task TheCriticalContextWrapperIsReplacedByAPlainHeadingAsync()
        {
            var tool = new RagSearchTool(new FakeRagClient([Bite("a", 1.25)]));

            var result = await tool.SearchRag("anything");

            result.Should().NotContain("CRITICAL CONTEXT");
            result.Should().Contain("Relevant Bites, most relevant first");
            result.Should().Contain("[Document/Concept] a (a.md)");
        }

        [Fact]
        public void TheCodeFallbackForTheNumberOfBitesIsTheCatalogueDefault()
        {
            RagDefaults.TopK.Should().Be(3);
        }

        private sealed class FakeRagClient(IReadOnlyList<RagChunk> hits) : IRagClient
        {
            public Task<IReadOnlyList<RagChunk>> SearchAsync(
                string query, int topK = 3, double minScore = 0, int candidates = 0,
                CancellationToken token = default)
            {
                return Task.FromResult(hits);
            }
        }
    }
}
