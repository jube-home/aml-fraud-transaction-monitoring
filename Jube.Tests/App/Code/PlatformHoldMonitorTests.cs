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
using Jube.App.Code;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Test.App.Code.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.App.Code
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class PlatformHoldMonitorTests : IAsyncLifetime
    {
        private readonly string connectionString = new DatabaseFixture().ConnectionString;
        private readonly string instance = "ZzTestPlatformHoldMonitor" + Guid.NewGuid().ToString("N");
        private readonly BackgroundJobRegistry registry = new();
        private DateTime now = DateTime.UtcNow;
        private int requests;
        private PlatformHoldRowLock rowLock = null!;

        public async Task InitializeAsync()
        {
            PlatformHoldGate.Reset();
            rowLock = await PlatformHoldRowLock.EnterAsync(connectionString);
        }

        public async Task DisposeAsync()
        {
            PlatformHoldGate.Reset();

            await using (var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString))
            {
                await dbContext.PlatformHoldNode.Where(w => w.Instance == instance).DeleteAsync();
            }

            await rowLock.DisposeAsync();
        }

        private PlatformHoldMonitor Monitor(string? overrideConnectionString = null)
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = overrideConnectionString ?? connectionString
            });

            return new PlatformHoldMonitor(environment, TestLog.NoOp, registry, () => requests, () => now);
        }

        private async Task SetSwitchAsync(bool held)
        {
            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);
            var repository = new PlatformHoldRepository(dbContext);
            var current = await repository.GetAsync();

            await repository.SetAsync(held, held ? "ZzTest monitor" : null, current.Version, "ZzTestUser");
        }

        private async Task<Data.Poco.PlatformHoldNode> NodeAsync()
        {
            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);

            return await dbContext.PlatformHoldNode.SingleAsync(w => w.Instance == instance);
        }

        [Fact]
        public async Task TheSwitchRowDrivesTheGateBothWaysAsync()
        {
            var monitor = Monitor();

            await SetSwitchAsync(true);
            await monitor.PollOnceAsync(instance);

            PlatformHoldGate.IsHeld().Should().BeTrue();
            (await NodeAsync()).Held.Should().BeTrue();

            await SetSwitchAsync(false);
            await monitor.PollOnceAsync(instance);

            PlatformHoldGate.IsHeld().Should().BeFalse();
            (await NodeAsync()).Held.Should().BeFalse();
        }

        [Fact]
        public async Task AFailedReadKeepsTheLastKnownStateAndWritesNothingAsync()
        {
            await SetSwitchAsync(true);
            await Monitor().PollOnceAsync(instance);

            PlatformHoldGate.IsHeld().Should().BeTrue();

            const string unreachable =
                "Host=127.0.0.1;Port=1;Database=jube;Username=x;Password=x;Timeout=1;Pooling=false";
            var written = await Monitor(unreachable).PollOnceAsync(instance);

            written.Should().BeFalse();
            PlatformHoldGate.IsHeld().Should().BeTrue();

            await SetSwitchAsync(false);
            await Monitor(unreachable).PollOnceAsync(instance);

            PlatformHoldGate.IsHeld().Should().BeTrue("the last known state is kept until a read succeeds");

            await Monitor().PollOnceAsync(instance);

            PlatformHoldGate.IsHeld().Should().BeFalse();
        }

        [Fact]
        public async Task TheNodeRowIsWrittenOnlyWhenTheReportChangesAsync()
        {
            var monitor = Monitor();

            await SetSwitchAsync(true);

            (await monitor.PollOnceAsync(instance)).Should().BeTrue();
            (await monitor.PollOnceAsync(instance)).Should().BeFalse("a quiesced node writes nothing");
            (await monitor.PollOnceAsync(instance)).Should().BeFalse();

            var first = await NodeAsync();
            first.Quiesced.Should().BeTrue();

            await Task.Delay(20);
            await monitor.PollOnceAsync(instance);

            (await NodeAsync()).ReportedDate.Should().Be(first.ReportedDate);

            PlatformHoldGate.EnterInvoke();

            try
            {
                (await monitor.PollOnceAsync(instance)).Should().BeTrue();

                var busy = await NodeAsync();
                busy.InvokeInFlight.Should().Be(1);
                busy.Quiesced.Should().BeFalse();
            }
            finally
            {
                PlatformHoldGate.ExitInvoke();
            }

            (await monitor.PollOnceAsync(instance)).Should().BeTrue();
            (await NodeAsync()).Quiesced.Should().BeTrue();
        }

        [Fact]
        public async Task AQuietNodeRefreshesItsRowOnTheHeartbeatAndNotBeforeAsync()
        {
            var monitor = Monitor();

            await SetSwitchAsync(true);

            (await monitor.PollOnceAsync(instance)).Should().BeTrue();

            now = now.AddSeconds(PlatformHoldMonitor.HeartbeatSeconds - 1);
            (await monitor.PollOnceAsync(instance)).Should().BeFalse("the heartbeat is not yet due");

            now = now.AddSeconds(2);
            (await monitor.PollOnceAsync(instance)).Should().BeTrue("the heartbeat is due");
            (await monitor.PollOnceAsync(instance)).Should().BeFalse("the heartbeat restarts from the write");

            PlatformHoldMonitor.HeartbeatSeconds.Should()
                .BeLessThan(Data.Query.EngineInstanceLiveness.ToleranceMinutes * 60);
        }

        [Fact]
        public async Task AStoppingNodeMarksItsOwnRowStoppedAndStartingAgainClearsItAsync()
        {
            var monitor = Monitor();

            await monitor.PollOnceAsync(instance);
            (await NodeAsync()).Stopped.Should().BeFalse();

            await monitor.MarkStoppedAsync(instance);

            var stopped = await NodeAsync();
            stopped.Stopped.Should().BeTrue();

            await Monitor().PollOnceAsync(instance);

            (await NodeAsync()).Stopped.Should().BeFalse("a node that starts again reports itself live");
        }

        [Fact]
        public async Task AStoppingNodeNeverThrowsWhenTheStoreIsUnreachableOrItNeverReportedAsync()
        {
            await Monitor().MarkStoppedAsync(instance);

            await Monitor().PollOnceAsync(instance);

            const string unreachable =
                "Host=127.0.0.1;Port=1;Database=jube;Username=x;Password=x;Timeout=1;Pooling=false";
            var monitor = Monitor(unreachable);

            await monitor.PollOnceAsync(instance);
            await monitor.MarkStoppedAsync(instance);

            (await NodeAsync()).Stopped.Should().BeFalse();
        }

        [Fact]
        public async Task ANodeThatIsNotHeldReportsNoCountsSoARunningNodeDoesNotWriteEveryPollAsync()
        {
            var monitor = Monitor();
            var job = registry.Register("ZzTestPlatformHoldMonitorJob" + Guid.NewGuid().ToString("N"));

            (await monitor.PollOnceAsync(instance)).Should().BeTrue();

            using (job.Start())
            {
                requests = 3;

                (await monitor.PollOnceAsync(instance)).Should().BeFalse();
            }

            var row = await NodeAsync();
            (row.Held, row.JobsRunning, row.RequestsInFlight, row.Quiesced).Should().Be((false, 0, 0, false));
        }

        [Fact]
        public void QuiescedIsComputedFromTheThreeCountsAndIgnoresTheExemptJobs()
        {
            var monitor = Monitor();
            var job = registry.Register("ZzTestPlatformHoldMonitorJob" + Guid.NewGuid().ToString("N"));
            var exempt = PlatformHoldMonitor.ExemptJobNames.Select(s => registry.Register(s)).ToList();

            using var exemptRuns = new CompositeRuns(exempt.Select(s => s.Start()));

            monitor.Build(5, true).Quiesced.Should()
                .BeTrue("the monitor and the refresh service never count themselves");

            using (job.Start())
            {
                var report = monitor.Build(5, true);

                report.JobsRunning.Should().Be(1);
                report.Quiesced.Should().BeFalse();
            }

            requests = 2;
            monitor.Build(5, true).Should().Match<Jube.App.Code.Models.PlatformHoldNodeReport>(r =>
                r.RequestsInFlight == 2 && !r.Quiesced);

            requests = 0;
            PlatformHoldGate.EnterInvoke();

            try
            {
                monitor.Build(5, true).Should().Match<Jube.App.Code.Models.PlatformHoldNodeReport>(r =>
                    r.InvokeInFlight == 1 && !r.Quiesced);
            }
            finally
            {
                PlatformHoldGate.ExitInvoke();
            }

            monitor.Build(5, true).Quiesced.Should().BeTrue();
            monitor.Build(5, false).Quiesced.Should().BeFalse("a node that is not held is never quiesced");
        }

        [Fact]
        public async Task AMonitorWhosePollIntervalIsZeroRegistersAndReturnsWithoutTouchingTheGateAsync()
        {
            await SetSwitchAsync(true);

            var monitor = Monitor();

            await monitor.StartAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(30));

            PlatformHoldGate.IsHeld().Should().BeFalse("a disabled monitor never applies the row to the gate");
            registry.All.Should().Contain(c => c.Name == PlatformHoldMonitor.JobName);
        }

        [Fact]
        public async Task TheGateIsSetOnlyWhenTheStateReadDiffersFromTheStateLastAppliedAsync()
        {
            var monitor = Monitor();

            await SetSwitchAsync(true);
            await monitor.PollOnceAsync(instance);

            PlatformHoldGate.IsHeld().Should().BeTrue();

            PlatformHoldGate.Set(false);

            await monitor.PollOnceAsync(instance);

            PlatformHoldGate.IsHeld().Should()
                .BeFalse("the row did not change, so the monitor did not set the gate again");

            await SetSwitchAsync(false);
            await monitor.PollOnceAsync(instance);
            await SetSwitchAsync(true);
            await monitor.PollOnceAsync(instance);

            PlatformHoldGate.IsHeld().Should().BeTrue("a change in the row is applied");
        }

        [Fact]
        public async Task ARunParkedInsideTheGateIsNotCountedAsRunningSoAHeldNodeReportsQuiescedAsync()
        {
            var monitor = Monitor();
            var job = registry.Register("ZzTestPlatformHoldMonitorJob" + Guid.NewGuid().ToString("N"));
            var name = "ZzParkedInRun" + Guid.NewGuid().ToString("N");

            PlatformHoldGate.Set(true);

            using var parkedRun = job.Start();
            using var cancel = new CancellationTokenSource();

            var parked = PlatformHoldGate.WaitWithinRunAsync(name, cancel.Token).AsTask();

            monitor.Build(1, true).JobsRunning.Should().Be(0);
            monitor.Build(1, true).Quiesced.Should().BeTrue();

            using (job.Start())
            {
                monitor.Build(1, true).JobsRunning.Should().Be(1, "a run that is not parked is still running");
                monitor.Build(1, true).Quiesced.Should().BeFalse();
            }

            await cancel.CancelAsync();

#pragma warning disable VSTHRD003
            var act = () => parked;
#pragma warning restore VSTHRD003

            await act.Should().ThrowAsync<OperationCanceledException>();

            monitor.Build(1, true).JobsRunning.Should().Be(1, "once nothing is parked the open run counts again");
        }

        [Fact]
        public async Task ARunningMonitorPollsThroughAHoldAndMarksTheNodeStoppedWhenItsTokenIsCancelledAsync()
        {
            var host = System.Net.Dns.GetHostName();
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = connectionString,
                ["PlatformHoldPollMilliseconds"] = "20"
            });
            var monitor = new PlatformHoldMonitor(environment, TestLog.NoOp, registry, () => requests);
            using var stop = new CancellationTokenSource();

            try
            {
                await SetSwitchAsync(true);

                var running = monitor.StartAsync(stop.Token);

                await WaitUntilAsync(() => Task.FromResult(PlatformHoldGate.IsHeld()), "the hold to be applied");

                await SetSwitchAsync(false);
                await WaitUntilAsync(() => Task.FromResult(!PlatformHoldGate.IsHeld()),
                    "the release to be applied, which needs the monitor to run while held");

                await SetSwitchAsync(true);
                await WaitUntilAsync(async () => await HostNodeAsync() is { Held: true, Stopped: false },
                    "the node report");

                await stop.CancelAsync();

                var act = () => running.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);

                await act.Should().ThrowAsync<OperationCanceledException>();

                (await HostNodeAsync())!.Stopped.Should().BeTrue("a held node still marks itself stopped");
            }
            finally
            {
                await stop.CancelAsync();

                await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);
                // ReSharper disable once MethodSupportsCancellation
                await dbContext.PlatformHoldNode.Where(w => w.Instance == host).DeleteAsync();
            }

            return;

            async Task WaitUntilAsync(Func<Task<bool>> condition, string because)
            {
                var deadline = DateTime.UtcNow.AddSeconds(30);

                while (!await condition())
                {
                    if (DateTime.UtcNow > deadline)
                    {
                        throw new TimeoutException("Gave up waiting for: " + because);
                    }

                    await Task.Delay(20, CancellationToken.None);
                }
            }

            async Task<Data.Poco.PlatformHoldNode?> HostNodeAsync()
            {
                await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);

                // ReSharper disable once MethodSupportsCancellation
                return await dbContext.PlatformHoldNode.SingleOrDefaultAsync(w => w.Instance == host);
            }
        }
    }
}