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
using System.Linq;
using System.Text;
using FluentAssertions;
using Jube.Rag.Chunking;
using Jube.Rag.Chunking.Models;
using Jube.Rag.Infrastructure;
using Jube.Rag.Links;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Unit")]
    public sealed class InfrastructureChunkerTests
    {
        private static readonly SourceLinks jube = new(
            "https://github.com/jube-home/aml-fraud-transaction-monitoring/blob/master",
            "https://jube-home.github.io/aml-fraud-transaction-monitoring",
            "docs");

        private static List<RenderedChunk> Chunk(string path, string text, bool referenceCluster = true) =>
            InfrastructureChunker.Chunk(path, text, jube, referenceCluster);

        private static string BigCompose(int services)
        {
            var sb = new StringBuilder();
            sb.AppendLine("services:");
            for (var i = 0; i < services; i++)
            {
                sb.AppendLine($"  service{i}:");
                sb.AppendLine($"    image: jube/service{i}:1.0");
                sb.AppendLine("    environment:");
                for (var e = 0; e < 20; e++)
                {
                    sb.AppendLine($"      - SOME_LONG_ENVIRONMENT_VARIABLE_NAME_{e}=some long-ish value {e}");
                }
            }

            sb.AppendLine("volumes:");
            sb.AppendLine("  pgdata:");
            return sb.ToString();
        }

        [Fact]
        public void EveryClusterChunkCarriesTheReferenceClusterCaveat()
        {
            var chunks = Chunk("Jube.Cluster/patroni/patroni1.yml", "scope: postgres-cluster\nname: patroni1\n");

            chunks.Should().NotBeEmpty();
            chunks.Should().OnlyContain(c => c.Markdown.Contains("Jube Reference Cluster"));
            chunks[0].Markdown.Should().Contain("may have").And.Contain("diverged")
                .And.Contain("tool call").And.Contain("manually uploaded chunk");
        }

        [Fact]
        public void YamlOutsideTheClusterIsStillInfrastructureButClaimsNothingAboutTheCluster()
        {
            var chunks = Chunk("docs/_config.yml", "remote_theme: just-the-docs/just-the-docs\n",
                referenceCluster: false);

            chunks.Should().OnlyContain(c => c.Category == ChunkCategory.Infrastructure);
            chunks.Should().OnlyContain(c => !c.Markdown.Contains("Reference Cluster"));
        }

        [Fact]
        public void SmallFileStaysOneChunkThatIsItsOwnRootAndLeaf()
        {
            var chunks = Chunk("Jube.Cluster/redis/redis.conf", "maxmemory 2gb\nappendonly yes\n");

            chunks.Should().HaveCount(1);
            chunks[0].Kind.Should().Be("Infrastructure");
            chunks[0].ParentHash.Should().BeNull();
            chunks[0].IsMatchTarget.Should()
                .BeTrue("a whole-file infrastructure chunk is the thing a vector search should match");
        }

        [Fact]
        public void ShellScriptIsNeverSplitHoweverLongItIs()
        {
            var script = "#!/bin/sh\n" + string.Join("\n", Enumerable.Range(0, 2000).Select(i => $"echo line {i}"));

            Chunk("Jube.Cluster/backup.sh", script).Should().HaveCount(1);
        }

        [Fact]
        public void OversizedYamlSplitsPerTopLevelKeyUnderAContainerChunk()
        {
            var chunks = Chunk("Jube.Cluster/docker-compose.yml", BigCompose(services: 45));

            var container = chunks.Should().ContainSingle(c => c.Kind == "InfrastructureFile").Subject;
            container.ParentHash.Should().BeNull();
            container.IsMatchTarget.Should()
                .BeFalse("the container is an index, not a vector-search target");

            var leaves = chunks.Where(c => c.Kind == "ConfigBlock").ToList();
            leaves.Should().OnlyContain(c => c.ParentHash == container.Hash);
            leaves.Should().OnlyContain(c => c.IsMatchTarget);
        }

        [Fact]
        public void AnOversizedKeySplitsOneLevelDeeperSoEachServiceIsItsOwnChunk()
        {
            var chunks = Chunk("Jube.Cluster/docker-compose.yml", BigCompose(services: 45));
            var leaves = chunks.Where(c => c.Kind == "ConfigBlock").ToList();

            leaves.Select(c => c.Name).Should().Contain("services.service0")
                .And.Contain("services.service44")
                .And.NotContain("services", "the whole services block was too big to stay one chunk");
            leaves.Should().Contain(c => c.Name == "volumes");
        }

        [Fact]
        public void ContainerListsItsKeysInsteadOfDuplicatingEveryLeafsBytes()
        {
            var chunks = Chunk("Jube.Cluster/docker-compose.yml", BigCompose(services: 45));
            var container = chunks.First(c => c.Kind == "InfrastructureFile");

            container.Markdown.Should().Contain("Keys in this file");
            container.Markdown.Length.Should()
                .BeLessThan(chunks.Where(c => c.Kind == "ConfigBlock").Sum(c => c.Markdown.Length) / 2);
        }

        [Fact]
        public void EveryChunkCarriesTheGitHubLinkAndTheInfrastructureCategory()
        {
            var chunks = Chunk("Jube.Cluster/patroni/Dockerfile", "FROM postgres:16\nRUN apt-get update\n");

            chunks.Should().OnlyContain(c => c.Category == ChunkCategory.Infrastructure);
            chunks[0].Markdown.Should().Contain(
                "- **Link:** https://github.com/jube-home/aml-fraud-transaction-monitoring/blob/master/Jube.Cluster/patroni/Dockerfile");
            chunks[0].Markdown.Should().Contain("```dockerfile");
        }

        [Fact]
        public void ConfigIsFencedSoIndentationSensitiveMaterialSurvives()
        {
            var chunks = Chunk("Jube.Cluster/patroni/patroni1.yml", "bootstrap:\n  dcs:\n    ttl: 30\n");

            chunks[0].Markdown.Should().Contain("```yaml").And.Contain("  dcs:\n    ttl: 30");
        }

        [Fact]
        public void ChunkingIsDeterministicSoHashesAreStableAcrossRuns()
        {
            var text = BigCompose(services: 10);

            var first = Chunk("Jube.Cluster/docker-compose.yml", text).Select(c => c.Hash);
            var second = Chunk("Jube.Cluster/docker-compose.yml", text).Select(c => c.Hash);

            first.Should().Equal(second);
        }

        [Fact]
        public void LineNumbersArePopulatedButNeverPartOfTheHashedText()
        {
            var chunks = Chunk("Jube.Cluster/docker-compose.yml", BigCompose(services: 45));
            var leaf = chunks.First(c => c is { Kind: "ConfigBlock", Name: "volumes" });

            leaf.StartLine.Should().BeGreaterThan(1);
            leaf.EndLine.Should().BeGreaterThanOrEqualTo(leaf.StartLine);
            leaf.Markdown.Should().NotContain($"lines {leaf.StartLine}");
        }
    }
}