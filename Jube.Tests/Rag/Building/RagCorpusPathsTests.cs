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
using FluentAssertions;
using Jube.Rag.Building;
using Xunit;

namespace Jube.Test.Rag.Building
{
    [Trait("Category", "Unit")]
    public sealed class RagCorpusPathsTests
    {
        private const int MaximumCorpusPath = 214;

        private static int CorpusPathLength(string repositoryRelativeCorpus, string sourcePath)
        {
            return repositoryRelativeCorpus.TrimEnd('/').Length + 1 + RagCorpusPaths.FileFor(sourcePath).Length;
        }

        [Fact]
        public void AShortSourcePathIsUsedAsTheDirectoryUnchanged()
        {
            RagCorpusPaths.DirectoryFor("docs/AskJooby/Tuning.md").Should().Be("docs/AskJooby/Tuning.md");
            RagCorpusPaths.DirectoryFor(new string('a', 150)).Should().Be(new string('a', 150));
        }

        [Fact]
        public void ALongSourcePathIsCutToItsFirstHundredAndTwentyCharactersATildeAndEightHexadecimalCharacters()
        {
            var source = "Jube.Tests/" + string.Join("/", Enumerable.Repeat("VeryDeeplyNestedDirectory", 8)) +
                         "/File.cs";

            var directory = RagCorpusPaths.DirectoryFor(source);

            source.Length.Should().BeGreaterThan(150);
            directory.Should().HaveLength(120 + 1 + 8);
            directory.Should().StartWith(source[..120]);
            directory[120].Should().Be('~');
            directory[121..].Should().MatchRegex("^[0-9a-f]{8}$");
        }

        [Fact]
        public void TheSameLongPathIsShortenedTheSameWayEveryTime()
        {
            var source = new string('x', 151) + "/a.cs";

            RagCorpusPaths.DirectoryFor(source).Should().Be(RagCorpusPaths.DirectoryFor(source));
        }

        [Fact]
        public void TwoLongPathsThatShareTheirFirstHundredAndTwentyCharactersGetDifferentDirectories()
        {
            var first = new string('x', 130) + "/a.cs";
            var second = new string('x', 130) + "/b.cs";

            RagCorpusPaths.DirectoryFor(first).Should().NotBe(RagCorpusPaths.DirectoryFor(second));
        }

        [Fact]
        public void ACorpusPathNeverExceedsTheLimitWhateverTheSourcePathLength()
        {
            foreach (var length in new[] { 10, 100, 150, 151, 400, 2000 })
            {
                var source = new string('p', length);

                CorpusPathLength("Jube.App/Rag/Corpus", source)
                    .Should().BeLessThanOrEqualTo(MaximumCorpusPath, $"a source path of {length} characters");
            }
        }

        [Fact]
        public void TheCorpusFileOfASourceIsItsPathWithTheExtensionAndALongPathIsShortenedFirst()
        {
            var longSource = new string('q', 200) + "/a.cs";

            RagCorpusPaths.FileFor("docs/AskJooby/Tuning.md").Should().Be("docs/AskJooby/Tuning.md.msgpack");
            RagCorpusPaths.FileFor(longSource).Should().Be(RagCorpusPaths.DirectoryFor(longSource) + ".msgpack");
        }

        [Fact]
        public void OnlyThirtyTwoLowerCaseHexadecimalCharactersAreAHash()
        {
            RagCorpusPaths.IsHash("0123456789abcdef0123456789abcdef").Should().BeTrue();
            RagCorpusPaths.IsHash("0123456789ABCDEF0123456789abcdef").Should().BeFalse();
            RagCorpusPaths.IsHash("0123456789abcdef0123456789abcde").Should().BeFalse();
            RagCorpusPaths.IsHash("0123456789abcdef0123456789abcdeg").Should().BeFalse();
            RagCorpusPaths.IsHash("0123456789abcdef0123456789abcdef0").Should().BeFalse();
        }

        [Fact]
        public void AnyNameWithTheExtensionIsACorpusFileName()
        {
            RagCorpusPaths.IsCorpusFileName("Widget.cs.msgpack").Should().BeTrue();
            RagCorpusPaths.IsCorpusFileName("index.md.msgpack").Should().BeTrue();
            RagCorpusPaths.IsCorpusFileName("Widget.cs").Should().BeFalse();
            RagCorpusPaths.IsCorpusFileName("Widget.cs.msgpack.tmp").Should().BeFalse();
        }

        [Fact]
        public void CorpusFilesAndTemporaryFilesAreManagedAndNothingElseIs()
        {
            RagCorpusPaths.IsManaged("Widget.cs.msgpack").Should().BeTrue();
            RagCorpusPaths.IsManaged("Widget.cs.msgpack.0123456789abcdef.tmp").Should().BeTrue();
            RagCorpusPaths.IsManaged("README.md").Should().BeFalse();
            RagCorpusPaths.IsManaged(".gitattributes").Should().BeFalse();
        }
    }
}