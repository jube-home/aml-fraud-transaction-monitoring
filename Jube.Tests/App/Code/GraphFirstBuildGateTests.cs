/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using Jube.Service.Query.Graph;
using Jube.Service.Query.Graph.Jobs.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.App.Code
{
    [Trait("Category", "Unit")]
    public sealed class GraphFirstBuildGateTests
    {
        private static Task StartLoopAsync(Func<BackgroundJobRun, CancellationToken, Task> cycle,
            Func<CancellationToken, Task>? beforeFirstCycle,
            CancellationToken token)
        {
            return BackgroundJobLoop.RunAsync(new BackgroundJobRegistry().Register("ZzGateJobs:Cycle"), TimeSpan.Zero,
                TimeSpan.FromHours(1), cycle, TestLog.NoOp, beforeFirstCycle, token);
        }

        [Fact]
        public void TheGateIsClosedUntilABuildCycleSucceeds()
        {
            var gate = new GraphFirstBuildGate();

            gate.IsOpen.Should().BeFalse();

            gate.Observe(new GraphBuildResult(1, 1, 0, 0, 0, "WaitingForArchiveKeyIndex"));
            gate.IsOpen.Should().BeFalse("a build that was skipped built nothing");

            gate.Observe(new GraphBuildResult(1, 1, 1, 10, 0, null, new InvalidOperationException("failed"), true));
            gate.IsOpen.Should().BeFalse("a build that failed is not the first successful build");

            gate.Observe(new GraphBuildResult(1, 1, 0, 0, 0, null));
            gate.IsOpen.Should().BeFalse(
                "the first cycle after a start only notes where the archive had reached, or ran out of batches");

            gate.Observe(new GraphBuildResult(1, 1, 1, 10, 0, null, null, true));
            gate.IsOpen.Should().BeTrue();
        }

        [Fact]
        public async Task TheHubsCycleWaitsForTheFirstSuccessfulBuildAndThenRunsAtOnceAsync()
        {
            var gate = new GraphFirstBuildGate();
            var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var stop = new CancellationTokenSource();

            var running = StartLoopAsync((_, _) =>
            {
                started.TrySetResult();

                return Task.CompletedTask;
            }, token =>
            {
                waiting.TrySetResult();

                return gate.WaitAsync(TimeSpan.FromHours(1), token, new SteppedTimerTimeProvider());
            }, stop.Token);

            await waiting.Task.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);
            started.Task.IsCompleted.Should().BeFalse("no build has succeeded, so the hubs have nothing to compute");

            gate.Observe(new GraphBuildResult(1, 1, 1, 10, 0, null, null, true));

            await started.Task.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);

            await stop.CancelAsync();
#pragma warning disable VSTHRD003
            await FluentActions.Awaiting(() => running).Should().ThrowAsync<OperationCanceledException>();
#pragma warning restore VSTHRD003
        }

        [Fact]
        public async Task TheHubsCycleStopsWaitingAfterTheLongestWaitWhenNoBuildEverCompletesAsync()
        {
            var gate = new GraphFirstBuildGate();
            var clock = new SteppedTimerTimeProvider();
            var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var stop = new CancellationTokenSource();
            Task<bool>? wait = null;

            var running = StartLoopAsync((_, _) =>
            {
                started.TrySetResult();

                return Task.CompletedTask;
            }, token =>
            {
                wait = gate.WaitAsync(TimeSpan.FromHours(1), token, clock);
                waiting.TrySetResult();

                return wait;
            }, stop.Token);

            await waiting.Task.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);

            gate.Observe(new GraphBuildResult(0, 0, 0, 0, 0, "WaitingForArchiveKeyIndex"));
            clock.Advance(TimeSpan.FromMinutes(59));
            started.Task.IsCompleted.Should().BeFalse("the longest wait has not passed and no build has completed");

            clock.Advance(TimeSpan.FromMinutes(1));

            await started.Task.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);
            (await wait!).Should().BeFalse("the wait ended on the clock, not on a build");
            gate.IsOpen.Should().BeFalse();

            await stop.CancelAsync();
#pragma warning disable VSTHRD003
            await FluentActions.Awaiting(() => running).Should().ThrowAsync<OperationCanceledException>();
#pragma warning restore VSTHRD003
        }

        [Fact]
        public async Task ACycleWithNoGateRunsAtOnceAsync()
        {
            var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var stop = new CancellationTokenSource();

            var running = StartLoopAsync((_, _) =>
            {
                started.TrySetResult();

                return Task.CompletedTask;
            }, null, stop.Token);

            await started.Task.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);

            await stop.CancelAsync();
#pragma warning disable VSTHRD003
            await FluentActions.Awaiting(() => running).Should().ThrowAsync<OperationCanceledException>();
#pragma warning restore VSTHRD003
        }
    }
}