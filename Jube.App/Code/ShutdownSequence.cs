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

namespace Jube.App.Code
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Threading;
    using System.Threading.Tasks;
    using Jube.BackgroundJobs.PlatformHold;
    using Jube.TaskCancellation;
    using Jube.TaskCancellation.Interfaces;
    using Jube.TaskCancellation.Models;
    using log4net;
    using Middlewares;

    public sealed class ShutdownSequence(
        TaskCoordinator taskCoordinator,
        ICancellationTokenProvider cancellationTokenProvider,
        ILog log)
    {
        public async Task RunAsync(ShutdownBudget budget, Func<CancellationToken, Task> stopHost,
            CancellationToken token)
        {
            var clock = Stopwatch.StartNew();

            log.Info($"Shutdown: started with a budget of {budget.Total.TotalSeconds:0} seconds.");

            var yielding = await taskCoordinator.RaiseStoppingAsync(budget.EarlySignal, token).ConfigureAwait(false);

            if (yielding.Count > 0)
            {
                log.Warn(
                    $"Shutdown: not finished stopping before requests drain, and left to finish alongside them: {string.Join(", ", yielding)}.");
            }

            var hostStop = await StopHostAsync(budget, clock, stopHost, token).ConfigureAwait(false);

            await DrainRequestsAsync(Remaining(budget.Requests, clock), token).ConfigureAwait(false);

            List<NamedTask> others =
            [
                hostStop,
                new("CancellationCallbacks",
                    Task.Run(cancellationTokenProvider.Cancel, CancellationToken.None))
            ];

            var running = await taskCoordinator.StillRunningAsync(Remaining(budget.Total, clock), others, token)
                .ConfigureAwait(false);

            if (running.Count > 0)
            {
                log.Warn(
                    $"Shutdown: the budget of {budget.Total.TotalSeconds:0} seconds ran out. Abandoning {running.Count} task(s): {string.Join(", ", running)}.");
            }

            log.Info($"Shutdown: finished in {clock.Elapsed.TotalSeconds:0.0} seconds.");
        }

        public async Task DisposeHostAsync(ShutdownBudget budget, IDisposable host, CancellationToken token)
        {
            var disposal = Task.Run(host.Dispose, CancellationToken.None);

            if (!await CompletesWithinAsync(disposal, ShutdownBudget.Disposal, token).ConfigureAwait(false))
            {
                log.Warn("Shutdown: disposing of the host did not finish in time and is abandoned.");

                return;
            }

            await disposal.ConfigureAwait(false);
        }

        private async Task<NamedTask> StopHostAsync(ShutdownBudget budget, Stopwatch clock,
            Func<CancellationToken, Task> stopHost, CancellationToken token)
        {
            var stopping = CancellationTokenSource.CreateLinkedTokenSource(token);
            stopping.CancelAfter(Remaining(budget.HostStop, clock));

            var hostStop = Task.Run(() => stopHost(stopping.Token), CancellationToken.None);

            if (!await CompletesWithinAsync(hostStop, Remaining(budget.Requests, clock), token).ConfigureAwait(false))
            {
                log.Warn("Shutdown: the web server did not stop within the budget for requests.");
            }
            else if (hostStop.IsFaulted)
            {
                log.Error("Shutdown: stopping the web server failed.", hostStop.Exception);
            }

            return new NamedTask("HostStop", hostStop);
        }

        private async Task DrainRequestsAsync(TimeSpan budget, CancellationToken token)
        {
            if (!PlatformHoldShutdown.SkipsStoreWork("RequestDrain", Console.WriteLine))
            {
                using var drain = CancellationTokenSource.CreateLinkedTokenSource(token);
                drain.CancelAfter(budget);

                try
                {
                    await RequestTrackingMiddleware.WaitForRequestsToDrainAsync(drain.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    log.Debug("Shutdown: stopped waiting for requests to drain.");
                }
            }

            var requests = RequestTrackingMiddleware.InFlight();
            var invocations = PlatformHoldGate.Snapshot().InvocationsInFlight;

            if (requests.Count > 0 || invocations > 0)
            {
                log.Warn(
                    $"Shutdown: abandoning {requests.Count} request(s) still running [{string.Join(", ", requests)}] and {invocations} engine invocation(s) still in flight.");
            }
        }

        private static TimeSpan Remaining(TimeSpan deadline, Stopwatch clock)
        {
            var remaining = deadline - clock.Elapsed;

            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        private static async Task<bool> CompletesWithinAsync(Task task, TimeSpan budget, CancellationToken token)
        {
            await task.WaitAsync(budget, token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            token.ThrowIfCancellationRequested();

            return task.IsCompleted;
        }
    }
}
