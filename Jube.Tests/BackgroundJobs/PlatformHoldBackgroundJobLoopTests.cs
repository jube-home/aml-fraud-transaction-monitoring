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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.BackgroundJobs
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class PlatformHoldBackgroundJobLoopTests : IDisposable
    {
        public PlatformHoldBackgroundJobLoopTests()
        {
            PlatformHoldGate.Reset();
        }

        public void Dispose()
        {
            PlatformHoldGate.Reset();
        }

        private static Task RunLoopAsync(BackgroundJobRegistry registry, string name,
            Func<BackgroundJobRun, CancellationToken, Task> cycle, CancellationToken token)
        {
            return BackgroundJobLoop.RunAsync(registry.Register(name), TimeSpan.Zero, TimeSpan.FromMilliseconds(20),
                cycle, TestLog.NoOp, null, token);
        }

        private static async Task WaitUntilAsync(Func<bool> condition, string because)
        {
            var deadline = DateTime.UtcNow.AddSeconds(30);

            while (!condition())
            {
                if (DateTime.UtcNow > deadline)
                {
                    throw new TimeoutException("Gave up waiting for: " + because);
                }

                await Task.Delay(10, CancellationToken.None);
            }
        }

        [Fact]
        public async Task AHeldLoopParksBeforeStartingARunAndResumesOnReleaseAsync()
        {
            var name = "ZzHeldJob" + Guid.NewGuid().ToString("N") + ":Probe";
            var registry = new BackgroundJobRegistry();
            var cycles = 0;

            PlatformHoldGate.Set(true);

            using var cts = new CancellationTokenSource();
            var loop = RunLoopAsync(registry, name, (run, _) =>
            {
                // ReSharper disable once AccessToModifiedClosure
                Interlocked.Increment(ref cycles);
                run.Items(1);

                return Task.CompletedTask;
            }, cts.Token);

            await WaitUntilAsync(() => PlatformHoldGate.ParkedUnder(name) > 0,
                "the loop to park at the gate");
            await Task.Delay(100, CancellationToken.None);

            Volatile.Read(ref cycles).Should().Be(0, "a held loop starts no run");
            registry.All.Should().OnlyContain(o => o.RunsInFlight == 0);

            PlatformHoldGate.Set(false);

            await WaitUntilAsync(() => Volatile.Read(ref cycles) >= 3, "the loop to resume after release");

            PlatformHoldGate.Set(true);

            await WaitUntilAsync(() => PlatformHoldGate.ParkedUnder(name) > 0,
                "the loop to park again when the hold returns");

            var parkedAt = Volatile.Read(ref cycles);
            await Task.Delay(100, CancellationToken.None);

            Volatile.Read(ref cycles).Should().Be(parkedAt);

            await cts.CancelAsync();
            await FluentActions.Awaiting(() => loop.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None)).Should()
                .ThrowAsync<OperationCanceledException>();

            PlatformHoldGate.Snapshot().ParkedNames.Should().NotContain(name);
        }

        [Fact]
        public async Task AHeldLoopStopsWhenItsOwnTokenIsCancelledAndRecordsNoFailureAsync()
        {
            var name = "ZzHeldJobStop" + Guid.NewGuid().ToString("N") + ":Probe";
            var registry = new BackgroundJobRegistry();

            PlatformHoldGate.Set(true);

            using var cts = new CancellationTokenSource();
            var loop = RunLoopAsync(registry, name, (_, _) => Task.CompletedTask, cts.Token);

            await WaitUntilAsync(() => PlatformHoldGate.ParkedUnder(name) > 0, "the loop to park at the gate");

            await cts.CancelAsync();
            await FluentActions.Awaiting(() => loop.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None)).Should()
                .ThrowAsync<OperationCanceledException>();

            registry.Find(name)!.Sample().Failures.Should().Be(0);
        }

        [Fact]
        public async Task TheLoopThatRunsThroughAHoldNeverParksAsync()
        {
            var name = "ZzThroughHoldJob" + Guid.NewGuid().ToString("N") + ":Probe";
            var registry = new BackgroundJobRegistry();
            var cycles = 0;

            PlatformHoldGate.Set(true);

            using var cts = new CancellationTokenSource();
            var loop = BackgroundJobLoop.RunThroughPlatformHoldAsync(registry.Register(name),
                () => TimeSpan.FromMilliseconds(5), (_, _) =>
                {
                    Interlocked.Increment(ref cycles);

                    return Task.CompletedTask;
                }, TestLog.NoOp, cts.Token);

            await WaitUntilAsync(() => Volatile.Read(ref cycles) >= 3, "the loop to run while held");
            PlatformHoldGate.ParkedUnder(name).Should().Be(0);

            await cts.CancelAsync();

            var act = () => loop.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);

            await act.Should().ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public async Task TheLoopThatRunsThroughAHoldRecordsAFailureCarriesOnAndEndsWhenThereIsNoNextIntervalAsync()
        {
            var name = "ZzThroughHoldJob" + Guid.NewGuid().ToString("N") + ":Probe";
            var job = new BackgroundJobRegistry().Register(name);
            var cycles = 0;

            await BackgroundJobLoop.RunThroughPlatformHoldAsync(job,
                    () => Volatile.Read(ref cycles) < 3 ? TimeSpan.FromMilliseconds(5) : null, (_, _) =>
                    {
                        Interlocked.Increment(ref cycles);

                        throw new InvalidOperationException("probe");
                    }, TestLog.NoOp, CancellationToken.None)
                .WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);

            cycles.Should().Be(3);
            job.Sample().Failures.Should().Be(3);
        }
    }
}
