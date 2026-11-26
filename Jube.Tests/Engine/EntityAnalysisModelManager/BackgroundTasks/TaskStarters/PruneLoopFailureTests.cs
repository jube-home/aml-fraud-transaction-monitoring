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
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.Context.Context;
using EntityAnalysisModelDomain = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters
{
    [Trait("Category", "Unit")]
    public sealed class PruneLoopFailureTests
    {
        private static (Context Context, TestLog Log, CancellationTokenProvider Provider) NewContext(string waitKey,
            Dictionary<string, string>? more = null)
        {
            var log = new TestLog();
            var provider = new CancellationTokenProvider();

            var context = new Context
            {
                Services =
                {
                    Log = log,
                    TaskCoordinator = new TaskCoordinator(provider),
                    DynamicEnvironment = TestDynamicEnvironment.Create(
                        new Dictionary<string, string>(more ?? []) { [waitKey] = "30" })
                }
            };

            context.EntityAnalysisModels.ActiveEntityAnalysisModels[1] = new EntityAnalysisModelDomain();

            return (context, log, provider);
        }

        private static async Task<int> RunUntilFailedTwiceAsync(Func<Task> start, TestLog log,
            CancellationTokenProvider provider, string marker)
        {
            var task = Task.Run(start);
            var deadline = DateTime.UtcNow.AddSeconds(20);

            while (log.Entries.Count(e => e.Level == "ERROR" && e.Message.Contains(marker)) < 2 &&
                   DateTime.UtcNow < deadline && !task.IsCompleted)
            {
                await Task.Delay(20);
            }

            var stoppedByItself = task.IsCompleted;

            provider.Cancel();
            await task.WaitAsync(TimeSpan.FromSeconds(20));

            stoppedByItself.Should().BeFalse("a failing cycle must not end the prune loop");

            return log.Entries.Count(e => e.Level == "ERROR" && e.Message.Contains(marker));
        }

        [Fact]
        public async Task TheCachePruneLoopLogsAFailingCycleAndRunsTheNextOneAsync()
        {
            var (context, log, provider) = NewContext("WaitCachePrune");

            var failures = await RunUntilFailedTwiceAsync(new CachePruneTaskStarter(context).StartAsync, log,
                provider, "A prune cycle for model");

            failures.Should().BeGreaterThanOrEqualTo(2);

            log.Entries.Should().NotContain(e => e.Message.Contains("CachePruneAsync: Has produced an error"),
                "the loop must survive the failure rather than end with the outer catch");
        }

        [Fact]
        public async Task TheLruJournalPruneLoopLogsAFailingCycleAndRunsTheNextOneAsync()
        {
            var (context, log, provider) = NewContext("WaitLruJournalPrune");

            var failures = await RunUntilFailedTwiceAsync(new LruJournalPruneTaskStarter(context).StartAsync, log,
                provider, "A prune cycle for model");

            failures.Should().BeGreaterThanOrEqualTo(2);

            log.Entries.Should().NotContain(e => e.Message.Contains("Lru Journal Prune: Has produced an error"));
        }

        [Fact]
        public async Task TheLruJournalPruneRemovesExpiredMembersOfTheJournalKeyedByTheModelGuidAsync()
        {
            var (context, log, provider) = NewContext("WaitLruJournalPrune", new Dictionary<string, string>
            {
                ["LruJournalMaxAgeInterval"] = "n",
                ["LruJournalMaxAgeValue"] = "1"
            });

            context.Services.CacheService = TestCacheService.Create(out var resp, log);

            var model = new EntityAnalysisModelDomain();
            model.Instance.Guid = Guid.NewGuid();
            model.Instance.TenantRegistryId = 1;
            context.EntityAnalysisModels.ActiveEntityAnalysisModels[1] = model;

            var key = $"LruJournal:1:{model.Instance.Guid:N}";
            await resp.SortedSetAddAsync(key, "expired", 0);
            await resp.SortedSetAddAsync(key, "current", DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeMilliseconds());

            var task = Task.Run(new LruJournalPruneTaskStarter(context).StartAsync);
            var deadline = DateTime.UtcNow.AddSeconds(20);

            while (await resp.SortedSetLengthAsync(key) > 1 && DateTime.UtcNow < deadline)
            {
                await Task.Delay(20);
            }

            provider.Cancel();
            await task.WaitAsync(TimeSpan.FromSeconds(20));

            (await resp.SortedSetLengthAsync(key)).Should().Be(1,
                "the journal is keyed by the model Guid, so the prune must be asked for that Guid");
        }
    }
}
