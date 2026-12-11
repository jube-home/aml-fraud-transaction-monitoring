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
using Jube.Rag.Code;
using Jube.Rag.Code.Models;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class ChunkRendererTests
    {
        private static CodeChunk NewChunk(int startLine = 10, int endLine = 20, string? parentHash = "parent-abc") =>
            new(
                RelativeSourcePath: "Jube.Case/Foo.cs",
                Namespace: "Jube.Case",
                TypeChain: [new TypeContext("class", "Foo", null)],
                MemberKind: "Method",
                MemberName: "Bar",
                Signature: "public void Bar()",
                Modifiers: "public",
                Attributes: [],
                XmlDoc: null,
                SourceText: "public void Bar() { }",
                StartLine: startLine,
                EndLine: endLine,
                ParentHash: parentHash,
                IsMatchTarget: true,
                Hash: "",
                Markdown: "");

        [Fact]
        public void RenderIsStableAcrossDifferentStartAndEndLines()
        {
            var atTopOfFile = NewChunk(startLine: 1, endLine: 3);
            var shiftedDownByOneEdit = NewChunk(startLine: 47, endLine: 49);

            var renderedAtTop = ChunkRenderer.Render(atTopOfFile);
            var renderedShifted = ChunkRenderer.Render(shiftedDownByOneEdit);

            renderedAtTop.Should().Be(renderedShifted, "line position must never affect the hashed content");
        }

        [Fact]
        public void RenderIsStableAcrossDifferentParentHashes()
        {
            var withOldParent = NewChunk(parentHash: "parent-v1");
            var withNewParent = NewChunk(parentHash: "parent-v2");

            ChunkRenderer.Render(withOldParent).Should().Be(ChunkRenderer.Render(withNewParent));
        }

        [Fact]
        public void RenderDoesNotContainALineRangeAtAll()
        {
            var rendered = ChunkRenderer.Render(NewChunk(startLine: 123, endLine: 456));

            rendered.Should().NotContain("123").And.NotContain("456");
        }

        [Fact]
        public void RenderChangesWhenTheQualifiedNameChanges()
        {
            var original = NewChunk();
            var renamed = original with { MemberName = "Renamed" };

            ChunkRenderer.Render(original).Should().NotBe(ChunkRenderer.Render(renamed),
                "a rename is a genuine identity change and should bust the hash");
        }

        [Fact]
        public void RenderChangesWhenTheSourceTextChanges()
        {
            var original = NewChunk();
            var edited = original with { SourceText = "public void Bar() { DoSomethingNew(); }" };

            ChunkRenderer.Render(original).Should().NotBe(ChunkRenderer.Render(edited));
        }

        [Fact]
        public void RenderIncludesTheQualifiedNameAsTheHeading()
        {
            var rendered = ChunkRenderer.Render(NewChunk());

            rendered.Should().StartWith("# Jube.Case.Foo.Bar");
        }

        [Fact]
        public void RenderWidensTheCodeFenceWhenSourceTextContainsBackticks()
        {
            var chunk = NewChunk() with { SourceText = "// contains ``` a fenced block already" };

            var rendered = ChunkRenderer.Render(chunk);

            rendered.Should().Contain("````csharp");
        }

        [Fact]
        public void RenderOmitsTheNamespaceLineWhenNamespaceIsEmpty()
        {
            var chunk = NewChunk() with { Namespace = "" };

            ChunkRenderer.Render(chunk).Should().NotContain("**Namespace:**");
        }

        [Fact]
        public void RenderUsesContentsHeadingForFileChunksAndSourceHeadingForEverythingElse()
        {
            var fileChunk = NewChunk() with { MemberKind = "File", TypeChain = [] };

            ChunkRenderer.Render(fileChunk).Should().Contain("## Contents").And.NotContain("## Source");
            ChunkRenderer.Render(NewChunk()).Should().Contain("## Source").And.NotContain("## Contents");
        }
    }
}