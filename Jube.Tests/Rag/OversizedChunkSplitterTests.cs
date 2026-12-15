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
using System.Linq;
using FluentAssertions;
using Jube.Rag.Chunking;
using Jube.Rag.Chunking.Models;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class OversizedChunkSplitterTests
    {
        private static RenderedChunk NewChunk(
            string hash, string markdown, bool isMatchTarget = true, string? parentHash = "parent-1",
            string kind = "Method", string name = "Foo", string qualifiedName = "Ns.Type.Foo") =>
            new(
                RelativePath: "Foo.cs", SourceType: "Code", Category: "Code", Context: "Ns", Kind: kind, Name: name,
                QualifiedName: qualifiedName, Hash: hash, ParentHash: parentHash, Markdown: markdown, StartLine: 1,
                EndLine: 100, IsMatchTarget: isMatchTarget);

        private static string Lines(int count, int charsPerLine = 50) =>
            string.Join('\n', Enumerable.Range(0, count).Select(i => new string('x', charsPerLine) + i));

        [Fact]
        public void LeavesAChunkAtOrUnderTheCapUntouched()
        {
            var chunk = NewChunk("h1", Lines(10));

            var result = OversizedChunkSplitter.Apply([chunk]);

            result.Should().ContainSingle().Which.Should().Be(chunk);
        }

        [Fact]
        public void LeavesANonMatchTargetUntouchedNoMatterHowBig()
        {
            var chunk = NewChunk("h1", Lines(1000), isMatchTarget: false);

            var result = OversizedChunkSplitter.Apply([chunk]);

            result.Should().ContainSingle().Which.Should().Be(chunk);
        }

        [Fact]
        public void DemotesAnOversizedMatchTargetAndEmitsCappedParts()
        {
            var oversized = NewChunk("h1", Lines(1000));

            var result = OversizedChunkSplitter.Apply([oversized]);

            var container = result[0];
            container.IsMatchTarget.Should().BeFalse();
            container.Embedding.Should().BeNull();
            container.Hash.Should().Be("h1", "demotion alone isn't a content edit, so the Hash is unchanged");
            container.ParentHash.Should().Be("parent-1", "demotion doesn't change where the chunk sits in the tree");

            var parts = result.Skip(1).ToList();
            parts.Should().NotBeEmpty();
            parts.Should().OnlyContain(p => p.IsMatchTarget);
            parts.Should().OnlyContain(p => p.Embedding == null);
            parts.Should().OnlyContain(p => p.ParentHash == container.Hash);
            parts.Should().OnlyContain(p => p.Markdown.Length <= OversizedChunkSplitter.MaxMatchTargetChars);
            parts.Select(p => p.Hash).Should().OnlyHaveUniqueItems();
            parts.Select(p => p.QualifiedName).Should().OnlyHaveUniqueItems();
        }

        [Fact]
        public void PartsCoverTheOriginalContentInOrderWithNoLinesDropped()
        {
            var body = Lines(1000);
            var oversized = NewChunk("h1", body);

            var parts = OversizedChunkSplitter.Apply([oversized]).Skip(1).ToList();

            const string headerEndMarker = ")*\n\n";
            var recombined = string.Join('\n', parts.Select(p =>
                p.Markdown[
                    (p.Markdown.IndexOf(headerEndMarker, StringComparison.Ordinal) + headerEndMarker.Length)..]));

            recombined.Should().Be(body);
        }

        [Fact]
        public void NeverSplitsALineEvenWhenOneLineAloneExceedsTheCap()
        {
            var hugeSingleLine = new string('a', OversizedChunkSplitter.MaxMatchTargetChars * 3);

            var pieces = OversizedChunkSplitter.PackLines(hugeSingleLine, OversizedChunkSplitter.MaxMatchTargetChars);

            pieces.Should().ContainSingle().Which.Should().Be(hugeSingleLine);
        }

        [Fact]
        public void PackLinesNeverExceedsTheCapWhenABoundaryExists()
        {
            var text = Lines(500, charsPerLine: 20);

            var pieces = OversizedChunkSplitter.PackLines(text, 500);

            pieces.Should().OnlyContain(p => p.Length <= 500);
            string.Join('\n', pieces).Should().Be(text);
        }

        [Fact]
        public void IsIdempotentOnAlreadyCappedParts()
        {
            var oversized = NewChunk("h1", Lines(1000));
            var firstPass = OversizedChunkSplitter.Apply([oversized]);

            var secondPass = OversizedChunkSplitter.Apply(firstPass);

            secondPass.Should().BeEquivalentTo(firstPass);
        }
    }
}