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
using Jube.Rag.Chunking.Models;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class ChunkingOptionsTests
    {
        [Fact]
        public void BuiltInExcludedDirectoriesAreMatchedWithoutRegardToCase()
        {
            var options = new ChunkingOptions();

            options.IsExcludedDirectory("BIN").Should().BeTrue();
            options.IsExcludedDirectory("node_modules").Should().BeTrue();
            options.IsExcludedDirectory("src").Should().BeFalse();
        }

        [Theory]
        [InlineData("Foo.g.cs", true)]
        [InlineData("Foo.designer.cs", true)]
        [InlineData("AssemblyInfo.cs", true)]
        [InlineData("GlobalAssemblyInfo.cs", true)]
        [InlineData("Foo.cs", false)]
        public void IsGeneratedFileRecognizesKnownGeneratedFilePatterns(string fileName, bool expectedGenerated)
        {
            new ChunkingOptions().IsGeneratedFile(fileName).Should().Be(expectedGenerated);
        }

        [Fact]
        public void IsGeneratedFileIsCaseInsensitive()
        {
            new ChunkingOptions().IsGeneratedFile("FOO.G.CS").Should().BeTrue();
        }

        [Theory]
        [InlineData("Jube.Cluster/deploy.sh", true)]
        [InlineData("Jube.Cluster/patroni/patroni1.yml", true)]
        [InlineData("jube.cluster/deploy.sh", true)]
        [InlineData("docs/Jube.Cluster/page.md", true)]
        [InlineData("Jube.Cluster", false)]
        [InlineData("docs/page.md", false)]
        public void InfrastructurePathsAreTheFilesUnderAnInfrastructureDirectory(string relativePath, bool expected)
        {
            new ChunkingOptions().IsInfrastructurePath(relativePath).Should().Be(expected);
        }

        [Fact]
        public void LinksCarryTheShippedPublicationBasesByDefault()
        {
            var links = new ChunkingOptions().Links;

            links.ForCode("Jube.Data/Foo.cs").Should()
                .Be("https://github.com/jube-home/aml-fraud-transaction-monitoring/blob/master/Jube.Data/Foo.cs");
            links.ForDoc("docs/Developers/Testing/index.md", null).Should()
                .Be("https://jube-home.github.io/aml-fraud-transaction-monitoring/Developers/Testing/index.html");
        }

        [Fact]
        public void ABlankBaseTurnsThatKindOfLinkOff()
        {
            var links = new ChunkingOptions { CodeUrlBase = " ", DocumentationUrlBase = "" }.Links;

            links.ForCode("Jube.Data/Foo.cs").Should().BeNull();
            links.ForDoc("docs/Developers/Testing/index.md", null).Should().BeNull();
        }
    }
}
