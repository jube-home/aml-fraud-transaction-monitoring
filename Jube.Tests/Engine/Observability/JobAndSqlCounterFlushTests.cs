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
using System.Net;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Observability;
using Jube.Data.Poco;
using Jube.Engine.BackgroundTasks.TaskStarters;
using Jube.Engine.Observability;
using Jube.BackgroundJobs;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using Jube.Data.Observability.Models;

namespace Jube.Test.Engine.Observability
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class JobAndSqlCounterFlushTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Instance = "ZzTestFlushInstance";
        private readonly BackgroundJobRegistry registry = new();

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.BackgroundJobPerformanceCounter.Where(w => w.Instance == Instance).DeleteAsync();
            await dbContext.DynamicSqlPerformanceCounter.Where(w => w.Instance == Instance).DeleteAsync();
        }

        [Fact]
        public async Task EveryRegisteredJobGetsARowEvenWhenItDidNothingAndTheCountersResetAsync()
        {
            var busy = registry.Register("ZzTestFlushBusy" + Guid.NewGuid().ToString("N"));
            var idle = registry.Register("ZzTestFlushIdle" + Guid.NewGuid().ToString("N"));
            busy.Started();
            idle.Started();
            idle.Ended(new InvalidOperationException("dead on arrival"));

            using (var run = busy.Start())
            {
                run.Items(7);
            }

            await using var dbContext = fx.GetDbContext();

            var rows = await JobAndSqlCounterFlush.FlushBackgroundJobsAsync(dbContext, Instance, DateTime.UtcNow,
                TestLog.NoOp, registry, CancellationToken.None);

            rows.Should().BeGreaterThanOrEqualTo(2);

            var written = await dbContext.BackgroundJobPerformanceCounter.Where(w => w.Instance == Instance)
                .ToListAsync();

            var busyRow = written.Single(w => w.Job == busy.Name);
            busyRow.Alive.Should().Be(1);
            busyRow.Runs.Should().Be(1);
            busyRow.Items.Should().Be(7);
            busyRow.LastCompletedDate.Should().NotBeNull();

            var idleRow = written.Single(w => w.Job == idle.Name);
            idleRow.Alive.Should().Be(0, "a dead job is visible as a row with Alive 0, not as an absence");
            idleRow.Runs.Should().Be(0);
            idleRow.LastError.Should().MatchRegex(@"^Unexpected \(ref [0-9a-f]{8}\)$");

            await JobAndSqlCounterFlush.FlushBackgroundJobsAsync(dbContext, Instance, DateTime.UtcNow.AddSeconds(1),
                TestLog.NoOp, registry, CancellationToken.None);

            var second = await dbContext.BackgroundJobPerformanceCounter
                .Where(w => w.Instance == Instance && w.Job == busy.Name).OrderByDescending(w => w.Id).FirstAsync();

            second.Runs.Should().Be(0, "the accumulators are reset by the flush");
            second.Items.Should().Be(0);
        }

        [Fact]
        public async Task OnlyConsumersThatRanSomethingGetADynamicSqlRowAndTheAccumulatorResetsAsync()
        {
            var consumer = "ZzTestFlushSql" + Guid.NewGuid().ToString("N")[..8];

            DynamicSqlPerformanceCounters.Record(consumer, DynamicSqlOutcome.TimedOut, 1500, 0, false);
            DynamicSqlPerformanceCounters.Record(consumer, DynamicSqlOutcome.Succeeded, 20, 9, true);

            await using var dbContext = fx.GetDbContext();

            await JobAndSqlCounterFlush.FlushDynamicSqlAsync(dbContext, Instance, DateTime.UtcNow,
                CancellationToken.None);

            var row = await dbContext.DynamicSqlPerformanceCounter
                .SingleAsync(w => w.Instance == Instance && w.Consumer == consumer);

            row.Executions.Should().Be(2);
            row.Timeouts.Should().Be(1);
            row.RowLimitHits.Should().Be(1);
            row.Rows.Should().Be(9);
            row.MaximumMilliseconds.Should().Be(1500);
            row.TotalMilliseconds.Should().Be(1520);

            await JobAndSqlCounterFlush.FlushDynamicSqlAsync(dbContext, Instance, DateTime.UtcNow.AddSeconds(1),
                CancellationToken.None);

            (await dbContext.DynamicSqlPerformanceCounter.CountAsync(w => w.Instance == Instance &&
                                                                          w.Consumer == consumer)).Should().Be(1);
        }

        [Fact]
        public async Task TheInfrastructureHealthFlusherWritesTheJobRowsInItsFirstCycleAsync()
        {
            var host = Dns.GetHostName();
            var cancellation = new CancellationTokenProvider();
            var log = new TestLog(false);
            var context = new Jube.Engine.BackgroundTasks.Context.Context
            {
                Services =
                {
                    Log = log,
                    TaskCoordinator = new TaskCoordinator(cancellation, log)
                }
            };
            var job = context.Services.BackgroundJobs.Register("ZzTestStarterJob" + Guid.NewGuid().ToString("N"));
            job.Started();
            context.Services.DynamicEnvironment = ModelEngineHost.CreateEnvironment(new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString,
                ["ReportConnectionString"] = fx.ConnectionString
            });

            var run = new InfrastructureHealthMetricsStarter(context).StartAsync();

            try
            {
                var deadline = DateTime.UtcNow.AddSeconds(40);
                BackgroundJobPerformanceCounter? row = null;

                while (DateTime.UtcNow < deadline && row == null)
                {
                    await using var dbContext = fx.GetDbContext();
                    row = await dbContext.BackgroundJobPerformanceCounter
                        .FirstOrDefaultAsync(w => w.Job == job.Name && w.Instance == host);
                    await Task.Delay(250);
                }

                (row is null).Should().BeFalse("the flusher writes a row for every registered job in each cycle");
                row!.Alive.Should().Be(1);
            }
            finally
            {
                cancellation.Cancel();
                await run.WaitAsync(TimeSpan.FromSeconds(60));
                await using var dbContext = fx.GetDbContext();
                await dbContext.BackgroundJobPerformanceCounter.Where(w => w.Job == job.Name).DeleteAsync();
            }
        }

        [Fact]
        public async Task ThePurgeRemovesOldRowsOfBothTablesAndKeepsRecentOnesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var old = DateTime.UtcNow.AddDays(-400);
            var recent = DateTime.UtcNow;

            foreach (var created in new[] { old, recent })
            {
                await dbContext.InsertAsync(new BackgroundJobPerformanceCounter
                    { Instance = Instance, Job = "ZzTestPurge", CreatedDate = created });
                await dbContext.InsertAsync(new DynamicSqlPerformanceCounter
                    { Instance = Instance, Consumer = "ZzTestPurge", CreatedDate = created });
            }

            var context = new Jube.Engine.BackgroundTasks.Context.Context
            {
                Services =
                {
                    Log = new TestLog(false),
                    TaskCoordinator = new TaskCoordinator(new CancellationTokenProvider()),
                    DynamicEnvironment = ModelEngineHost.CreateEnvironment(new Dictionary<string, string>
                    {
                        ["ConnectionString"] = fx.ConnectionString,
                        ["InfrastructureHealthMetricsPurgeIntervalType"] = "d",
                        ["InfrastructureHealthMetricsPurgeIntervalValue"] = "300"
                    })
                }
            };

            var starter = new InfrastructureHealthMetricsPurgeStarter(context);
            var purge = typeof(InfrastructureHealthMetricsPurgeStarter)
                .GetMethod("PurgeAllAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

            await (Task)purge.Invoke(starter, [CancellationToken.None])!;

            (await dbContext.BackgroundJobPerformanceCounter.Where(w => w.Instance == Instance)
                    .Select(w => w.CreatedDate).ToListAsync()).Should().ContainSingle().Which.Should()
                .BeCloseTo(recent, TimeSpan.FromMinutes(1));
            (await dbContext.DynamicSqlPerformanceCounter.Where(w => w.Instance == Instance)
                    .Select(w => w.CreatedDate).ToListAsync()).Should().ContainSingle().Which.Should()
                .BeCloseTo(recent, TimeSpan.FromMinutes(1));
        }
    }
}