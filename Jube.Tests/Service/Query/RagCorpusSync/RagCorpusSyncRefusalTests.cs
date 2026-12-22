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

using System.IO;
using System.Linq;
using System.Text.Json;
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
    public sealed class RagCorpusSyncRefusalTests(DatabaseFixture fx)
    {
        private async Task<RagCorpusSyncScenario> LegacyScenarioAsync(SyntheticRagCorpus corpus)
        {
            var scenario = await RagCorpusSyncScenario.CreateAsync(fx);

            var seeded = corpus.Chunks.Where((_, i) => i % 2 == 0).Select(c => c.Hash).ToHashSet();

            await scenario.SeedFromCorpusAsync(corpus, c => seeded.Contains(c.Hash));
            await scenario.SeedAsync("0123456789abcdef0123456789abcdef", "legacy only", null, "docs/Gone.md", 1, 2,
                SyntheticRagChunk.VectorFor(3));

            return scenario;
        }

        private static async Task AssertRefusedAsync(RagCorpusSyncScenario scenario, SyntheticRagCorpus corpus,
            RagCorpusSyncFailure expected)
        {
            var before = await scenario.ChunksAsync();

            var result = await scenario.Job(corpus).RunAsync();

            result.Outcome.Should().Be(RagCorpusSyncOutcome.Failed);
            result.Failure.Should().Be(expected);
            result.Counters.InsertedCount.Should().Be(0);
            result.Counters.RemovedCount.Should().Be(0);

            RagCorpusSyncAssertions.NothingWasWritten(before, await scenario.ChunksAsync());
            (await scenario.ChunksAsync()).Values.Should().OnlyContain(r => r.Deleted == 0);

            var run = (await scenario.RunsAsync()).Last();

            run.StatusId.Should().Be((short)RagCorpusSyncStatus.Failed);
            run.FailureId.Should().Be((short)expected);
            run.CompletedDate.Should().NotBeNull();
        }

        [Fact]
        public async Task ACorpusFileThatCannotBeReadIsRefusedAndNothingIsWrittenAsync()
        {
            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Write();
            await using var scenario = await LegacyScenarioAsync(corpus);

            File.WriteAllBytes(corpus.FilePath(corpus.Chunks[3].Source), [1, 2, 3, 4, 5, 6, 7, 8]);

            await AssertRefusedAsync(scenario, corpus, RagCorpusSyncFailure.FileUnreadable);
        }

        [Fact]
        public async Task AChunkWhoseContentDoesNotHashToItsHashIsRefusedAndNothingIsWrittenAsync()
        {
            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Write();
            await using var scenario = await LegacyScenarioAsync(corpus);

            var victim = corpus.Chunks[5];

            corpus.Rewrite(victim.Source, f => f.Rows.Single(r => r.Hash == victim.Hash).Content =
                "tampered text that does not hash to the name");

            await AssertRefusedAsync(scenario, corpus, RagCorpusSyncFailure.ChunkInvalid);
        }

        [Fact]
        public async Task AChunkWhoseVectorIsNotOfTheCorpusWidthIsRefusedAsync()
        {
            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Write();
            await using var scenario = await LegacyScenarioAsync(corpus);

            var victim = corpus.Chunks.First(c => c.State == RagEmbeddingState.Embedded);

            corpus.Rewrite(victim.Source, f => f.Rows.Single(r => r.Hash == victim.Hash).Embedding = new byte[14]);

            await AssertRefusedAsync(scenario, corpus, RagCorpusSyncFailure.ChunkInvalid);
        }

        [Fact]
        public async Task AFileWhoseHeaderNamesAnotherSourceIsRefusedAndNothingIsWrittenAsync()
        {
            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Write();
            await using var scenario = await LegacyScenarioAsync(corpus);

            corpus.Rewrite(corpus.Chunks[6].Source, f => f.SourceFile = "docs/Elsewhere.md");

            await AssertRefusedAsync(scenario, corpus, RagCorpusSyncFailure.FileUnreadable);
        }

        [Fact]
        public async Task AFileOfAnotherFormatVersionIsRefusedAndNothingIsWrittenAsync()
        {
            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Write();
            await using var scenario = await LegacyScenarioAsync(corpus);

            corpus.Rewrite(corpus.Chunks[0].Source, f => f.FormatVersion = 1);

            await AssertRefusedAsync(scenario, corpus, RagCorpusSyncFailure.FileUnreadable);
        }

        [Fact]
        public async Task AHashInTwoFilesIsRefusedAndNothingIsWrittenAsync()
        {
            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Write();
            await using var scenario = await LegacyScenarioAsync(corpus);

            var original = corpus.Chunks[1];
            var other = corpus.Chunks.First(c => c.Source != original.Source);

            // ReSharper disable once AccessToDisposedClosure
            corpus.Rewrite(other.Source, f => f.Rows.Add(corpus.Row(original)));

            await AssertRefusedAsync(scenario, corpus, RagCorpusSyncFailure.DuplicateHash);
        }

        [Fact]
        public async Task AStrayFileInTheCorpusThatIsNotACorpusFileIsRefusedAndNothingIsWrittenAsync()
        {
            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Write();
            await using var scenario = await LegacyScenarioAsync(corpus);

            File.WriteAllBytes(Path.Combine(corpus.Directory, "docs", "Stray.md.msgpack"), [1, 2, 3]);

            await AssertRefusedAsync(scenario, corpus, RagCorpusSyncFailure.FileUnreadable);
        }

        [Fact]
        public async Task AMissingCorpusDirectoryAndAnEmptyOneAreRefusedAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = new SyntheticRagCorpus();

            var missing = await scenario.Job(null, directory: Path.Combine(corpus.Directory, "nowhere")).RunAsync();
            var empty = await scenario.Job(corpus).RunAsync();

            missing.Failure.Should().Be(RagCorpusSyncFailure.CorpusMissing);
            empty.Failure.Should().Be(RagCorpusSyncFailure.CorpusMissing);
            (await scenario.RunsAsync()).Should()
                .OnlyContain(r => r.FailureId == (short)RagCorpusSyncFailure.CorpusMissing);
        }

        [Fact]
        public async Task ACorpusFarSmallerThanTheTableIsRefusedUnlessForcedAsync()
        {
            using var big = SyntheticRagCorpus.Standard(4, 10);
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await scenario.SeedFromCorpusAsync(big);

            using var small = SyntheticRagCorpus.Standard(1, 3);
            small.Write();

            var before = await scenario.ChunksAsync();

            var refused = await scenario.Job(small).RunAsync();

            refused.Failure.Should().Be(RagCorpusSyncFailure.ImplausiblySmall);
            RagCorpusSyncAssertions.NothingWasWritten(before, await scenario.ChunksAsync());

            var forced = await scenario.Job(small, RagCorpusSyncScenario.Fast(force: true)).RunAsync();

            forced.Outcome.Should().Be(RagCorpusSyncOutcome.Applied);
            (await scenario.ChunksAsync()).Values.Count(r => r.Deleted == 0).Should().Be(small.Chunks.Count);
        }

        [Fact]
        public async Task ACorpusOlderThanOneAlreadyAppliedIsRefusedUnlessForcedAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var older = SyntheticRagCorpus.Standard(2, 5);
            older.Write();

            (await scenario.Job(older).RunAsync()).Outcome.Should().Be(RagCorpusSyncOutcome.Applied);

            older.Add("docs/Area0/page0.md", RagEmbeddingState.Embedded, "A chunk added by the newer image");
            older.Write();

            (await scenario.Job(older).RunAsync()).Outcome.Should().Be(RagCorpusSyncOutcome.Applied);

            var newerDigest = older.Digest();
            older.Remove(older.Chunks.Last());
            older.Write();

            var before = await scenario.ChunksAsync();
            var refused = await scenario.Job(older).RunAsync();

            refused.Failure.Should().Be(RagCorpusSyncFailure.Superseded);
            RagCorpusSyncAssertions.NothingWasWritten(before, await scenario.ChunksAsync());
            (await scenario.RunsAsync()).Last().Sha256.Should().NotBe(newerDigest);

            var forced = await scenario.Job(older, RagCorpusSyncScenario.Fast(force: true)).RunAsync();

            forced.Outcome.Should().Be(RagCorpusSyncOutcome.Applied);
        }

        [Fact]
        public async Task TheWholeDirectoryIsValidatedBeforeTheFirstWriteAsync()
        {
            using var corpus = SyntheticRagCorpus.Standard(6, 12);
            corpus.Write();
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);

            var last = corpus.Chunks.Last(c => c.Source == corpus.Chunks.Max(m => m.Source));

            corpus.Rewrite(last.Source, f => f.Rows.Single(r => r.Hash == last.Hash).Content = "tampered");

            var result = await scenario.Job(corpus, RagCorpusSyncScenario.Fast(batchSize: 2)).RunAsync();

            result.Failure.Should().Be(RagCorpusSyncFailure.ChunkInvalid);
            (await scenario.ChunksAsync()).Should().BeEmpty("no earlier batch may have been written");
        }

        [Fact]
        public async Task ADatabaseFailureIsRecordedAsACategoryAndItsTextAppearsNowhereAsync()
        {
            const string marker = "ZZ-SECRET-DATABASE-TEXT";

            using var corpus = SyntheticRagCorpus.Standard();
            corpus.Write();
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);

            await scenario.NonQueryAsync($"""
                                          CREATE FUNCTION "{scenario.Schema}".refuse_insert() RETURNS trigger LANGUAGE plpgsql
                                          AS $function$ BEGIN RAISE EXCEPTION '{marker}'; END $function$;
                                          CREATE TRIGGER refuse_insert BEFORE INSERT ON "{scenario.Schema}"."AskJoobyRagChunk"
                                          FOR EACH ROW EXECUTE FUNCTION "{scenario.Schema}".refuse_insert();
                                          """);

            var result = await scenario.Job(corpus).RunAsync();

            result.Outcome.Should().Be(RagCorpusSyncOutcome.Failed);
            result.Failure.Should().Be(RagCorpusSyncFailure.DatabaseFailure);

            var run = (await scenario.RunsAsync()).Single();

            run.FailureId.Should().Be((short)RagCorpusSyncFailure.DatabaseFailure);
            run.StatusId.Should().Be((short)RagCorpusSyncStatus.Failed);

            JsonSerializer.Serialize(run).Should().NotContain(marker);
            JsonSerializer.Serialize(result).Should().NotContain(marker);
            scenario.Log.Entries.Should().OnlyContain(e => !e.Message.Contains(marker) && e.Exception == null);
            scenario.Log.Entries.Should().Contain(e => e.Level == "ERROR" && e.Message.Contains("SQLSTATE"));
        }
    }
}