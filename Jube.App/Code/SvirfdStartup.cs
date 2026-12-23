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
using Jube.BackgroundJobs.Interfaces;
using Jube.Svirfd;
using log4net;

namespace Jube.App.Code
{
    public sealed class SvirfdStartup(
        SvirfdHost host,
        SvirfdSettings settings,
        ILog log,
        IBackgroundJobRegistry backgroundJobs) : IAsyncDisposable
    {
        private readonly TaskCompletionSource loaded = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public bool Prepare()
        {
            if (!host.Enabled)
            {
                return false;
            }

            backgroundJobs.Register("SvirfdStartup:Start", oneShot: true);

            return true;
        }

        public async Task StartAsync(CancellationToken token)
        {
            var job = backgroundJobs.Register("SvirfdStartup:Start", oneShot: true);

            using var run = job.Start();

            try
            {
                await host.StartAsync(token).ConfigureAwait(false);

                run.Items(1);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !token.IsCancellationRequested)
            {
                run.Failed(ex);

                log.Error("Svirfd: loading the index failed, so lookups will not answer.", ex);

                throw;
            }
            finally
            {
                loaded.TrySetResult();
            }
        }

        public async Task WaitForIndexAsync(CancellationToken token)
        {
            if (!host.Enabled || !settings.WaitForReady)
            {
                return;
            }

            await loaded.Task.WaitAsync(settings.StartupWait, token)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

            if (!loaded.Task.IsCompleted && !token.IsCancellationRequested && log.IsWarnEnabled)
            {
                log.Warn(
                    $"Svirfd: the index did not load within {settings.StartupWait}; the host starts without it and lookups answer once it is ready.");
            }
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await host.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("Svirfd: disposing the client failed.", ex);
                }
            }
        }
    }
}