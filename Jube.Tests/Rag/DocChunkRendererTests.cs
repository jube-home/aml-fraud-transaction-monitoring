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

using FluentAssertions;
using Jube.Rag.Documents;
using Jube.Rag.Documents.Models;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class DocChunkRendererTests
    {
        private static DocChunk NewChunk(int startLine = 10, int endLine = 20, string? parentHash = "parent-abc") =>
            new(
                RelativeSourcePath: "docs/guide.md",
                Breadcrumb: "Configuration > Models",
                Kind: "Section",
                Name: "Rule Compilation",
                Body: "Some section body text.",
                StartLine: startLine,
                EndLine: endLine,
                ParentHash: parentHash,
                IsMatchTarget: true,
                Hash: "",
                Markdown: "");

        [Fact]
        public void RenderIsStableAcrossDifferentStartAndEndLines()
        {
            var atTopOfPage = NewChunk(startLine: 1, endLine: 3);
            var shiftedDown = NewChunk(startLine: 88, endLine: 90);

            DocChunkRenderer.Render(atTopOfPage).Should().Be(DocChunkRenderer.Render(shiftedDown));
        }

        [Fact]
        public void RenderIsStableAcrossDifferentParentHashes()
        {
            var withOldParent = NewChunk(parentHash: "parent-v1");
            var withNewParent = NewChunk(parentHash: "parent-v2");

            DocChunkRenderer.Render(withOldParent).Should().Be(DocChunkRenderer.Render(withNewParent));
        }

        [Fact]
        public void RenderDoesNotContainALineRangeAtAll()
        {
            var rendered = DocChunkRenderer.Render(NewChunk(startLine: 123, endLine: 456));

            rendered.Should().NotContain("123").And.NotContain("456");
        }

        [Fact]
        public void RenderIncludesTheBreadcrumbAndNameAsTheHeading()
        {
            var rendered = DocChunkRenderer.Render(NewChunk());

            rendered.Should().StartWith("# Configuration > Models > Rule Compilation");
        }

        [Fact]
        public void RenderFallsBackToJustTheNameWhenBreadcrumbIsEmpty()
        {
            var chunk = NewChunk() with { Breadcrumb = "" };

            var rendered = DocChunkRenderer.Render(chunk);

            rendered.Should().StartWith("# Rule Compilation").And.NotContain("**Section path:**");
        }

        [Fact]
        public void RenderChangesWhenTheBodyChanges()
        {
            var original = NewChunk();
            var edited = original with { Body = "Different body text entirely." };

            DocChunkRenderer.Render(original).Should().NotBe(DocChunkRenderer.Render(edited));
        }

        [Fact]
        public void RenderTrimsLeadingAndTrailingWhitespaceFromTheBody()
        {
            var chunk = NewChunk() with { Body = "\n\n  padded body  \n\n" };

            DocChunkRenderer.Render(chunk).Should().Contain("padded body");
        }
    }
}