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
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Sources;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Query.FirstResponder
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class FirstResponderJobTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly string node = $"{DatabaseFixture.Prefix}Node{Guid.NewGuid():N}";
        private readonly string key = $"Zz{Guid.NewGuid():N}"[..24];
        private readonly DateTime from = DateTime.UtcNow.AddDays(-3).AddMinutes(-Random.Shared.Next(0, 600));
        private readonly List<long> instanceIds = [];

        private DateTime To => from.AddMinutes(15);

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.FirstResponderInstance.Where(w => w.StatusId == 1 || w.StatusId == 2)
                .Set(s => s.StatusId, (short)4).UpdateAsync();
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.FirstResponderResult.Where(w => instanceIds.Contains(w.FirstResponderInstanceId))
                .DeleteAsync();

            await dbContext.FirstResponderInstance.Where(w => instanceIds.Contains(w.Id)).DeleteAsync();
            await dbContext.DotNetRuntimeMetric.Where(w => w.Instance == node).DeleteAsync();
            await dbContext.BackgroundJobPerformanceCounter.Where(w => w.Instance == node).DeleteAsync();
            await dbContext.BackgroundQueuePerformanceCounter.Where(w => w.Instance == node).DeleteAsync();
            await dbContext.HaProxyServerStatus.Where(w => w.Instance == node).DeleteAsync();
            await dbContext.HaProxyReachabilityProbe.Where(w => w.Instance == node).DeleteAsync();
            await dbContext.OverlayNetworkTaskDrift.Where(w => w.Instance == node).DeleteAsync();
        }

        private FirstResponderJob Job(IReadOnlyList<IFirstResponderCheckSource>? sources = null,
            int maximumResults = FirstResponderJob.DefaultMaximumResults)
        {
            return new FirstResponderJob(fx.ConnectionString, TestLog.NoOp, sources, maximumResults);
        }

        private async Task<FirstResponderInstance> PendingAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var instance = await new FirstResponderInstanceRepository(dbContext).InsertAsync(
                new FirstResponderInstance
                {
                    WindowFromDate = from, WindowToDate = To, ContrastFromDate = from.AddMinutes(-15),
                    ContrastToDate = from, CatalogueHash = FirstResponderCatalogue.Hash
                }, fx.Seed.LandlordUser);

            instanceIds.Add(instance.Id);

            return instance;
        }

        private async Task<List<FirstResponderResult>> ResultsAsync(long instanceId)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.FirstResponderResult.Where(w => w.FirstResponderInstanceId == instanceId)
                .ToListAsync();
        }

        private async Task<FirstResponderInstance> ReloadAsync(long instanceId)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.FirstResponderInstance.SingleAsync(w => w.Id == instanceId);
        }

        [Fact]
        public async Task NothingIsRunWhenNoReportIsPendingAsync()
        {
            (await Job().RunNextAsync("test")).Should().BeNull();
        }

        [Fact]
        public async Task AThreadPoolQueueAndCpuThrottlingOnANodeAreWrittenWithTheirValuesAndThresholdsAsync()
        {
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.InsertAsync(new Data.Poco.DotNetRuntimeMetric
                {
                    Instance = node, CreatedDate = from.AddMinutes(1), ThreadPoolQueueLength = 5, ProcessorCount = 8,
                    ContainerCpuThrottledPeriods = 10, GcPauseTimeMicroseconds = 0, CpuTimeMicroseconds = 0,
                    LockContentionCount = 0
                });

                await dbContext.InsertAsync(new Data.Poco.DotNetRuntimeMetric
                {
                    Instance = node, CreatedDate = from.AddMinutes(2), ThreadPoolQueueLength = 7, ProcessorCount = 8,
                    ContainerCpuThrottledPeriods = 14, GcPauseTimeMicroseconds = 0, CpuTimeMicroseconds = 0,
                    LockContentionCount = 0
                });
            }

            var instance = await PendingAsync();

            var summary = await Job().RunNextAsync("test");

            summary.Should().NotBeNull();
            var mine = (await ResultsAsync(instance.Id)).Where(w => w.Subject == node).ToDictionary(r => r.CheckKey);

            mine.Keys.Should().BeEquivalentTo(RuntimeCheckSource.QueueLengthMean, RuntimeCheckSource.ThrottledPeriods);

            var queue = mine[RuntimeCheckSource.QueueLengthMean];
            queue.Value.Should().Be(6);
            queue.Threshold.Should().Be(1);
            queue.ComparisonId.Should().Be((short)FirstResponderComparison.Above);
            queue.SeverityId.Should().Be((short)FirstResponderSeverity.Alert);
            queue.FamilyId.Should().Be((short)FirstResponderFamily.Runtime);
            queue.ThresholdSourceId.Should().Be((short)FirstResponderThresholdSource.Default);
            queue.Unit.Should().Be("count");
            queue.SampleCount.Should().Be(2);

            mine[RuntimeCheckSource.ThrottledPeriods].Value.Should().Be(4);

            var completed = await ReloadAsync(instance.Id);
            completed.StatusId.Should().Be((short)FirstResponderInstanceStatus.Succeeded);
            completed.Progress.Should().Be(1);
            completed.ClaimedBy.Should().Be("test");
            completed.CompletedDate.Should().NotBeNull();
            completed.AlertCount.Should().BeGreaterThanOrEqualTo(2);
            completed.ChecksEvaluated.Should().BeGreaterThanOrEqualTo(completed.AlertCount);
            completed.SourcesFailed.Should().Be(0);
        }

        [Fact]
        public async Task EachMatchCarriesItsValueInTheContrastWindowAndWhetherItMatchedThereAsync()
        {
            await using (var dbContext = fx.GetDbContext())
            {
                foreach (var (minute, queue, throttled) in new[]
                         {
                             (-10, 9, 5), (-9, 9, 5), (1, 5, 10), (2, 7, 14)
                         })
                {
                    await dbContext.InsertAsync(new Data.Poco.DotNetRuntimeMetric
                    {
                        Instance = node, CreatedDate = from.AddMinutes(minute), ThreadPoolQueueLength = queue,
                        ContainerCpuThrottledPeriods = throttled, GcPauseTimeMicroseconds = 0,
                        CpuTimeMicroseconds = 0, LockContentionCount = 0
                    });
                }
            }

            var instance = await PendingAsync();

            await Job().RunNextAsync("test");

            var mine = (await ResultsAsync(instance.Id)).Where(w => w.Subject == node).ToDictionary(r => r.CheckKey);

            mine[RuntimeCheckSource.QueueLengthMean].Value.Should().Be(6);
            mine[RuntimeCheckSource.QueueLengthMean].ContrastValue.Should().Be(9);
            mine[RuntimeCheckSource.QueueLengthMean].ContrastMatched.Should().Be(1);
            mine[RuntimeCheckSource.ThrottledPeriods].Value.Should().Be(4);
            mine[RuntimeCheckSource.ThrottledPeriods].ContrastValue.Should().Be(0);
            mine[RuntimeCheckSource.ThrottledPeriods].ContrastMatched.Should().Be(0);
        }

        [Fact]
        public async Task AlertsThatDidNotMatchInTheContrastWindowAreCountedAsNewAsync()
        {
            var instance = await PendingAsync();

            var summary = await Job([new ContrastingCheckSource(from)]).RunNextAsync("test");

            summary!.AlertCount.Should().Be(3);
            summary.NewAlertCount.Should().Be(2);

            var results = (await ResultsAsync(instance.Id)).ToDictionary(r => r.Subject!);

            results["ongoing"].ContrastValue.Should().Be(4);
            results["ongoing"].ContrastMatched.Should().Be(1);
            results["risen"].ContrastValue.Should().Be(0.5);
            results["risen"].ContrastMatched.Should().Be(0);
            results["appeared"].ContrastValue.Should().BeNull();
            results["appeared"].ContrastMatched.Should().BeNull();

            (await ReloadAsync(instance.Id)).NewAlertCount.Should().Be(2);
        }

        [Fact]
        public async Task AContrastWindowThatCannotBeReadLeavesTheMatchesWithoutAContrastAsync()
        {
            var instance = await PendingAsync();

            var summary = await Job([new ContrastingCheckSource(from, true)]).RunNextAsync("test");

            summary!.SourcesFailed.Should().Be(0);
            summary.AlertCount.Should().Be(3);
            summary.NewAlertCount.Should().Be(3);
            (await ResultsAsync(instance.Id)).Should()
                .OnlyContain(w => w.ContrastValue == null && w.ContrastMatched == null);
        }

        [Fact]
        public async Task SamplesOutsideTheWindowAreNotReadAsync()
        {
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.InsertAsync(new Data.Poco.DotNetRuntimeMetric
                {
                    Instance = node, CreatedDate = from.AddMinutes(-5), ThreadPoolQueueLength = 500
                });

                await dbContext.InsertAsync(new Data.Poco.DotNetRuntimeMetric
                {
                    Instance = node, CreatedDate = To.AddMinutes(5), ThreadPoolQueueLength = 500
                });
            }

            var instance = await PendingAsync();

            await Job().RunNextAsync("test");

            (await ResultsAsync(instance.Id)).Should().NotContain(w => w.Subject == node);
        }

        [Fact]
        public async Task AJobThatKeepsFailingADeadOutboxRowAndAServerThatIsDownAreAllWrittenAsync()
        {
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.InsertAsync(new Data.Poco.BackgroundJobPerformanceCounter
                {
                    Instance = node, Job = "ArchiverTask", CreatedDate = from.AddMinutes(1), Runs = 10, Failures = 1,
                    ConsecutiveFailures = 1, RunningMilliseconds = 0
                });

                await dbContext.InsertAsync(new Data.Poco.BackgroundJobPerformanceCounter
                {
                    Instance = node, Job = "ArchiverTask", CreatedDate = from.AddMinutes(2), Runs = 12, Failures = 3,
                    ConsecutiveFailures = 3, RunningMilliseconds = 0
                });

                await dbContext.InsertAsync(new Data.Poco.BackgroundJobPerformanceCounter
                {
                    Instance = node, Job = "Healthy", CreatedDate = from.AddMinutes(2), Runs = 12, Failures = 0,
                    ConsecutiveFailures = 2, RunningMilliseconds = 1000
                });

                await dbContext.InsertAsync(new Data.Poco.BackgroundQueuePerformanceCounter
                {
                    Instance = node, Queue = "ProcessOutbox:Dead", CreatedDate = from.AddMinutes(2), Depth = 2
                });

                await dbContext.InsertAsync(new Data.Poco.BackgroundQueuePerformanceCounter
                {
                    Instance = node, Queue = "Notification", CreatedDate = from.AddMinutes(2), Depth = 5, Dropped = 0,
                    OldestMilliseconds = 1000
                });

                await dbContext.InsertAsync(new Data.Poco.HaProxyServerStatus
                {
                    Instance = node, PxName = key, SvName = "one", Status = "DOWN", CreatedDate = from.AddMinutes(2),
                    OccurredDate = from.AddMinutes(2), ChkFail = 3, Qcur = 0, Hrsp2Xx = 0, Hrsp5Xx = 0
                });

                await dbContext.InsertAsync(new Data.Poco.HaProxyServerStatus
                {
                    Instance = node, PxName = key, SvName = "two", Status = "UP", CreatedDate = from.AddMinutes(2),
                    OccurredDate = from.AddMinutes(2), ChkFail = 0, Qcur = 0, Hrsp2Xx = 0, Hrsp5Xx = 0
                });

                await dbContext.InsertAsync(new Data.Poco.HaProxyReachabilityProbe
                {
                    Instance = node, Target = key, Success = false, ConnectMicroseconds = 5000,
                    CreatedDate = from.AddMinutes(2), OccurredDate = from.AddMinutes(2)
                });

                await dbContext.InsertAsync(new Data.Poco.OverlayNetworkTaskDrift
                {
                    Instance = node, ServiceName = key, IsConsistent = false, CreatedDate = from.AddMinutes(2),
                    OccurredDate = from.AddMinutes(2)
                });
            }

            var instance = await PendingAsync();

            await Job().RunNextAsync("test");

            var mine = (await ResultsAsync(instance.Id)).Where(w =>
                    w.Subject != null && (w.Subject.Contains(node) || w.Subject.Contains(key)))
                .Select(s => (s.CheckKey, s.Subject, s.Value)).ToList();

            mine.Should().BeEquivalentTo(
            [
                (BackgroundJobCheckSource.ConsecutiveFailures, $"{node} / ArchiverTask", 3d),
                (BackgroundJobCheckSource.FailureShare, $"{node} / ArchiverTask", 100d),
                (QueueCheckSource.ProcessOutboxDead, $"{node} / ProcessOutbox:Dead", 2d),
                (ProxyAndNetworkCheckSource.ServerUp, $"{key} / one", 0d),
                (ProxyAndNetworkCheckSource.ReachabilityFailureShare, key, 100d),
                (ProxyAndNetworkCheckSource.OverlayInconsistentShare, key, 100d)
            ]);
        }

        [Fact]
        public async Task ASourceThatCannotBeReadIsWrittenAsAnAlertAndTheOthersStillRunAsync()
        {
            var instance = await PendingAsync();

            var summary = await Job([new ThrowingCheckSource(), new FixedCheckSource(3)]).RunNextAsync("test");

            summary!.SourcesFailed.Should().Be(1);
            var results = await ResultsAsync(instance.Id);

            // ReSharper disable once CompareOfFloatsByEqualityOperator
            results.Should().ContainSingle(w => w.CheckKey == "Throwing.Failed" && w.Value.Equals(1)
                && w.SeverityId == 1);

            results.Count(w => w.CheckKey == "Fixed.Value").Should().Be(3);

            var completed = await ReloadAsync(instance.Id);
            completed.StatusId.Should().Be((short)FirstResponderInstanceStatus.Succeeded);
            completed.SourcesFailed.Should().Be(1);
            completed.AlertCount.Should().Be(4);
            completed.ChecksEvaluated.Should().Be(5);
        }

        [Fact]
        public async Task AnOverrideDecidesWhetherACheckMatchesAndTheRunRecordsTheOverridesItUsedAsync()
        {
            const string overridden = "Runtime.ThreadPoolQueueLengthMaximum";

            FirstResponderCatalogue.TryGet(overridden, out var check).Should().BeTrue();

            var observed = check.DefaultThreshold + 10;

            try
            {
                var raised = await PendingAsync();

                await SetOverrideAsync(overridden, observed + 1, true);
                await Job([new KnownCheckSource(check, observed)]).RunNextAsync("test");

                (await ResultsAsync(raised.Id)).Should().BeEmpty();
                (await ReloadAsync(raised.Id)).ThresholdHash.Should().NotBeNullOrEmpty();

                var lowered = await PendingAsync();
                var loweredLog = new TestLog();

                await SetOverrideAsync(overridden, observed - 1, true);
                await new FirstResponderJob(fx.ConnectionString, loweredLog, [new KnownCheckSource(check, observed)])
                    .RunNextAsync("test");

                loweredLog.Entries.Where(e => e.Level == "ERROR").Select(e => $"{e.Message} {e.Exception}").Should()
                    .BeEmpty();
                (await ReloadAsync(lowered.Id)).StatusId.Should().Be((short)FirstResponderInstanceStatus.Succeeded);

                var match = (await ResultsAsync(lowered.Id)).Should().ContainSingle().Subject;
                match.Threshold.Should().Be(observed - 1);
                match.ThresholdSourceId.Should().Be((short)FirstResponderThresholdSource.Override);

                var muted = await PendingAsync();

                await SetOverrideAsync(overridden, null, false);
                await Job([new KnownCheckSource(check, observed)]).RunNextAsync("test");

                (await ResultsAsync(muted.Id)).Should().BeEmpty();
                (await ReloadAsync(muted.Id)).ChecksEvaluated.Should().Be(1);
            }
            finally
            {
                await using var dbContext = fx.GetDbContext();

                await dbContext.FirstResponderThresholdVersion.Where(w => w.Key == overridden).DeleteAsync();
                await dbContext.FirstResponderThreshold.Where(w => w.Key == overridden).DeleteAsync();
            }
        }

        private async Task SetOverrideAsync(string checkKey, double? value, bool active)
        {
            await using var dbContext = fx.GetDbContext();

            await new FirstResponderThresholdRepository(dbContext, fx.Seed.LandlordUser).SetAsync(checkKey, value,
                active, string.Empty, FirstResponderThresholdAction.Set, null, null);
        }

        [Fact]
        public async Task MatchesBeyondTheCapAreCountedAndNotWrittenAsync()
        {
            var instance = await PendingAsync();

            await Job([new FixedCheckSource(10)], 4).RunNextAsync("test");

            (await ResultsAsync(instance.Id)).Should().HaveCount(4);
            var completed = await ReloadAsync(instance.Id);
            completed.ResultsDropped.Should().Be(6);
            completed.AlertCount.Should().Be(10);
        }

        [Fact]
        public async Task AnObservationOfACheckTheSourceDoesNotOwnIsIgnoredAsync()
        {
            var instance = await PendingAsync();

            await Job([new FixedCheckSource(1, "Other.Check")]).RunNextAsync("test");

            (await ResultsAsync(instance.Id)).Should().BeEmpty();
            (await ReloadAsync(instance.Id)).ChecksEvaluated.Should().Be(0);
        }

        [Fact]
        public async Task ARunningReportWhoseNodeWentQuietIsFailedAsStaleAndTheNextOneRunsAsync()
        {
            var stale = await PendingAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.FirstResponderInstance.Where(w => w.Id == stale.Id)
                    .Set(s => s.StatusId, (short)FirstResponderInstanceStatus.Running)
                    .Set(s => s.HeartbeatDate, DateTime.UtcNow.AddMinutes(-10)).UpdateAsync();
            }

            var next = await PendingAsync();

            var summary = await Job([new FixedCheckSource(1)]).RunNextAsync("test");

            summary!.InstanceId.Should().Be(next.Id);
            var failed = await ReloadAsync(stale.Id);
            failed.StatusId.Should().Be((short)FirstResponderInstanceStatus.Failed);
            failed.Error.Should().Be(FirstResponderJob.StaleError);
        }

        [Fact]
        public async Task APendingReportWaitsWhileAnotherIsRunningAsync()
        {
            var running = await PendingAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.FirstResponderInstance.Where(w => w.Id == running.Id)
                    .Set(s => s.StatusId, (short)FirstResponderInstanceStatus.Running)
                    .Set(s => s.HeartbeatDate, DateTime.UtcNow).UpdateAsync();
            }

            var waiting = await PendingAsync();

            (await Job([new FixedCheckSource(1)]).RunNextAsync("test")).Should().BeNull();
            (await ReloadAsync(waiting.Id)).StatusId.Should().Be((short)FirstResponderInstanceStatus.Pending);
        }

        [Fact]
        public async Task AStoppingHostEndsTheRunAndLeavesItToBeRecoveredAsync()
        {
            var instance = await PendingAsync();
            using var stopping = new CancellationTokenSource();

            var source = new CancellingCheckSource(stopping);
            var token = stopping.Token;

            var act = () => Job([source]).RunNextAsync("test", token);

            await act.Should().ThrowAsync<OperationCanceledException>();
            (await ReloadAsync(instance.Id)).StatusId.Should().Be((short)FirstResponderInstanceStatus.Running);
        }

        [Fact]
        public async Task ARunningReportWhoseCancelIsRequestedStopsAndIsMarkedCancelledAsync()
        {
            var instance = await PendingAsync();
            var running = Job([new BlockingCheckSource()]).RunNextAsync("test");

            await WaitForStatusAsync(instance.Id, 2);

            await using (var dbContext = fx.GetDbContext())
            {
                (await new FirstResponderInstanceRepository(dbContext)
                    .UpdateRunningCancelRequestedAsync(instance.Guid)).Should().Be(1);
            }

            await running.WaitAsync(TimeSpan.FromSeconds(30));

            var reloaded = await ReloadAsync(instance.Id);

            reloaded.StatusId.Should().Be((short)FirstResponderInstanceStatus.Cancelled);
            reloaded.CancelRequested.Should().Be(1);
            reloaded.CompletedDate.Should().NotBeNull();
            reloaded.Error.Should().BeNull();
        }

        [Fact]
        public async Task APendingReportIsCancelledOutrightAndIsNeverClaimedAsync()
        {
            var instance = await PendingAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                (await new FirstResponderInstanceRepository(dbContext).UpdatePendingToCancelledAsync(instance.Guid))
                    .Should().Be(1);
            }

            (await Job().RunNextAsync("test")).Should().BeNull();
            (await ReloadAsync(instance.Id)).StatusId.Should().Be((short)FirstResponderInstanceStatus.Cancelled);
        }

        [Fact]
        public async Task ACancelRequestedAgainstAFinishedReportChangesNothingAsync()
        {
            var instance = await PendingAsync();

            await Job([new KnownCheckSource(FirstResponderCatalogue.All[0], 1)]).RunNextAsync("test");

            await using var dbContext = fx.GetDbContext();
            var repository = new FirstResponderInstanceRepository(dbContext);

            (await repository.UpdateRunningCancelRequestedAsync(instance.Guid)).Should().Be(0);
            (await repository.UpdatePendingToCancelledAsync(instance.Guid)).Should().Be(0);
            (await ReloadAsync(instance.Id)).StatusId.Should().Be((short)FirstResponderInstanceStatus.Succeeded);
        }

        private async Task WaitForStatusAsync(long instanceId, short status)
        {
            var until = DateTime.UtcNow.AddSeconds(30);

            while (DateTime.UtcNow < until)
            {
                if ((await ReloadAsync(instanceId)).StatusId == status)
                {
                    return;
                }

                await Task.Delay(100);
            }

            throw new TimeoutException($"The report did not reach status {status}.");
        }
    }
}