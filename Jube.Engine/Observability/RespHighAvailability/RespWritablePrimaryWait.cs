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
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using log4net;

namespace Jube.Engine.Observability.RespHighAvailability
{
    public sealed class RespWritablePrimaryWait(
        Func<CancellationToken, Task> write,
        Func<CancellationToken, Task> reconfigure,
        ILog log,
        TimeSpan? retry = null,
        TimeSpan? logInterval = null,
        TimeSpan? attemptTimeout = null)
    {
        private const string Prefix = "Cache RESP orchestrator: ";
        private const int AttemptsBetweenReconfigures = 4;

        private const string SingleInstanceAdvice =
            "It waits because EnableRespOrchestrator is True, and one instance on its own cannot fail over the store. For a single-instance deployment set EnableRespOrchestrator to False.";

        private readonly TimeSpan retryDelay = retry ?? TimeSpan.FromMilliseconds(500);
        private readonly TimeSpan logEvery = logInterval ?? TimeSpan.FromSeconds(10);
        private readonly TimeSpan attemptLimit = attemptTimeout ?? TimeSpan.FromSeconds(2);

        public void WaitUntilWritable(Action stopping)
        {
            using var shutdown = new CancellationTokenSource();

            AppDomain.CurrentDomain.ProcessExit += Cancel;

            try
            {
#pragma warning disable VSTHRD002
                WaitAsync(shutdown.Token).GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
            }
            finally
            {
                AppDomain.CurrentDomain.ProcessExit -= Cancel;
            }

            return;

            void Cancel(object sender, EventArgs e)
            {
                // ReSharper disable once AccessToDisposedClosure
                shutdown.Cancel();
                stopping?.Invoke();
            }
        }

        public async Task WaitAsync(CancellationToken token)
        {
            var elapsed = Stopwatch.StartNew();
            var lastLogged = TimeSpan.Zero;
            var failures = 0;

            while (true)
            {
                token.ThrowIfCancellationRequested();

                try
                {
                    await write(token).WaitAsync(attemptLimit, token).ConfigureAwait(false);

                    break;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    token.ThrowIfCancellationRequested();

                    if (failures == 0 || elapsed.Elapsed - lastLogged >= logEvery)
                    {
                        lastLogged = elapsed.Elapsed;
                        log.Warn(
                            $"{Prefix}start-up is waiting for a writable RESP primary before the database migrations and the cache start ({ex.GetType().Name}), {elapsed.Elapsed.TotalSeconds:F0} s so far. {SingleInstanceAdvice}");
                    }

                    failures++;
                }

                if (failures % AttemptsBetweenReconfigures == 0)
                {
                    await reconfigure(token).ConfigureAwait(false);
                }

                await Task.Delay(retryDelay, token).ConfigureAwait(false);
            }

            await reconfigure(token).ConfigureAwait(false);

            if (failures > 0)
            {
                log.Warn(
                    $"{Prefix}the RESP primary is writable after {elapsed.Elapsed.TotalSeconds:F1} s, start-up continues.");
            }
        }
    }
}