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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Rag.Building.Models;
using Jube.Service.Query.RagCorpusSync.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Service.Query.RagCorpusSync
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RagCorpusSyncJobTests(DatabaseFixture fx)
    {
        [Fact]
        public async Task AnEmptyTableIsFilledWithExactlyTheCorpusAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Write();

            var result = await scenario.Job(corpus).RunAsync();

            result.Outcome.Should().Be(RagCorpusSyncOutcome.Applied);
            result.Counters.InsertedCount.Should().Be(corpus.Chunks.Count);
            result.Counters.UpdatedCount.Should().Be(0);
            result.Counters.RemovedCount.Should().Be(0);
            RagCorpusSyncAssertions.LiveRowsEqualTheCorpus(await scenario.ChunksAsync(), corpus);

            var run = (await scenario.RunsAsync()).Should().ContainSingle().Which;

            run.StatusId.Should().Be((short)RagCorpusSyncStatus.Applied);
            run.FailureId.Should().BeNull();
            run.Sha256.Should().Be(corpus.Digest());
            run.InsertedCount.Should().Be(corpus.Chunks.Count);
            run.ChunkCount.Should().Be(corpus.Chunks.Count);
            run.PendingCount.Should().Be(corpus.Chunks.Count(c => c.State == RagEmbeddingState.Pending));
            run.CompletedDate.Should().NotBeNull();
        }

        [Fact]
        public async Task ATableAlreadyInStepIsOneDigestComparisonAndNoWritesAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Write();

            await scenario.Job(corpus).RunAsync();

            var before = await scenario.ChunksAsync();
            var runs = await scenario.RunsAsync();
            var runXmin = await scenario.RunXminAsync(runs.Single().Id);

            var second = await scenario.Job(corpus, host: "another-host").RunAsync();

            second.Outcome.Should().Be(RagCorpusSyncOutcome.InStep);
            RagCorpusSyncAssertions.NothingWasWritten(before, await scenario.ChunksAsync());
            (await scenario.RunsAsync()).Should().HaveCount(1, "an unchanged corpus records no run");
            (await scenario.RunXminAsync(runs.Single().Id)).Should().Be(runXmin);
        }

        [Fact]
        public async Task TouchingEveryFileOfAnUnchangedCorpusStillSkipsTheSyncAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Write();

            await scenario.Job(corpus).RunAsync();

            foreach (var file in System.IO.Directory.EnumerateFiles(corpus.Directory, "*",
                         System.IO.SearchOption.AllDirectories))
            {
                System.IO.File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddDays(-9));
            }

            (await scenario.Job(corpus).RunAsync()).Outcome.Should().Be(RagCorpusSyncOutcome.InStep);
        }

        [Fact]
        public async Task ALegacyTableConvergesToTheCorpusByHashWritingOnlyTheDifferenceAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard(3, 8);

            var identical = corpus.Chunks.Take(8).ToList();
            var moved = corpus.Chunks.Skip(8).Take(3).ToList();
            var gainsVector = corpus.Chunks.Skip(11).Where(c => c.State == RagEmbeddingState.Embedded).Take(2).ToList();

            foreach (var chunk in identical)
            {
                await scenario.SeedChunkAsync(corpus, chunk);
            }

            foreach (var chunk in moved)
            {
                await scenario.SeedAsync(chunk.Hash, chunk.Content, "legacyparent", chunk.Source, chunk.Start + 100,
                    chunk.End + 100,
                    chunk.State == RagEmbeddingState.Embedded ? SyntheticRagChunk.VectorFor(77) : null);
            }

            foreach (var chunk in gainsVector)
            {
                await scenario.SeedAsync(chunk.Hash, chunk.Content, chunk.Parent, chunk.Source, chunk.Start, chunk.End,
                    null);
            }

            var obsolete = new[] { "legacy one", "legacy two", "legacy three" };

            foreach (var text in obsolete)
            {
                await scenario.SeedAsync(Jube.Rag.Chunking.Hashing.Md5Hex(text), text, null, "docs/Gone.md", 1, 2,
                    SyntheticRagChunk.VectorFor(5));
            }

            corpus.Write();

            var before = await scenario.ChunksAsync();

            var result = await scenario.Job(corpus).RunAsync();

            var after = await scenario.ChunksAsync();

            result.Outcome.Should().Be(RagCorpusSyncOutcome.Applied);
            result.Counters.InsertedCount.Should().Be(corpus.Chunks.Count - identical.Count - moved.Count);
            result.Counters.UpdatedCount.Should().Be(moved.Count);
            result.Counters.RemovedCount.Should().Be(obsolete.Length);
            result.Counters.UnchangedCount.Should().Be(identical.Count);
            RagCorpusSyncAssertions.LiveRowsEqualTheCorpus(after, corpus);

            foreach (var chunk in identical)
            {
                after[chunk.Hash].Xmin.Should().Be(before[chunk.Hash].Xmin, "an identical row is not written");
            }

            foreach (var chunk in moved)
            {
                after[chunk.Hash].Xmin.Should().NotBe(before[chunk.Hash].Xmin);
                after[chunk.Hash].Embedding.Should().Be(before[chunk.Hash].Embedding,
                    "a metadata update never touches the vector");
            }

            foreach (var chunk in gainsVector)
            {
                before[chunk.Hash].Embedding.Should().BeNull();
                after[chunk.Hash].Embedding.Should().NotBeNull();
            }

            foreach (var text in obsolete)
            {
                var row = after[Jube.Rag.Chunking.Hashing.Md5Hex(text)];

                row.Deleted.Should().Be(1);
                row.Embedding.Should().BeNull("the vector of a removed chunk is cleared");
                row.DeletedUser.Should().Be("RagCorpusSync");
            }
        }

        [Fact]
        public async Task ChangingOneSourceWritesOnlyTheHashesThatChangedAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Write();

            await scenario.Job(corpus).RunAsync();

            var before = await scenario.ChunksAsync();
            var victim = corpus.Chunks.First(c => c.State == RagEmbeddingState.Embedded);
            var oldHash = victim.Hash;

            victim.Content += " Now with an extra sentence.";
            corpus.Write();

            var result = await scenario.Job(corpus).RunAsync();
            var after = await scenario.ChunksAsync();

            var neighbours = corpus.Chunks.Where(c => c != victim && c.Source == victim.Source).ToList();

            result.Counters.InsertedCount.Should().Be(1);
            result.Counters.RemovedCount.Should().Be(1);
            result.Counters.UpdatedCount.Should().Be(neighbours.Count,
                "the other chunks of the changed source take its new source hash");
            after[oldHash].Deleted.Should().Be(1);
            after[victim.Hash].Deleted.Should().Be(0);
            neighbours.Should().NotBeEmpty();

            foreach (var chunk in neighbours)
            {
                after[chunk.Hash].SourceHash.Should().Be(corpus.SourceHashOf(victim.Source)).And
                    .NotBe(before[chunk.Hash].SourceHash);
                after[chunk.Hash].Embedding.Should().Be(before[chunk.Hash].Embedding);
            }

            foreach (var chunk in corpus.Chunks.Where(c => c.Source != victim.Source))
            {
                after[chunk.Hash].Xmin.Should().Be(before[chunk.Hash].Xmin);
            }
        }

        [Fact]
        public async Task ShiftingTheLinesOfAChunkUpdatesItsMetadataAndLeavesItsVectorAloneAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Write();

            await scenario.Job(corpus).RunAsync();

            var before = await scenario.ChunksAsync();
            var chunk = corpus.Chunks.First(c => c.State == RagEmbeddingState.Embedded);

            chunk.Start += 40;
            chunk.End += 40;
            corpus.Write();

            var result = await scenario.Job(corpus).RunAsync();
            var after = await scenario.ChunksAsync();

            result.Counters.UpdatedCount.Should().Be(1);
            result.Counters.InsertedCount.Should().Be(0);
            after[chunk.Hash].StartLine.Should().Be(chunk.Start);
            after[chunk.Hash].Embedding.Should().Be(before[chunk.Hash].Embedding);
        }

        [Fact]
        public async Task ARemovedChunkIsLoggedDeletedWithItsVectorClearedAndRevivedWithItsVectorWhenItReturnsAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Write();

            await scenario.Job(corpus).RunAsync();

            var chunk = corpus.Chunks.First(c => c.State == RagEmbeddingState.Embedded);

            corpus.Remove(chunk);
            corpus.Write();

            await scenario.Job(corpus).RunAsync();

            var removed = (await scenario.ChunksAsync())[chunk.Hash];

            removed.Deleted.Should().Be(1);
            removed.Embedding.Should().BeNull();

            corpus.Chunks.Should().NotContain(chunk);
            corpus.Add(chunk.Source, RagEmbeddingState.Embedded, chunk.Content, chunk.Parent);
            var returned = corpus.Chunks.Last();
            returned.Vector = chunk.Vector;
            returned.Start = chunk.Start;
            returned.End = chunk.End;
            corpus.Write();

            var result = await scenario.Job(corpus, RagCorpusSyncScenario.Fast(force: true)).RunAsync();
            var revived = (await scenario.ChunksAsync())[chunk.Hash];

            result.Outcome.Should().Be(RagCorpusSyncOutcome.Applied,
                "the restored corpus has the digest of the first run, which only a forced sync applies again");
            result.Counters.InsertedCount.Should().Be(1);
            revived.Deleted.Should().Be(0);
            revived.DeletedUser.Should().BeNull();
            revived.Embedding.Should().NotBeNull();
        }

        [Fact]
        public async Task APendingRowGainsItsVectorWhenALaterCorpusHasItAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard();
            var pending = corpus.Chunks.First(c => c.State == RagEmbeddingState.Pending);
            corpus.Write();

            await scenario.Job(corpus).RunAsync();

            (await scenario.ChunksAsync())[pending.Hash].Embedding.Should().BeNull();

            corpus.Embed(pending);
            corpus.Write();

            var result = await scenario.Job(corpus).RunAsync();

            result.Counters.InsertedCount.Should().Be(1);
            (await scenario.ChunksAsync())[pending.Hash].Embedding.Should().NotBeNull();
        }

        [Fact]
        public async Task AnExistingVectorIsNeverReplacedByNullWhenTheCorpusListsTheChunkAsPendingAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard();
            var chunk = corpus.Chunks.First(c => c.State == RagEmbeddingState.Embedded);

            await scenario.SeedFromCorpusAsync(corpus);

            var before = await scenario.ChunksAsync();

            chunk.State = RagEmbeddingState.Pending;
            chunk.Vector = null;
            corpus.Write();

            var result = await scenario.Job(corpus).RunAsync();
            var after = await scenario.ChunksAsync();

            result.Outcome.Should().Be(RagCorpusSyncOutcome.Applied);
            result.Counters.InsertedCount.Should().Be(0);
            after[chunk.Hash].Embedding.Should().NotBeNull();
            after[chunk.Hash].Xmin.Should().Be(before[chunk.Hash].Xmin);
        }

        [Fact]
        public async Task ProgressCountersAreMonotonicAndTheFourCountsAddUpAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard(4, 10);
            corpus.Write();

            var seen = new List<RagCorpusSyncProgress>();

            var result = await scenario.Job(corpus, RagCorpusSyncScenario.Fast(batchSize: 3), progress: seen.Add)
                .RunAsync();

            seen.Should().NotBeEmpty();

            for (var i = 1; i < seen.Count; i++)
            {
                seen[i].Counters.InsertedCount.Should().BeGreaterThanOrEqualTo(seen[i - 1].Counters.InsertedCount);
                seen[i].Counters.UpdatedCount.Should().BeGreaterThanOrEqualTo(seen[i - 1].Counters.UpdatedCount);
                seen[i].Counters.RemovedCount.Should().BeGreaterThanOrEqualTo(seen[i - 1].Counters.RemovedCount);
            }

            seen.Last().Phase.Should().Be(RagCorpusSyncPhase.Finished);

            var counters = result.Counters;

            (counters.InsertedCount + counters.UpdatedCount + counters.UnchangedCount).Should().Be(counters.ChunkCount);
            counters.InsertedCount.Should().Be(counters.InsertPlannedCount);
            counters.FilesRead.Should().Be(counters.FileCount).And.Be(4);
        }

        [Fact]
        public async Task TheRunRecordsTheHostNameAndUtcDatesAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard(1, 3);
            corpus.Write();

            var before = DateTime.UtcNow.AddMinutes(-1);

            await scenario.Job(corpus, host: Environment.MachineName).RunAsync();

            var run = (await scenario.RunsAsync()).Single();

            run.HostName.Should().Be(Environment.MachineName);
            run.StartedDate.Should().BeAfter(before).And.BeOnOrBefore(DateTime.UtcNow);
            run.UpdatedDate.Should().BeOnOrAfter(run.StartedDate);
            run.CompletedDate.Should().BeOnOrAfter(run.StartedDate);
            run.Guid.Should().NotBeEmpty();
        }

        [Fact]
        public async Task ARunLeftRunningByAKilledNodeIsMarkedCancelledByTheNextRunAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard(1, 3);
            corpus.Write();

            await scenario.NonQueryAsync($"""
                                          INSERT INTO "{scenario.Schema}"."RagHash" ("Guid", "HostName", "Sha256", "StatusId", "StartedDate", "UpdatedDate")
                                          VALUES (gen_random_uuid(), 'dead-node', 'abc', 1, now() at time zone 'utc', now() at time zone 'utc')
                                          """);

            await scenario.Job(corpus).RunAsync();

            var runs = await scenario.RunsAsync();

            runs.Should().HaveCount(2);
            runs[0].StatusId.Should().Be((short)RagCorpusSyncStatus.Failed);
            runs[0].FailureId.Should().Be((short)RagCorpusSyncFailure.Cancelled);
            runs[1].StatusId.Should().Be((short)RagCorpusSyncStatus.Applied);
        }

        [Fact]
        public async Task ACorpusWrittenByTheGeneratorBuildIsReadAndSyncedAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var sandbox = new Rag.Building.RagCorpusSandbox();

            var report = await sandbox.BuildAsync(new RagCorpusOptions
            {
                CorpusDirectory = sandbox.CorpusDirectory,
                Chunking = new Jube.Rag.Chunking.Models.ChunkingOptions { IncludeGenerated = true }
            });

            var before = sandbox.Files();

            var result = await scenario.Job(null, directory: sandbox.CorpusDirectory).RunAsync();

            result.Outcome.Should().Be(RagCorpusSyncOutcome.Applied);
            result.Counters.InsertedCount.Should().BeGreaterThan(0);
            result.Counters.InsertedCount.Should().Be(result.Counters.ChunkCount);
            report.PendingCount.Should().BeGreaterThan(0);
            result.Counters.PendingCount.Should().Be(report.PendingCount);

            var rows = await scenario.ChunksAsync();

            rows.Values.Should().OnlyContain(r => r.Deleted == 0);
            rows.Values.Count(r => r.Embedding == null).Should().Be(
                sandbox.Rows().Values.Count(r => r.EmbeddingStateId != (byte)RagEmbeddingState.Embedded),
                "a chunk without a vector in the corpus is loaded without one and found by its text");
            scenario.Console.Should().Contain(l =>
                l.Contains("COMPLETE") && l.Contains($"{report.PendingCount} chunks have no vector"));

            var after = sandbox.Files();

            after.Keys.Should().BeEquivalentTo(before.Keys);

            foreach (var (path, content) in before)
            {
                after[path].Bytes.Should().Equal(content.Bytes, "the sync only reads the corpus directory");
            }

            (await scenario.Job(null, directory: sandbox.CorpusDirectory).RunAsync()).Outcome
                .Should().Be(RagCorpusSyncOutcome.InStep);
        }

        [Theory]
        [InlineData(11)]
        [InlineData(2026)]
        [InlineData(90210)]
        public async Task AfterEveryRandomChangeTheLiveRowsEqualTheCorpusTheCountsAddUpAndASecondSyncWritesNothingAsync(
            int seed)
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard(5, 12);
            var random = new Random(seed);
            corpus.Write();

            await scenario.Job(corpus).RunAsync();

            for (var round = 0; round < 6; round++)
            {
                var changes = random.Next(1, 8);

                for (var i = 0; i < changes; i++)
                {
                    var chunks = corpus.Chunks.ToList();

                    switch (random.Next(5))
                    {
                        case 0:
                            corpus.Add($"docs/Area{random.Next(5)}/page{random.Next(5)}.md",
                                random.Next(2) == 0 ? RagEmbeddingState.Embedded : RagEmbeddingState.Pending,
                                $"Random chunk {seed}-{round}-{i}");
                            break;
                        case 1:
                            corpus.Remove(chunks[random.Next(chunks.Count)]);
                            break;
                        case 2:
                            var moved = chunks[random.Next(chunks.Count)];
                            moved.Start += random.Next(1, 30);
                            moved.End = moved.Start + 3;
                            break;
                        case 3:
                            var pending = chunks.FirstOrDefault(c => c.State == RagEmbeddingState.Pending);

                            if (pending is not null)
                            {
                                corpus.Embed(pending);
                            }

                            break;
                        default:
                            var reparented = chunks[random.Next(chunks.Count)];
                            reparented.Parent = chunks[random.Next(chunks.Count)].Hash;
                            break;
                    }
                }

                corpus.Write();

                var result = await scenario.Job(corpus).RunAsync();
                var rows = await scenario.ChunksAsync();

                RagCorpusSyncAssertions.LiveRowsEqualTheCorpus(rows, corpus);

                if (result.Outcome == RagCorpusSyncOutcome.Applied)
                {
                    (result.Counters.InsertedCount + result.Counters.UpdatedCount + result.Counters.UnchangedCount)
                        .Should().Be(result.Counters.ChunkCount);
                }

                var again = await scenario.Job(corpus).RunAsync();

                again.Outcome.Should().Be(RagCorpusSyncOutcome.InStep);
                RagCorpusSyncAssertions.NothingWasWritten(rows, await scenario.ChunksAsync());
            }
        }
    }
}