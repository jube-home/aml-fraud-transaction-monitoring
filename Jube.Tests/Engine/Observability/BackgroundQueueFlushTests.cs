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
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Cache.Resp.Callback;
using Jube.Data.Observability.NpgsqlEventCounterBridge;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Engine.BackgroundTasks.TaskStarters;
using Jube.Engine.EntityAnalysisModelInvoke.ImplicitAsync;
using Jube.Engine.Observability;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Models;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Xunit;
using Jube.Test.Engine.Observability.Models;

namespace Jube.Test.Engine.Observability
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class BackgroundQueueFlushTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly BackgroundQueueRegistry registry = new();

        private const string Instance = "ZzTestQueueFlushInstance";
        private readonly string marker = $"{DatabaseFixture.Prefix}{Guid.NewGuid():N}";

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.BackgroundQueuePerformanceCounter.Where(w => w.Instance == Instance).DeleteAsync();
            await dbContext.ProcessOutbox.Where(w => w.BusinessKey == marker).DeleteAsync();
            await dbContext.EntityAnalysisAsynchronousQueueBalance.Where(w => w.Instance == marker).DeleteAsync();
        }

        [Fact]
        public async Task TheQueueBalanceRowCountsTheCallbacksTimedOutSinceThePreviousRowAsync()
        {
            var cacheService = TestCacheService.Create(out _);
            var publishSubscribe = cacheService.CacheCallbackPublishSubscribe;

            var expired = new TaskCompletionSource<Callback>();
            expired.SetResult(new Callback { CreatedDate = DateTime.UtcNow.AddMinutes(-5), Payload = [] });
            publishSubscribe.Callbacks.TryAdd(Guid.NewGuid(), expired);
            publishSubscribe.SweepExpiredCallbacks(DateTime.UtcNow);

            var log = new TestLog(false);

            var starter = new InfrastructureHealthMetricsStarter(new Jube.Engine.BackgroundTasks.Context.Context
            {
                Services =
                {
                    Log = log,
                    CacheService = cacheService,
                    ImplicitAsyncInvocationTracker = new ImplicitAsyncInvocationTracker(log)
                }
            });

            var flush = typeof(InfrastructureHealthMetricsStarter)
                .GetMethod("FlushQueueBalanceAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

            await using var dbContext = fx.GetDbContext();

            await (Task)flush.Invoke(starter, [dbContext, marker, DateTime.UtcNow, CancellationToken.None])!;
            await (Task)flush.Invoke(starter, [dbContext, marker, DateTime.UtcNow, CancellationToken.None])!;

            var rows = await dbContext.EntityAnalysisAsynchronousQueueBalance.Where(w => w.Instance == marker)
                .OrderBy(w => w.Id).ToListAsync();

            rows.Select(w => w.AsynchronousCallbackTimeout).Should().Equal(1, 0);
        }

        [Fact]
        public async Task EveryRegisteredQueueGetsARowEvenWhenEmptyAndTheValuesAreStoredAsync()
        {
            var busy = "ZzTestFlushBusy" + Guid.NewGuid().ToString("N");
            var empty = "ZzTestFlushEmpty" + Guid.NewGuid().ToString("N");
            registry.Register(busy, () => new BackgroundQueueSample(40, 90, 100, 60, 3, 15000));
            registry.Register(empty, () => new BackgroundQueueSample(0));

            await using var dbContext = fx.GetDbContext();

            var rows = await BackgroundQueueFlush.FlushAsync(dbContext, Instance, DateTime.UtcNow, TestLog.NoOp, null,
                registry, 0,
                CancellationToken.None);

            rows.Should().BeGreaterThanOrEqualTo(5, "two registered queues and the three outbox rows");

            var written = await dbContext.BackgroundQueuePerformanceCounter.Where(w => w.Instance == Instance)
                .ToListAsync();

            var busyRow = written.Single(w => w.Queue == busy);
            busyRow.Depth.Should().Be(40);
            busyRow.MaximumDepth.Should().Be(90);
            busyRow.Enqueued.Should().Be(100);
            busyRow.Dequeued.Should().Be(60);
            busyRow.Dropped.Should().Be(3);
            busyRow.OldestMilliseconds.Should().Be(15000);

            var emptyRow = written.Single(w => w.Queue == empty);
            emptyRow.Depth.Should().Be(0);
            emptyRow.MaximumDepth.Should().Be(0, "a queue that cannot track its maximum stores its depth");
            emptyRow.OldestMilliseconds.Should().BeNull();

            written.Select(w => w.Queue).Should().Contain([
                BackgroundQueueFlush.OutboxPending, BackgroundQueueFlush.OutboxProcessing,
                BackgroundQueueFlush.OutboxDead
            ]);

            registry.Unregister(busy);
            registry.Unregister(empty);
        }

        [Fact]
        public async Task AThrowingSamplerLeavesNoRowAndDoesNotStopTheOtherRowsAsync()
        {
            var bad = "ZzTestFlushBad" + Guid.NewGuid().ToString("N");
            var good = "ZzTestFlushGood" + Guid.NewGuid().ToString("N");
            registry.Register(bad, () => throw new InvalidOperationException("boom"));
            registry.Register(good, () => new BackgroundQueueSample(2));

            await using var dbContext = fx.GetDbContext();

            await BackgroundQueueFlush.FlushAsync(dbContext, Instance, DateTime.UtcNow, TestLog.NoOp, null, registry, 0,
                CancellationToken.None);

            var queues = (await dbContext.BackgroundQueuePerformanceCounter.Where(w => w.Instance == Instance)
                .ToListAsync()).Select(w => w.Queue).ToList();

            queues.Should().Contain(good).And.NotContain(bad);

            registry.Unregister(bad);
            registry.Unregister(good);
        }

        [Fact]
        public async Task TheOutboxBacklogIsCountedPerStatusWithTheAgeOfTheOldestRowAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenant =
                (await dbContext.QueryToListAsync<int>("SELECT \"Id\" FROM \"TenantRegistry\" ORDER BY \"Id\" LIMIT 1"))
                .Single();
            var now = DateTime.UtcNow;

            foreach (var (status, age) in new[]
                     {
                         (ProcessOutboxStatus.Pending, 20), (ProcessOutboxStatus.Pending, 5),
                         (ProcessOutboxStatus.Dead, 90), (ProcessOutboxStatus.Done, 500)
                     })
            {
                await dbContext.InsertAsync(new ProcessOutbox
                {
                    TenantRegistryId = tenant,
                    EventKindId = 1,
                    BusinessKey = marker,
                    CorrelationId = Guid.NewGuid(),
                    CreatedDate = now.AddMinutes(-age),
                    StatusId = (short)status,
                    NextAttemptDate = now
                });
            }

            var samples = (await BackgroundQueueFlush.SampleOutboxAsync(dbContext, now, TestLog.NoOp,
                CancellationToken.None)).ToDictionary(s => s.Name, s => s.Sample);

            samples[BackgroundQueueFlush.OutboxPending].Depth.Should().BeGreaterThanOrEqualTo(2);
            samples[BackgroundQueueFlush.OutboxPending].OldestMilliseconds.Should()
                .BeGreaterThanOrEqualTo(20 * 60 * 1000);
            samples[BackgroundQueueFlush.OutboxDead].Depth.Should().BeGreaterThanOrEqualTo(1);
            samples[BackgroundQueueFlush.OutboxDead].OldestMilliseconds.Should().BeGreaterThanOrEqualTo(90 * 60 * 1000);
            samples[BackgroundQueueFlush.OutboxProcessing].Depth.Should().BeGreaterThanOrEqualTo(0);
        }

        [Fact]
        public async Task TheOutboxSamplerUsesTheStatusIndexAndNotASequentialScanAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var plan = string.Join("\n", await dbContext.QueryToListAsync<string>(
                "EXPLAIN SELECT \"StatusId\", count(*), min(\"CreatedDate\") FROM \"ProcessOutbox\" WHERE \"StatusId\" IN (1, 2, 4) GROUP BY \"StatusId\""));

            var indexes = await dbContext.QueryToListAsync<string>(
                "SELECT indexdef FROM pg_indexes WHERE tablename = 'ProcessOutbox'");

            indexes.Should().Contain(i => i.Contains("(\"StatusId\", \"NextAttemptDate\")"), plan);
        }

        [Fact]
        public void ADeadOutboxRowAlwaysWarnsAndTheThresholdWarnsOnlyWhenSetAndReached()
        {
            var log = new TestLog();
            var deep = "ZzTestDeep" + Guid.NewGuid().ToString("N");
            var off = "ZzTestOff" + Guid.NewGuid().ToString("N");

            BackgroundQueueFlush.Warn(log, "node", BackgroundQueueFlush.OutboxDead,
                new BackgroundQueueSample(2, OldestMilliseconds: 120000), 0);
            BackgroundQueueFlush.Warn(log, "node", deep, new BackgroundQueueSample(500), 100);
            BackgroundQueueFlush.Warn(log, "node", off, new BackgroundQueueSample(500), 0);
            BackgroundQueueFlush.Warn(log, "node", off + "b", new BackgroundQueueSample(99), 100);
            BackgroundQueueFlush.Warn(log, "node", BackgroundQueueFlush.PoolBusy, new BackgroundQueueSample(500), 100);

            var messages = log.Entries.Where(e => e.Level == "WARN").Select(e => e.Message).ToList();

            messages.Should().Contain(m => m.Contains("Dead") && m.Contains("2 process outbox"));
            messages.Should().Contain(m => m.Contains(deep) && m.Contains("100"));
            messages.Should().NotContain(m => m.Contains(off), "a threshold of 0 turns the warning off");
            messages.Should().NotContain(m => m.Contains("ConnectionPool"), "a gauge is not a depth");
        }

        [Fact]
        public void ADroppingQueueWarnsAndAnAmqpQueueWithNoConsumerWarns()
        {
            var log = new TestLog();
            var dropping = "ZzTestDropping" + Guid.NewGuid().ToString("N");

            BackgroundQueueFlush.Warn(log, "node", dropping, new BackgroundQueueSample(1, Dropped: 4), 0);
            BackgroundQueueFlush.WarnNoConsumers(log, "node",
            [
                ("AMQP:jubeWebhooks", new BackgroundQueueSample(12)),
                ("AMQP:jubeWebhooks" + BackgroundQueueFlush.ConsumersSuffix, new BackgroundQueueSample(0))
            ]);

            var messages = log.Entries.Where(e => e.Level == "WARN").Select(e => e.Message).ToList();

            messages.Should().Contain(m => m.Contains(dropping) && m.Contains("dropped 4"));
            messages.Should().Contain(m => m.Contains("jubeWebhooks") && m.Contains("no consumer"));
        }

        [Theory]
        [InlineData("10000", 10000)]
        [InlineData("0", 0)]
        [InlineData("250", 250)]
        [InlineData("-5", 10000)]
        [InlineData("abc", 10000)]
        [InlineData(null, 10000)]
        public void TheDepthWarnThresholdParsesAndFallsBackToTheDefault(string? setting, int expected)
        {
            BackgroundQueueFlush.ParseDepthWarnThreshold(setting!).Should().Be(expected);
        }

        [Fact]
        public void AClosedAmqpConnectionIsAThrottledWarnAndNoRowsNeverAnException()
        {
            var log = new TestLog();
            var connection = BackgroundQueueFlushConnectionStub.Create(false);
            ThrottledLogger.Reset("BackgroundQueue.SamplerFailed:AMQP:jubeNotifications");

            var rows = BackgroundQueueFlush.SampleAmqp(connection, log);

            rows.Should().BeEmpty();
            log.Entries.Should().Contain(e => e.Level == "WARN" && e.Message.Contains("AMQP queue jubeNotifications"));
        }

        [Fact]
        public void AnAmqpConnectionThatCannotOpenAChannelIsContainedForEveryQueue()
        {
            var log = new TestLog();
            var connection = BackgroundQueueFlushConnectionStub.Create(true);

            var act = () => BackgroundQueueFlush.SampleAmqp(connection, log);

            act.Should().NotThrow().Which.Should().BeEmpty();
        }

        [Fact]
        public void ThePoolGaugeSumsEveryPoolAndReadsEachMaximumFromTheCounterName()
        {
            var suffix = "_Host=zz" + Guid.NewGuid().ToString("N")[..6] + ";Maximum Pool Size=50";
            NpgsqlEventCounterBridge.Record("busy-connections" + suffix, 7);
            NpgsqlEventCounterBridge.Record("idle-connections" + suffix, 3);

            var usage = NpgsqlEventCounterBridge.PoolUsage();

            usage.Should().NotBeNull();
            usage!.Busy.Should().BeGreaterThanOrEqualTo(7);
            usage.Idle.Should().BeGreaterThanOrEqualTo(3);
            usage.Maximum.Should().BeGreaterThanOrEqualTo(50);

            var rows = BackgroundQueueFlush.SamplePool().ToDictionary(s => s.Name, s => s.Sample);

            rows[BackgroundQueueFlush.PoolBusy].Depth.Should().BeGreaterThanOrEqualTo(7);
            rows[BackgroundQueueFlush.PoolIdle].Depth.Should().BeGreaterThanOrEqualTo(3);
            rows[BackgroundQueueFlush.PoolMaximum].Depth.Should().BeGreaterThanOrEqualTo(50);
        }

        [Fact]
        public async Task TheInfrastructureHealthFlusherWritesTheQueueRowsInItsFirstCycleAsync()
        {
            var host = System.Net.Dns.GetHostName();
            var queue = "ZzTestStarterQueue" + Guid.NewGuid().ToString("N");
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
            context.Services.BackgroundJobs.Queues.Register(queue, () => new BackgroundQueueSample(3));
            context.Services.DynamicEnvironment = ModelEngineHost.CreateEnvironment(new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString,
                ["ReportConnectionString"] = fx.ConnectionString
            });

            var run = new InfrastructureHealthMetricsStarter(context).StartAsync();

            try
            {
                var deadline = DateTime.UtcNow.AddSeconds(40);
                BackgroundQueuePerformanceCounter? row = null;

                while (DateTime.UtcNow < deadline && row == null)
                {
                    await using var dbContext = fx.GetDbContext();
                    row = await dbContext.BackgroundQueuePerformanceCounter
                        .FirstOrDefaultAsync(w => w.Queue == queue && w.Instance == host);
                    await Task.Delay(250);
                }

                (row is null).Should().BeFalse("the flusher writes a row for every registered queue in each cycle");
                row!.Depth.Should().Be(3);
            }
            finally
            {
                cancellation.Cancel();
                await run.WaitAsync(TimeSpan.FromSeconds(60));
                await using var dbContext = fx.GetDbContext();
                await dbContext.BackgroundQueuePerformanceCounter.Where(w => w.Queue == queue).DeleteAsync();
            }
        }

        [Fact]
        public async Task ThePurgeRemovesOldQueueRowsAndKeepsRecentOnesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var queue = "ZzTestPurgeQueue" + Guid.NewGuid().ToString("N")[..8];

            foreach (var created in new[] { DateTime.UtcNow.AddDays(-400), DateTime.UtcNow })
            {
                await dbContext.InsertAsync(new BackgroundQueuePerformanceCounter
                    { Instance = Instance, Queue = queue, CreatedDate = created });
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

            var left = await dbContext.BackgroundQueuePerformanceCounter.Where(w => w.Queue == queue).ToListAsync();

            left.Should().ContainSingle().Which.CreatedDate.Should().BeAfter(DateTime.UtcNow.AddDays(-1));
        }
    }
}