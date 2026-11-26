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

namespace Jube.Engine.Helpers
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using log4net;

    public static class ConcurrentQueueRelay
    {
        public static readonly TimeSpan DefaultDrainBudget = TimeSpan.FromSeconds(30);

        public static async Task RunAsync<T>(
            ConcurrentQueue<T> queue, CancellationToken stopping, string name, ILog log,
            Func<T, CancellationToken, Task> dispatch, TimeSpan? drainBudget = null, TimeSpan? idleDelay = null)
        {
            var budget = drainBudget ?? DefaultDrainBudget;
            var idle = idleDelay ?? TimeSpan.FromSeconds(1);
            CancellationTokenSource drain = null;

            try
            {
                while (true)
                {
                    if (stopping.IsCancellationRequested)
                    {
                        drain ??= new CancellationTokenSource(budget);

                        if (queue.IsEmpty)
                        {
                            log.Debug($"{name}: Cancellation requested and queue empty. Exiting.");

                            break;
                        }

                        if (drain.IsCancellationRequested)
                        {
                            log.Warn($"{name}: the drain time of {budget.TotalSeconds:0.##} seconds ran out with {queue.Count} item(s) still undispatched.");

                            break;
                        }
                    }

                    if (queue.TryDequeue(out var item))
                    {
                        try
                        {
                            await dispatch(item, drain?.Token ?? stopping).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException) when (drain is { IsCancellationRequested: true })
                        {
                            log.Warn($"{name}: the drain time of {budget.TotalSeconds:0.##} seconds ran out while dispatching, leaving {queue.Count} item(s) still undispatched.");

                            break;
                        }
                        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
                        {
                            log.Warn($"{name}: a dispatch was cancelled by the stop; the {queue.Count} item(s) still queued will be dispatched under the drain time.");
                        }
                    }
                    else
                    {
                        try
                        {
                            await Task.Delay(idle, stopping).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
                        {
                        }
                    }
                }
            }
            finally
            {
                drain?.Dispose();
            }
        }
    }
}
