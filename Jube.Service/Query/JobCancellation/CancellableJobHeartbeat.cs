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
using log4net;

namespace Jube.Service.Query.JobCancellation
{
    public sealed class CancellableJobHeartbeat : IAsyncDisposable
    {
        private readonly CancellationTokenSource cancel;
        private readonly CancellationTokenSource stop = new();
        private readonly Task loop;
        private readonly ILog log;
        private readonly string name;
        private readonly Func<CancellationToken, Task> beat;
        private readonly Func<CancellationToken, Task<bool>> isCancelRequested;
        private readonly TimeSpan every;

        public CancellableJobHeartbeat(ILog log, string name, TimeSpan every, CancellationToken node,
            Func<CancellationToken, Task> beat, Func<CancellationToken, Task<bool>> isCancelRequested)
        {
            this.log = log;
            this.name = name;
            this.every = every;
            this.beat = beat;
            this.isCancelRequested = isCancelRequested;

            cancel = CancellationTokenSource.CreateLinkedTokenSource(node);
            loop = LoopAsync();
        }

        public CancellationToken Token => cancel.Token;

        public bool CancelRequested { get; private set; }

        public async ValueTask DisposeAsync()
        {
            await stop.CancelAsync().ConfigureAwait(false);
            await loop.ConfigureAwait(false);

            stop.Dispose();
            cancel.Dispose();
        }

        private async Task LoopAsync()
        {
            try
            {
                while (true)
                {
                    await BeatAsync().ConfigureAwait(false);
                    await Task.Delay(every, stop.Token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"{name}: the heartbeat stopped.");
                }
            }
        }

        private async Task BeatAsync()
        {
            try
            {
                await beat(stop.Token).ConfigureAwait(false);

                if (await isCancelRequested(stop.Token).ConfigureAwait(false))
                {
                    CancelRequested = true;

                    await cancel.CancelAsync().ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error($"{name}: the heartbeat failed.", ex);
            }
        }
    }
}
