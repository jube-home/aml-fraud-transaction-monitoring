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
using System.Threading;
using FluentAssertions;
using Jube.Rag.Chunking;
using Jube.Rag.Chunking.Models;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class ChunkExtractorTests
    {
        private const string Page = "---\ntitle: Page\n---\n\n# Page\n\nSome words about the page.\n";

        [Fact]
        public void CodeDocumentsAndInfrastructureFilesAreRoutedToTheirOwnChunkers()
        {
            using var tree = new TemporaryTree();
            tree.Write("Foo.cs", "namespace N { public class Foo { public void Bar() { } } }");
            tree.Write("docs/Page.md", Page);
            tree.Write("deploy/compose.yml", "services:\n  web:\n    image: x\n");

            var extraction = ChunkExtractor.Extract(tree.Root, new ChunkingOptions(), CancellationToken.None);

            extraction.FileCount.Should().Be(3);
            extraction.Chunks.Where(c => c.RelativePath == "Foo.cs").Should()
                .OnlyContain(c => c.Category == ChunkCategory.Code && c.SourceType == "Code");
            extraction.Chunks.Where(c => c.RelativePath == "docs/Page.md").Should()
                .OnlyContain(c => c.Category == ChunkCategory.Document && c.SourceType == "Doc");
            extraction.Chunks.Where(c => c.RelativePath == "deploy/compose.yml").Should()
                .OnlyContain(c => c.Category == ChunkCategory.Infrastructure && c.SourceType == "Infrastructure");
        }

        [Fact]
        public void OnlyFilesUnderTheClusterRootCarryTheReferenceClusterCaveat()
        {
            using var tree = new TemporaryTree();
            tree.Write("Jube.Cluster/compose.yml", "services:\n  web:\n    image: x\n");
            tree.Write("Jube.Cluster/notes.md", Page);
            tree.Write("dev/compose.yml", "services:\n  web:\n    image: x\n");

            var extraction = ChunkExtractor.Extract(tree.Root, new ChunkingOptions(), CancellationToken.None);

            extraction.Chunks.Where(c => c.RelativePath.StartsWith("Jube.Cluster/", StringComparison.Ordinal))
                .Should().OnlyContain(c => c.Markdown.Contains("Reference Cluster")
                                           && c.Category == ChunkCategory.Infrastructure);
            extraction.Chunks.Where(c => c.RelativePath == "dev/compose.yml").Should()
                .OnlyContain(c => !c.Markdown.Contains("Reference Cluster"));
        }

        [Fact]
        public void RelativePathsUseForwardSlashesAndNeverTheRootDirectory()
        {
            using var tree = new TemporaryTree();
            tree.Write("A/B/Deep.cs", "namespace N { public class Deep { } }");

            var extraction = ChunkExtractor.Extract(tree.Root, new ChunkingOptions(), CancellationToken.None);

            extraction.Chunks.Should().OnlyContain(c => c.RelativePath == "A/B/Deep.cs");
        }

        [Fact]
        public void ANulByteIsReplacedBeforeChunkingAndReported()
        {
            using var tree = new TemporaryTree();
            tree.Write("docs/Nul.md", "# Title\n\nbefore\0after\n");

            var extraction = ChunkExtractor.Extract(tree.Root, new ChunkingOptions(), CancellationToken.None);

            extraction.Chunks.Should().NotContain(c => c.Markdown.Contains('\0'));
            extraction.Chunks.Should().Contain(c => c.Markdown.Contains("before�after"));
            extraction.Warnings.Should().ContainSingle().Which.Should().Contain("docs/Nul.md");
        }

        [Fact]
        public void ExtractingTheSameTreeTwiceGivesTheSameChunksInTheSameOrder()
        {
            using var tree = new TemporaryTree();
            tree.Write("z/Last.cs", "namespace N { public class Last { public int A() => 1; } }");
            tree.Write("a/First.cs", "namespace N { public class First { public int B() => 2; } }");
            tree.Write("docs/Mid.md", Page);

            var first = ChunkExtractor.Extract(tree.Root, new ChunkingOptions(), CancellationToken.None);
            var second = ChunkExtractor.Extract(tree.Root, new ChunkingOptions(), CancellationToken.None);

            second.Chunks.Select(c => c.Hash).Should().Equal(first.Chunks.Select(c => c.Hash));
            first.Chunks.Select(c => c.RelativePath).Distinct().Should()
                .Equal("a/First.cs", "docs/Mid.md", "z/Last.cs");
        }

        [Fact]
        public void ACancelledTokenStopsTheExtraction()
        {
            using var tree = new TemporaryTree();
            tree.Write("Foo.cs", "namespace N { public class Foo { } }");
            using var source = new CancellationTokenSource();
            source.Cancel();

            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            var act = () => ChunkExtractor.Extract(tree.Root, new ChunkingOptions(), source.Token);

            act.Should().Throw<OperationCanceledException>();
        }
    }
}