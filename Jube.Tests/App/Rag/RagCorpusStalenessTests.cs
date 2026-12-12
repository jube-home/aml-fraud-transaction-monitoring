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
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using FluentAssertions;
using Jube.App.Rag;
using Jube.Rag.Building;
using Jube.Rag.Building.Models;
using Jube.Rag.Chunking.Models;
using Jube.Test.Rag;
using Xunit;

namespace Jube.Test.App.Rag
{
    [Trait("Category", "Unit")]
    public sealed class RagCorpusStalenessTests
    {
        private static string[] VendoredDirectoryNames(string root)
        {
            var project = XDocument.Load(Path.Combine(root, "Jube.App", "Jube.App.csproj"));

            return project.Descendants("RagExcludedDirectories").Single().Value
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        [Fact]
        public async Task TheCorpusCommittedWithTheTreeIsExactlyWhatTheTreeChunksToNowAsync()
        {
            var root = CommittedCorpus.RepositoryRoot();
            var corpus = Path.Combine(root,
                RagGeneration.CorpusRelativeDirectory.Replace('/', Path.DirectorySeparatorChar));

            Directory.Exists(corpus).Should()
                .BeTrue("build Jube.App, or run it with --rag-corpus, to create the corpus");

            var report = await RagCorpusBuilder.BuildAsync(root, new RagCorpusOptions
            {
                CorpusDirectory = corpus,
                Check = true,
                Chunking = new ChunkingOptions
                {
                    IncludeGenerated = true,
                    ExcludedDirectoryNames = new System.Collections.Generic.HashSet<string>(
                        new ChunkingOptions().ExcludedDirectoryNames.Concat(VendoredDirectoryNames(root)),
                        StringComparer.OrdinalIgnoreCase),
                    ExcludedRelativeDirectories = new System.Collections.Generic.HashSet<string>(
                        [RagGeneration.CorpusRelativeDirectory], StringComparer.Ordinal)
                }
            }, CancellationToken.None);

            report.StaleSourceCount.Should().Be(0,
                "build Jube.App, or run it with --rag-corpus, after changing source or documentation");
        }
    }
}