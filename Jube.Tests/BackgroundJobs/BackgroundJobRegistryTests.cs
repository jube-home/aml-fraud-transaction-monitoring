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
using Jube.BackgroundJobs.Models;
using Jube.TaskCancellation;
using Xunit;

// ReSharper disable once CheckNamespace
namespace Jube.Test.TaskCancellation
{
    [Trait("Category", "Unit")]
    public sealed class BackgroundJobRegistryTests
    {
        private readonly BackgroundJobRegistry registry = new();

        private static string Name() => "ZzTestJob" + Guid.NewGuid().ToString("N");

        [Fact]
        public void RunsItemsSkippedAndFailuresAreCountedThenReset()
        {
            var job = registry.Register(Name());

            using (var run = job.Start())
            {
                run.Items(5);
            }

            using (var run = job.Start())
            {
                run.Skipped();
            }

            using (var run = job.Start())
            {
                run.Failed(new InvalidOperationException("boom"));
            }

            var sample = job.Sample();

            sample.Runs.Should().Be(3);
            sample.Items.Should().Be(5);
            sample.Skipped.Should().Be(1);
            sample.Failures.Should().Be(1);
            sample.LastError.Should().MatchRegex(@"^Unexpected \(ref [0-9a-f]{8}\)$");
            job.Sample().Runs.Should().Be(0, "the interval counters reset when sampled");
            job.Sample().LastError.Should().Be(sample.LastError, "the last error survives the reset");
        }

        [Fact]
        public void TheSlowestRunAndTheTotalAreKept()
        {
            var job = registry.Register(Name());

            using (job.Start())
            {
                Thread.Sleep(60);
            }

            using (job.Start())
            {
            }

            var sample = job.Sample();

            sample.MaximumMilliseconds.Should().BeGreaterThanOrEqualTo(50);
            sample.TotalMilliseconds.Should().BeGreaterThanOrEqualTo(sample.MaximumMilliseconds);
        }

        [Fact]
        public void ConsecutiveFailuresResetOnASuccessAndOnASkip()
        {
            var job = registry.Register(Name());

            for (var i = 0; i < 3; i++)
            {
                using var run = job.Start();
                run.Failed(new Exception("x"));
            }

            job.Sample().ConsecutiveFailures.Should().Be(3);

            using (var run = job.Start())
            {
                run.Skipped();
            }

            job.Sample().ConsecutiveFailures.Should()
                .Be(0, "a cycle that ran and found nothing to do is a successful cycle");

            using (var run = job.Start())
            {
                run.Failed(new Exception("y"));
            }

            job.Sample().ConsecutiveFailures.Should().Be(1);

            using (job.Start())
            {
            }

            job.Sample().ConsecutiveFailures.Should().Be(0);
        }

        [Fact]
        public void AJobThatDidNothingStillProducesASampleSoItIsVisible()
        {
            var job = registry.Register(Name());
            job.Started();

            var sample = job.Sample();

            sample.Alive.Should().BeTrue();
            sample.Runs.Should().Be(0);
            sample.RunningMilliseconds.Should().Be(0);
            registry.All.Should().Contain(job);
        }

        [Fact]
        public void RunningMillisecondsShowsTheOldestRunInFlightAndIsZeroOnceItCompletes()
        {
            var job = registry.Register(Name());

            using (job.Start())
            {
                Thread.Sleep(80);

                job.Sample().RunningMilliseconds.Should().BeGreaterThanOrEqualTo(60);
            }

            job.Sample().RunningMilliseconds.Should().Be(0);
        }

        [Fact]
        public void AWorkerThatEndsWithAnExceptionIsDeadWithItsError()
        {
            var job = registry.Register(Name());
            job.Started();
            job.Ended(new TimeoutException("stuck dependency"));

            var sample = job.Sample();

            sample.Alive.Should().BeFalse();
            sample.EndedUnexpectedly.Should().BeTrue();
            sample.LastError.Should().StartWith("Timeout (ref ");
            sample.LastFailedDate.Should().NotBeNull();
        }

        [Fact]
        public void AGracefulEndAndACancellationAreNotUnexpectedAndAOneShotMayReturnButNotFault()
        {
            var graceful = registry.Register(Name());
            graceful.Started();
            graceful.Ended(null, true);

            var cancelled = registry.Register(Name());
            cancelled.Started();
            cancelled.Ended(new OperationCanceledException());

            var oneShot = registry.Register(Name(), oneShot: true);
            oneShot.Started();
            oneShot.Ended();

            var faultedOneShot = registry.Register(Name(), oneShot: true);
            faultedOneShot.Started();
            faultedOneShot.Ended(new Exception("fault"));

            graceful.Sample().EndedUnexpectedly.Should().BeFalse();
            cancelled.Sample().EndedUnexpectedly.Should().BeFalse();
            oneShot.Sample().EndedUnexpectedly.Should().BeFalse();
            faultedOneShot.Sample().EndedUnexpectedly.Should().BeTrue();
        }

        [Fact]
        public void SeveralWorkersOnOneNameStayAliveUntilTheLastEnds()
        {
            var job = registry.Register(Name());
            job.Started();
            job.Started();
            job.Ended(null, true);

            job.Sample().Alive.Should().BeTrue();
            job.Ended(null, true);
            job.Sample().Alive.Should().BeFalse();
        }

        [Fact]
        public void RegisterIsIdempotentPerNameAndTheFirstOptionsWin()
        {
            var name = Name();
            var first = registry.Register(name, TimeSpan.FromHours(2));

            registry.Register(name).Should().BeSameAs(first);
            first.RunningWarnAfter.Should().Be(TimeSpan.FromHours(2));
        }

        [Fact]
        public void TheErrorIsOneLineAndTruncated()
        {
            var job = registry.Register(Name());

            using (var run = job.Start())
            {
                run.Failed(new Exception("a\nb" + new string('x', 1000)));
            }

            var error = job.Sample().LastError!;

            error.Length.Should().BeLessThanOrEqualTo(300);
            error.Should().NotContain("\n");
        }

        [Fact]
        public void ARunDisposedTwiceIsCountedOnce()
        {
            var job = registry.Register(Name());
            using var run = job.Start();

            run.Dispose();
            run.Dispose();

            job.Sample().Runs.Should().Be(1);
        }

        [Fact]
        public async Task ManyThreadsCountExactlyAsync()
        {
            var job = registry.Register(Name());

            await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
            {
                for (var i = 0; i < 2000; i++)
                {
                    using var run = job.Start();
                    run.Items(2);
                }
            })));

            var sample = job.Sample();

            sample.Runs.Should().Be(16000);
            sample.Items.Should().Be(32000);
            sample.RunningMilliseconds.Should().Be(0);
        }

        [Fact]
        public async Task TaskCoordinatorMarksAFaultedTaskNotAliveWithItsErrorAsync()
        {
            var name = Name();
            var coordinator = new TaskCoordinator(new CancellationTokenProvider(), null, registry);

            await coordinator.RunAsync(name, _ => throw new InvalidOperationException("worker fault"));

            var sample = registry.Find(name)!.Sample();

            sample.Alive.Should().BeFalse();
            sample.EndedUnexpectedly.Should().BeTrue();
            sample.LastError.Should().MatchRegex(@"^Unexpected \(ref [0-9a-f]{8}\)$");
        }

        [Fact]
        public async Task TaskCoordinatorKeepsATaskAliveWhileItRunsAndEndsItGracefullyOnCancellationAsync()
        {
            var name = Name();
            var provider = new CancellationTokenProvider();
            var coordinator = new TaskCoordinator(provider, null, registry);

            var task = coordinator.RunAsync(name, token => Task.Delay(Timeout.Infinite, token));

            await Task.Delay(100);
            registry.Find(name)!.Sample().Alive.Should().BeTrue();

            provider.Cancel();
            await Task.WhenAny(task, Task.Delay(5000));

            var sample = registry.Find(name)!.Sample();

            sample.Alive.Should().BeFalse();
            sample.EndedUnexpectedly.Should().BeFalse();
        }

        [Fact]
        public async Task TaskCoordinatorFlagsATaskThatReturnsWithoutBeingCancelledAsync()
        {
            var name = Name();
            var coordinator = new TaskCoordinator(new CancellationTokenProvider(), null, registry);

            await coordinator.RunAsync(name, _ => Task.CompletedTask);

            var sample = registry.Find(name)!.Sample();

            sample.Alive.Should().BeFalse();
            sample.EndedUnexpectedly.Should().BeTrue();
            sample.LastError.Should().StartWith("EndedUnexpectedly (ref ");
        }

        [Fact]
        public void TwoRegistriesDoNotShareJobsOrOptions()
        {
            var other = new BackgroundJobRegistry(new BackgroundJobOptions
                { DefaultRunningWarnAfter = TimeSpan.FromHours(1) });
            var name = Name();

            registry.Register(name);

            other.Find(name).Should().BeNull();
            other.All.Should().BeEmpty();
            other.Options.DefaultRunningWarnAfter.Should().Be(TimeSpan.FromHours(1));
            registry.Options.DefaultRunningWarnAfter.Should().Be(TimeSpan.FromMinutes(10));
        }

        [Fact]
        public void TheQueueRegistryBelongsToTheJobRegistryThatOwnsIt()
        {
            var other = new BackgroundJobRegistry();
            var name = Name();

            registry.Queues.Register(name, () => new BackgroundQueueSample(1));

            registry.Queues.Names.Should().Contain(name);
            other.Queues.Names.Should().NotContain(name);
        }
    }
}