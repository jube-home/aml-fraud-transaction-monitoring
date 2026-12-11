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

using Jube.BackgroundJobs.PlatformHold;
using log4net;

namespace Jube.BackgroundJobs
{
    public static class BackgroundJobLoop
    {
        public static async Task RunAsync(BackgroundJob job, TimeSpan delay, TimeSpan wait,
            Func<BackgroundJobRun, CancellationToken, Task> cycle, ILog log,
            Func<CancellationToken, Task>? beforeFirstCycle, CancellationToken token)
        {
            await Task.Delay(delay, token).ConfigureAwait(false);

            if (beforeFirstCycle != null)
            {
                await PlatformHoldGate.WaitAsync(job.Name, token).ConfigureAwait(false);
                await beforeFirstCycle(token).ConfigureAwait(false);
            }

            while (!token.IsCancellationRequested)
            {
                await PlatformHoldGate.WaitAsync(job.Name, token).ConfigureAwait(false);

                await RunCycleAsync(job, cycle, log, token).ConfigureAwait(false);

                await JobWakeSignal.WaitAsync(job.Name, wait, token).ConfigureAwait(false);
            }
        }

        public static async Task RunThroughPlatformHoldAsync(BackgroundJob job, Func<TimeSpan?> interval,
            Func<BackgroundJobRun, CancellationToken, Task> cycle, ILog log, CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                await RunCycleAsync(job, cycle, log, token).ConfigureAwait(false);

                if (interval() is not { } wait)
                {
                    return;
                }

                await Task.Delay(wait, token).ConfigureAwait(false);
            }
        }

        private static async Task RunCycleAsync(BackgroundJob job,
            Func<BackgroundJobRun, CancellationToken, Task> cycle, ILog log, CancellationToken token)
        {
            using var run = job.Start();

            try
            {
                await cycle(run, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !token.IsCancellationRequested)
            {
                run.Failed(ex);
                log.Error(CycleFailure(job.Name), ex);
            }
        }

        private static string CycleFailure(string name)
        {
            var parts = name.Split(':', 2);

            return parts.Length == 2
                ? $"{parts[0]}: the {parts[1]} cycle failed."
                : $"{name}: the cycle failed.";
        }
    }
}
