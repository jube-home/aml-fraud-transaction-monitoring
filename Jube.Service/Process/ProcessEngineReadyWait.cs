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

using System.Diagnostics;
using Jube.Process.Abstractions.Interfaces;
using log4net;

namespace Jube.Service.Process
{
    public sealed class ProcessEngineReadyWait(
        IProcessEngine engine,
        ILog log,
        TimeSpan? retry = null,
        TimeSpan? logInterval = null,
        TimeSpan? attemptTimeout = null)
    {
        private const string Prefix = "Process: ";

        private readonly TimeSpan retryDelay = retry ?? TimeSpan.FromSeconds(2);
        private readonly TimeSpan logEvery = logInterval ?? TimeSpan.FromSeconds(10);
        private readonly TimeSpan attemptLimit = attemptTimeout ?? TimeSpan.FromSeconds(5);

        public async Task WaitAsync(CancellationToken token)
        {
            var elapsed = Stopwatch.StartNew();
            var lastLogged = TimeSpan.Zero;
            var failures = 0;

            while (!await ReachableAsync(token).ConfigureAwait(false))
            {
                if (failures == 0 || elapsed.Elapsed - lastLogged >= logEvery)
                {
                    lastLogged = elapsed.Elapsed;
                    log.Warn(
                        $"{Prefix}the process background jobs are waiting for the process engine to answer, {elapsed.Elapsed.TotalSeconds:F0} s so far.");
                }

                failures++;

                await Task.Delay(retryDelay, token).ConfigureAwait(false);
            }

            if (failures > 0)
            {
                log.Warn(
                    $"{Prefix}the process engine answered after {elapsed.Elapsed.TotalSeconds:F1} s, the process background jobs start.");
            }
        }

        private async Task<bool> ReachableAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            using var attempt = CancellationTokenSource.CreateLinkedTokenSource(token);
            attempt.CancelAfter(attemptLimit);

            try
            {
                return (await engine.CheckHealthAsync(attempt.Token).WaitAsync(attemptLimit, token)
                    .ConfigureAwait(false)).Reachable;
            }
            catch (Exception) when (!token.IsCancellationRequested)
            {
                return false;
            }
        }
    }
}
