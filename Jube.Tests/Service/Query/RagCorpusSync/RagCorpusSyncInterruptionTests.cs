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
using System.Threading;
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
    public sealed class RagCorpusSyncInterruptionTests(DatabaseFixture fx)
    {
        private static async Task<(SyntheticRagCorpus Corpus, List<SyntheticRagChunk> Moved, List<string> Obsolete)>
            LegacyAsync(RagCorpusSyncScenario scenario)
        {
            var corpus = SyntheticRagCorpus.Standard(3, 9);
            var identical = corpus.Chunks.Take(6).ToList();
            var moved = corpus.Chunks.Skip(6).Take(5).ToList();

            foreach (var chunk in identical)
            {
                await scenario.SeedChunkAsync(corpus, chunk);
            }

            foreach (var chunk in moved)
            {
                await scenario.SeedAsync(chunk.Hash, chunk.Content, null, chunk.Source, chunk.Start + 50,
                    chunk.End + 50, chunk.State == RagEmbeddingState.Embedded ? chunk.Vector : null);
            }

            var obsolete = new List<string>();

            for (var i = 0; i < 6; i++)
            {
                var text = $"legacy chunk {i}";
                obsolete.Add(Jube.Rag.Chunking.Hashing.Md5Hex(text));
                await scenario.SeedAsync(obsolete[i], text, null, "docs/Gone.md", i, i + 1,
                    SyntheticRagChunk.VectorFor(i));
            }

            corpus.Write();

            return (corpus, moved, obsolete);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4)]
        [InlineData(7)]
        [InlineData(9)]
        [InlineData(10)]
        [InlineData(11)]
        [InlineData(13)]
        [InlineData(14)]
        public async Task AnInterruptedRunLeavesNoAppliedRowAndRemovalsHappenOnlyAfterInsertsAndUpdatesAsync(
            int stopAfter)
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            var (corpus, moved, obsolete) = await LegacyAsync(scenario);

            using (corpus)
            {
                using var stop = new CancellationTokenSource();
                var batches = 0;
                var phases = new List<RagCorpusSyncPhase>();

                var options = RagCorpusSyncScenario.Fast(batchSize: 2);

                // ReSharper disable once AccessToDisposedClosure
                var act = async () => await scenario.Job(corpus, options, progress: p =>
                {
                    if (p.Phase == RagCorpusSyncPhase.Finished)
                    {
                        return;
                    }

                    phases.Add(p.Phase);

                    if (++batches == stopAfter)
                    {
#pragma warning disable AsyncFixer02
                        // ReSharper disable once AccessToDisposedClosure
                        stop.Cancel();
#pragma warning restore AsyncFixer02
                    }
                    // ReSharper disable once AccessToDisposedClosure
                }).RunAsync(stop.Token);

                await act.Should().ThrowAsync<OperationCanceledException>();

                var runs = await scenario.RunsAsync();

                runs.Should().ContainSingle(r => r.StatusId == (short)RagCorpusSyncStatus.Failed
                                                 && r.FailureId == (short)RagCorpusSyncFailure.Cancelled);
                runs.Should().NotContain(r => r.StatusId == (short)RagCorpusSyncStatus.Applied);

                var partial = await scenario.ChunksAsync();
                var removedAny = obsolete.Any(h => partial[h].Deleted == 1);

                if (removedAny)
                {
                    corpus.Chunks.Should().OnlyContain(c => partial.ContainsKey(c.Hash) && partial[c.Hash].Deleted == 0,
                        "removals are the last step, so every insert is already in");
                    moved.Should().OnlyContain(m => partial[m.Hash].StartLine == m.Start,
                        "removals are the last step, so every update is already done");
                }

                phases.Should().BeInAscendingOrder();

                // ReSharper disable once MethodSupportsCancellation
                var resumed = await scenario.Job(corpus, options).RunAsync();

                resumed.Outcome.Should().Be(RagCorpusSyncOutcome.Applied);
                RagCorpusSyncAssertions.LiveRowsEqualTheCorpus(await scenario.ChunksAsync(), corpus);
                (await scenario.ChunksAsync()).Where(r => obsolete.Contains(r.Key)).Should()
                    .OnlyContain(r => r.Value.Deleted == 1);

                var final = await scenario.RunsAsync();

                final.Last().StatusId.Should().Be((short)RagCorpusSyncStatus.Applied);
                (resumed.Counters.InsertedCount + resumed.Counters.UpdatedCount + resumed.Counters.RemovedCount)
                    .Should().BeLessThan(corpus.Chunks.Count - 6 + obsolete.Count,
                        "the resumed run has less to do than the first had");

                // ReSharper disable once MethodSupportsCancellation
                (await scenario.Job(corpus, options).RunAsync()).Outcome.Should().Be(RagCorpusSyncOutcome.InStep);
            }
        }

        [Fact]
        public async Task TwoStartersAtOnceHaveOneRunAndTheOtherExitOnTheLockAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard(2, 6);
            corpus.Write();

            var holding = new TaskCompletionSource();
            var release = new ManualResetEventSlim();

            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            var first = Task.Run(() => scenario.Job(corpus, RagCorpusSyncScenario.Fast(batchSize: 2), "first",
                p =>
                {
                    if (p.Phase == RagCorpusSyncPhase.Finished)
                    {
                        return;
                    }

                    holding.TrySetResult();
                    release.Wait(TimeSpan.FromSeconds(60));
                }).RunAsync());

            await holding.Task.WaitAsync(TimeSpan.FromSeconds(60));

            var second = await scenario.Job(corpus, host: "second").RunAsync();

            second.Outcome.Should().Be(RagCorpusSyncOutcome.LockNotAcquired);
            (await scenario.RunsAsync()).Should().ContainSingle().Which.HostName.Should().Be("first");

            release.Set();

            (await first).Outcome.Should().Be(RagCorpusSyncOutcome.Applied);
            RagCorpusSyncAssertions.LiveRowsEqualTheCorpus(await scenario.ChunksAsync(), corpus);
            (await scenario.RunsAsync()).Should().ContainSingle();
        }
    }
}