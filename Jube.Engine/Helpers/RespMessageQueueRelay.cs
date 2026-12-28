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
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Jube.BackgroundJobs.PlatformHold;
    using Jube.RespMessageQueue;
    using Jube.RespMessageQueue.Models;
    using log4net;

    public static class RespMessageQueueRelay
    {
        public static readonly TimeSpan DefaultDrainBudget = TimeSpan.FromSeconds(30);
        public static readonly TimeSpan DefaultInitialBackoff = TimeSpan.FromSeconds(1);
        public static readonly TimeSpan DefaultMaximumBackoff = TimeSpan.FromSeconds(30);

        public static async Task RunAsync<T>(RespMessageQueue<T> queue, int batchSize,
            Func<RespMessageQueueBatch<T>, CancellationToken, Task> work,
            Func<IReadOnlyList<byte[]>, CancellationToken, Task> deadLetterUnreadable,
            string name, ILog log,
            CancellationToken stopping, TimeSpan? drainBudget = null,
            TimeSpan? initialBackoff = null, TimeSpan? maximumBackoff = null)
        {
            var budget = drainBudget ?? DefaultDrainBudget;
            var initial = initialBackoff ?? DefaultInitialBackoff;
            var maximum = maximumBackoff ?? DefaultMaximumBackoff;
            var backoff = initial;
            var owners = new Dictionary<RespMessageQueueOwner, (TimeSpan Backoff, DateTime Due)>();
            using var drain = new CancellationTokenSource();
            await using var registration = stopping.UnsafeRegister(static state =>
            {
                var (source, limit) = ((CancellationTokenSource, TimeSpan))state!;
                source.CancelAfter(limit);
            }, (drain, budget));

            while (!stopping.IsCancellationRequested)
            {
                RespMessageQueueBatch<T> batch;

                try
                {
                    await PlatformHoldGate.WaitAsync(name, stopping).ConfigureAwait(false);

                    batch = await queue.DequeueAsync(batchSize, stopping,
                            token => PlatformHoldGate.WaitAsync(name, token),
                            owner => !owners.TryGetValue(owner, out var state) || DateTime.UtcNow >= state.Due)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stopping.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error(
                        $"{name}: the dequeue failed ({ex.GetType().Name}); trying again in {backoff.TotalSeconds:0.##} seconds.");
                    backoff = await WaitAsync(backoff, maximum, stopping).ConfigureAwait(false);

                    continue;
                }

                try
                {
                    if (batch.Unreadable.Count > 0)
                    {
                        await deadLetterUnreadable(batch.Unreadable, drain.Token).ConfigureAwait(false);
                    }

                    await work(batch, drain.Token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error(
                        $"{name}: {batch.Ids.Count} message(s) were not processed and go back to the head of the queue.",
                        ex);

                    await SettleAsync(() => queue.NackAsync(batch, true, CancellationToken.None), name, log, initial,
                        maximum, stopping).ConfigureAwait(false);

                    var failedBackoff = owners.TryGetValue(batch.Owner, out var failed)
                        ? failed.Backoff < maximum - failed.Backoff ? failed.Backoff * 2 : maximum
                        : initial;

                    owners[batch.Owner] = (failedBackoff, DateTime.UtcNow + failedBackoff);

                    continue;
                }

                await SettleAsync(() => queue.AckAsync(batch, CancellationToken.None), name, log, initial, maximum,
                    stopping).ConfigureAwait(false);

                owners.Remove(batch.Owner);
                backoff = initial;
            }

            PlatformHoldShutdown.SkipsStoreWork(name, log.Info);
        }

        private static async Task SettleAsync(Func<Task> settle, string name, ILog log, TimeSpan initial,
            TimeSpan maximum, CancellationToken stopping)
        {
            var backoff = initial;

            while (true)
            {
                try
                {
                    await settle().ConfigureAwait(false);

                    return;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error($"{name}: the batch could not be settled ({ex.GetType().Name}).");

                    if (stopping.IsCancellationRequested)
                    {
                        log.Warn(
                            $"{name}: stopping with the batch unsettled; it is returned to the queue after this process has gone.");

                        return;
                    }

                    backoff = await WaitAsync(backoff, maximum, stopping).ConfigureAwait(false);
                }
            }
        }

        private static async Task<TimeSpan> WaitAsync(TimeSpan backoff, TimeSpan maximum,
            CancellationToken stopping)
        {
            try
            {
                await Task.Delay(backoff, stopping).ConfigureAwait(false);
            }
            // codeql[cs/empty-catch-block]
            catch (OperationCanceledException) when (stopping.IsCancellationRequested)
            {
            }

            var doubled = backoff + backoff;

            return doubled < maximum ? doubled : maximum;
        }
    }
}