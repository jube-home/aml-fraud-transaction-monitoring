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
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using FluentAssertions;
using Jube.Rag.Chunking.Models;
using Jube.Rag.Scanning;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class SourceFileScannerTests : IDisposable
    {
        private readonly string root = Path.Combine(Path.GetTempPath(), "chunker-tests-" + Guid.NewGuid());

        public SourceFileScannerTests()
        {
            Directory.CreateDirectory(root);
        }

        public void Dispose()
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }

        private void WriteFile(string relativePath, string content = "")
        {
            var full = Path.Combine(root, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, content);
        }

        private static ChunkingOptions NewOptions(bool includeGenerated = false, bool includeDocs = true,
            IEnumerable<string>? extraExcludes = null)
        {
            var excludes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "bin", "obj", ".git", ".vs", ".idea", "node_modules", "TestResults", "packages", ".vscode"
            };

            foreach (var e in extraExcludes ?? [])
            {
                excludes.Add(e);
            }

            return new ChunkingOptions
            {
                ExcludedDirectoryNames = excludes,
                IncludeGenerated = includeGenerated,
                IncludeDocumentation = includeDocs
            };
        }

        [Fact]
        public void FindsCsAndMdFilesByDefault()
        {
            WriteFile("Foo.cs");
            WriteFile("readme.md");
            WriteFile("notes.txt");

            var files = SourceFileScanner.FindSourceFiles(root, NewOptions(), CancellationToken.None).ToList();

            files.Should().Contain(f => f.EndsWith("Foo.cs"));
            files.Should().Contain(f => f.EndsWith("readme.md"));
            files.Should().NotContain(f => f.EndsWith("notes.txt"));
        }

        [Fact]
        public void SkipsMarkdownFilesWhenIncludeDocsIsFalse()
        {
            WriteFile("Foo.cs");
            WriteFile("readme.md");

            var files = SourceFileScanner.FindSourceFiles(root, NewOptions(includeDocs: false), CancellationToken.None)
                .ToList();

            files.Should().Contain(f => f.EndsWith("Foo.cs"));
            files.Should().NotContain(f => f.EndsWith("readme.md"));
        }

        [Fact]
        public void RecursesIntoSubdirectories()
        {
            WriteFile("Foo.cs");
            WriteFile("Nested/Deep/Bar.cs");

            var files = SourceFileScanner.FindSourceFiles(root, NewOptions(), CancellationToken.None).ToList();

            files.Should().Contain(f => f.EndsWith("Bar.cs"));
        }

        [Theory]
        [InlineData("bin")]
        [InlineData("obj")]
        [InlineData("node_modules")]
        public void SkipsBuiltInExcludedDirectoriesByDefault(string excludedDirName)
        {
            WriteFile($"{excludedDirName}/Skipped.cs");
            WriteFile("Kept.cs");

            var files = SourceFileScanner.FindSourceFiles(root, NewOptions(), CancellationToken.None).ToList();

            files.Should().Contain(f => f.EndsWith("Kept.cs"));
            files.Should().NotContain(f => f.EndsWith("Skipped.cs"));
        }

        [Theory]
        [InlineData(".git")]
        [InlineData(".idea")]
        [InlineData(".vs")]
        [InlineData(".vscode")]
        [InlineData(".claude")]
        [InlineData(".github")]
        [InlineData(".anything-a-future-tool-invents")]
        public void SkipsEveryDotFolderUnconditionallyNotJustNamesOnAList(string dotFolderName)
        {
            WriteFile($"{dotFolderName}/Secret.md");
            WriteFile("Kept.cs");

            var files = SourceFileScanner.FindSourceFiles(root, NewOptions(), CancellationToken.None).ToList();

            files.Should().Contain(f => f.EndsWith("Kept.cs"));
            files.Should().NotContain(f => f.EndsWith("Secret.md"));
        }

        [Fact]
        public void DotFolderExclusionCannotBeDefeatedByExcludedDirectoryNamesBeingEmpty()
        {
            WriteFile(".claude/Secret.md");
            WriteFile("Kept.cs");
            var options = new ChunkingOptions
            {
                ExcludedDirectoryNames = []
            };

            var files = SourceFileScanner.FindSourceFiles(root, options, CancellationToken.None).ToList();

            files.Should().Contain(f => f.EndsWith("Kept.cs"));
            files.Should().NotContain(f => f.EndsWith("Secret.md"));
        }

        [Fact]
        public void SkipsAdditionalUserSpecifiedExcludedDirectories()
        {
            WriteFile("vendor/ThirdParty.cs");
            WriteFile("Mine.cs");

            var files = SourceFileScanner
                .FindSourceFiles(root, NewOptions(extraExcludes: ["vendor"]), CancellationToken.None).ToList();

            files.Should().Contain(f => f.EndsWith("Mine.cs"));
            files.Should().NotContain(f => f.EndsWith("ThirdParty.cs"));
        }

        [Theory]
        [InlineData("Foo.g.cs")]
        [InlineData("Foo.designer.cs")]
        [InlineData("Foo.generated.cs")]
        [InlineData("AssemblyInfo.cs")]
        public void SkipsGeneratedLookingFilesByDefault(string generatedFileName)
        {
            WriteFile(generatedFileName);
            WriteFile("Real.cs");

            var files = SourceFileScanner.FindSourceFiles(root, NewOptions(), CancellationToken.None).ToList();

            files.Should().Contain(f => f.EndsWith("Real.cs"));
            files.Should().NotContain(f => f.EndsWith(generatedFileName));
        }

        [Fact]
        public void IncludesGeneratedLookingFilesWhenIncludeGeneratedIsTrue()
        {
            WriteFile("Foo.g.cs");

            var files = SourceFileScanner
                .FindSourceFiles(root, NewOptions(includeGenerated: true), CancellationToken.None).ToList();

            files.Should().Contain(f => f.EndsWith("Foo.g.cs"));
        }

        [Fact]
        public void EmptyDirectoryProducesNoFiles()
        {
            var files = SourceFileScanner.FindSourceFiles(root, NewOptions(), CancellationToken.None).ToList();

            files.Should().BeEmpty();
        }

        [Fact]
        public void ExtensionMatchingIsCaseInsensitive()
        {
            WriteFile("Foo.CS");
            WriteFile("Readme.MD");

            var files = SourceFileScanner.FindSourceFiles(root, NewOptions(), CancellationToken.None).ToList();

            files.Should().Contain(f => f.EndsWith("Foo.CS"));
            files.Should().Contain(f => f.EndsWith("Readme.MD"));
        }

        [Fact]
        public void YamlIsFoundAnywhereInTheTree()
        {
            WriteFile("docker-compose.yml");
            WriteFile("docs/_config.yml");
            WriteFile("Jube.App/anything.yaml");

            var files = SourceFileScanner.FindSourceFiles(root, NewOptions(), CancellationToken.None).ToList();

            files.Should().HaveCount(3);
        }

        [Fact]
        public void EveryFileUnderTheInfrastructureRootIsFoundWhateverItsExtension()
        {
            WriteFile("Jube.Cluster/deploy.sh");
            WriteFile("Jube.Cluster/crontab.txt");
            WriteFile("Jube.Cluster/patroni/Dockerfile");
            WriteFile("Jube.Cluster/redis/sentinel1/sentinel.conf");
            WriteFile("Jube.Cluster/haproxy/haproxy.cfg");

            var files = SourceFileScanner.FindSourceFiles(root, NewOptions(), CancellationToken.None).ToList();

            files.Should().HaveCount(5);
        }

        [Fact]
        public void TheSameExtensionsOutsideTheInfrastructureRootAreStillIgnored()
        {
            WriteFile("Jube.Engine/deploy.sh");
            WriteFile("Jube.App/app.conf");
            WriteFile("Dockerfile");

            SourceFileScanner.FindSourceFiles(root, NewOptions(), CancellationToken.None).Should().BeEmpty();
        }

        [Fact]
        public void BinariesUnderTheInfrastructureRootAreSkipped()
        {
            WriteFile("Jube.Cluster/topology.png");
            WriteFile("Jube.Cluster/bundle.tar.gz");
            WriteFile("Jube.Cluster/deploy.sh");

            var files = SourceFileScanner.FindSourceFiles(root, NewOptions(), CancellationToken.None).ToList();

            files.Should().ContainSingle().Which.Should().EndWith("deploy.sh");
        }

        [Fact]
        public void ScanningTheSameFolderTwiceReturnsTheSameFilesInTheSameOrder()
        {
            WriteFile("b/Two.cs");
            WriteFile("a/One.cs");
            WriteFile("docs/Page.md");
            WriteFile("Top.cs");

            var first = SourceFileScanner.FindSourceFiles(root, NewOptions(), CancellationToken.None);
            var second = SourceFileScanner.FindSourceFiles(root, NewOptions(), CancellationToken.None);

            second.Should().Equal(first);
        }

        [Fact]
        public void FilesAreReturnedInOrdinalOrderOfTheirRelativePaths()
        {
            WriteFile("b.cs");
            WriteFile("a/z.cs");
            WriteFile("a.cs");
            WriteFile("A.cs");

            var files = SourceFileScanner.FindSourceFiles(root, NewOptions(), CancellationToken.None);

            files.Select(f => Path.GetRelativePath(root, f)).Should().Equal("A.cs", "a.cs", "a/z.cs", "b.cs");
        }

        [Fact]
        public void ACancelledTokenStopsTheScan()
        {
            WriteFile("Foo.cs");
            using var source = new CancellationTokenSource();
            source.Cancel();

            // ReSharper disable once AccessToDisposedClosure
            var act = () => SourceFileScanner.FindSourceFiles(root, NewOptions(), source.Token);

            act.Should().Throw<OperationCanceledException>();
        }
    }
}