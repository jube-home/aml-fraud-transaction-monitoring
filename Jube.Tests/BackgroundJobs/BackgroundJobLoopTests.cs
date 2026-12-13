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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Xunit;

// ReSharper disable once CheckNamespace
namespace Jube.Test.TaskCancellation
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class BackgroundJobLoopTests
    {
        private static string Name()
        {
            return "ZzLoopJobs" + Guid.NewGuid().ToString("N") + ":Cycle";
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
        public async Task AJobStartedByTheCoordinatorCountsOneWorkerAndEndsGracefullyAsync()
        {
            var name = Name();
            var provider = new CancellationTokenProvider();
            var coordinator = new TaskCoordinator(provider);
            var job = coordinator.BackgroundJobs.Register(name);
            var cycles = 0;

            var task = coordinator.RunAsync(name, token => BackgroundJobLoop.RunAsync(job, TimeSpan.Zero,
                TimeSpan.FromHours(1), (run, _) =>
                {
                    Interlocked.Increment(ref cycles);
                    run.Items(1);

                    return Task.CompletedTask;
                }, TestLog.NoOp, null, token));

            await WaitUntilAsync(() => Volatile.Read(ref cycles) == 1, "the first cycle");

            var running = job.Sample();
            running.Workers.Should().Be(1);
            coordinator.BackgroundJobs.All.Should().ContainSingle();

            JobWakeSignal.Signal(name);
            await WaitUntilAsync(() => Volatile.Read(ref cycles) == 2, "the wake signal to start a cycle");

            provider.Cancel();
#pragma warning disable VSTHRD003
            await FluentActions.Awaiting(() => task).Should().ThrowAsync<OperationCanceledException>();
#pragma warning restore VSTHRD003

            var ended = job.Sample();
            ended.Workers.Should().Be(0);
            ended.EndedUnexpectedly.Should().BeFalse();
        }

        [Fact]
        public async Task ACycleThatThrowsIsRecordedAndLoggedAndTheLoopCarriesOnAsync()
        {
            var name = Name();
            var log = new TestLog();
            var registry = new BackgroundJobRegistry();
            var job = registry.Register(name);
            var cycles = 0;
            using var stop = new CancellationTokenSource();

            var loop = BackgroundJobLoop.RunAsync(job, TimeSpan.Zero, TimeSpan.FromMilliseconds(5), (_, _) =>
            {
                Interlocked.Increment(ref cycles);

                throw new InvalidOperationException("probe");
            }, log, null, stop.Token);

            await WaitUntilAsync(() => Volatile.Read(ref cycles) >= 3, "the loop to carry on");
            await stop.CancelAsync();
            await loop.ContinueWith(_ => { }, CancellationToken.None, TaskContinuationOptions.None,
                TaskScheduler.Default);

            job.Sample().Failures.Should().BeGreaterThanOrEqualTo(3);
            var parts = name.Split(':');
            log.Entries.Select(s => s.Message).Should().Contain($"{parts[0]}: the {parts[1]} cycle failed.");
        }
    }
}