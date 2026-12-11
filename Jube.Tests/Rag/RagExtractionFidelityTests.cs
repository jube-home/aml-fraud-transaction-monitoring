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
using Jube.Rag.Chunking;
using Jube.Rag.Chunking.Models;
using Xunit;

namespace Jube.Test.Rag
{
    [Trait("Category", "Convention")]
    public sealed class RagExtractionFidelityTests : IDisposable
    {
        private readonly TemporaryTree tree = new();

        private readonly Lazy<ChunkPipelineResult> pipeline;

        private readonly HashSet<string> fixtureFiles = new(StringComparer.Ordinal);

        public RagExtractionFidelityTests()
        {
            var fixtureRoot = Path.Combine(CommittedCorpus.RepositoryRoot(), "Jube.Tests", "Rag", "Fixtures", "Tree");

            foreach (var file in Directory.EnumerateFiles(fixtureRoot, "*.txt", SearchOption.AllDirectories))
            {
                var relativePath = Path.GetRelativePath(fixtureRoot, file).Replace('\\', '/');
                relativePath = relativePath[..^".txt".Length];
                tree.Write(relativePath, File.ReadAllText(file));
                fixtureFiles.Add(relativePath);
            }

            pipeline = new Lazy<ChunkPipelineResult>(() =>
                ChunkPipeline.Run(tree.Root, new ChunkingOptions { IncludeGenerated = true }, CancellationToken.None));
        }

        public void Dispose()
        {
            tree.Dispose();
        }

        [Fact]
        public void EveryChunkOfAFixtureFileHashesToAChunkOfTheCommittedCorpus()
        {
            var missing = pipeline.Value.Chunks
                .Where(c => !CommittedCorpus.SourceFileByHash.ContainsKey(c.Hash))
                .Select(c => $"{c.RelativePath} :: {c.Kind} :: {c.QualifiedName}")
                .ToList();

            pipeline.Value.Chunks.Should().NotBeEmpty();
            missing.Should().BeEmpty("the chunk text is what existing embeddings are reused by");
        }

        [Fact]
        public void EveryChunkOfTheCommittedCorpusForTheFixtureFilesIsProducedByTheExtraction()
        {
            var produced = pipeline.Value.Chunks.Select(c => c.Hash).ToHashSet(StringComparer.Ordinal);

            var notProduced = CommittedCorpus.SourceFileByHash
                .Where(row => row.Value != null && fixtureFiles.Contains(row.Value) && !produced.Contains(row.Key))
                .Select(row => $"{row.Value} :: {row.Key}")
                .ToList();

            notProduced.Should().BeEmpty();
        }

        [Fact]
        public void TheFixtureFilesCoverTheChunkKindsTheFidelityClaimIsMadeFor()
        {
            var kinds = pipeline.Value.Chunks.Select(c => c.Kind).ToHashSet(StringComparer.Ordinal);

            kinds.Should().Contain([
                "File", "Type", "Method", "Constructor", "Destructor", "Operator", "ConversionOperator", "Property",
                "PropertyAccessor", "Indexer", "MemberBlock", "Page", "FrontMatter", "SectionGroup", "Section",
                "SectionPart", "TableRow", "Infrastructure"
            ]);
            pipeline.Value.Chunks.Should().Contain(c => c.QualifiedName.Contains("(continued "));
            pipeline.Value.Chunks.Should().Contain(c => c.Category == ChunkCategory.Infrastructure
                                                         && c.Markdown.Contains("Reference Cluster"));
        }
    }
}
