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

using System.Collections.Concurrent;
using Jube.RespMessageQueue.Models;
using Jube.ResilientRespConnection;
using log4net;
using StackExchange.Redis;

namespace Jube.RespMessageQueue
{
    public sealed class RespMessageQueueConnection : IDisposable
    {
        private readonly ConcurrentDictionary<string, string> abandoned = new(StringComparer.Ordinal);
        private readonly RespConnectionHolder connectionHolder;
        private readonly Timer timer;
        private int disposed;
        private long lastHeartbeat;
        private long lastSweep = Environment.TickCount64;
        private int ticking;

        public RespMessageQueueConnection(RespConnectionHolder connectionHolder, RespMessageQueueOptions options,
            ILog log)
        {
            this.connectionHolder = connectionHolder ?? throw new ArgumentNullException(nameof(connectionHolder));
            Options = options ?? throw new ArgumentNullException(nameof(options));
            Log = log ?? throw new ArgumentNullException(nameof(log));
            ConsumerId = Guid.NewGuid();
            timer = new Timer(Tick, null, TimeSpan.Zero, Options.HeartbeatInterval);
        }

        public RespMessageQueueOptions Options { get; }
        public RespMessageQueueCounters Counters { get; } = new();
        public Guid ConsumerId { get; }
        internal ILog Log { get; }
        internal IDatabase Database => connectionHolder.Database;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0)
            {
                return;
            }

            timer.Dispose();

            try
            {
                Database.KeyDelete(RespMessageQueueKeys.Consumer(ConsumerId));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Log.Warn(
                    $"RESP message queue: the heartbeat key could not be removed on disposal ({ex.GetType().Name}); it expires by itself.");
            }
        }

        private void Tick(object? state)
        {
            _ = TickAsync();
        }

        public async Task SweepAsync()
        {
            var database = Database;

            foreach (var entry in abandoned)
            {
                await ReturnAsync(database, entry.Key, entry.Value).ConfigureAwait(false);
                abandoned.TryRemove(entry.Key, out _);
            }

            foreach (var processingKey in (await database.SetMembersAsync(RespMessageQueueKeys.ProcessingSet)
                             .ConfigureAwait(false)).Select(member => member.ToString()))
            {
                if (!RespMessageQueueKeys.TryParseProcessing(processingKey, out var listKey, out var consumerId)
                    || consumerId == ConsumerId
                    || await database.KeyExistsAsync(RespMessageQueueKeys.Consumer(consumerId)).ConfigureAwait(false))
                {
                    continue;
                }

                var returned = await ReturnAsync(database, processingKey, listKey).ConfigureAwait(false);

                if (returned > 0)
                {
                    Log.Warn(
                        $"RESP message queue: returned {returned} message(s) held by a consumer that is no longer alive to {listKey}.");
                }
            }
        }

        internal async Task EnsureAliveAsync()
        {
            var last = Interlocked.Read(ref lastHeartbeat);

            if (last != 0 && Environment.TickCount64 - last < Options.HeartbeatInterval.TotalMilliseconds)
            {
                return;
            }

            await BeatAsync().ConfigureAwait(false);
        }

        internal void Abandon(string processingKey, string listKey)
        {
            abandoned[processingKey] = listKey;
        }

        private static async Task<long> ReturnAsync(IDatabase database, string processingKey, string listKey)
        {
            long returned = 0;

            while (!(await database.ListMoveAsync(processingKey, listKey, ListSide.Right, ListSide.Left)
                       .ConfigureAwait(false)).IsNull)
            {
                returned++;
            }

            await database.SetRemoveAsync(RespMessageQueueKeys.ProcessingSet, processingKey).ConfigureAwait(false);

            return returned;
        }

        private async Task BeatAsync()
        {
            var started = Environment.TickCount64;

            await Database.StringSetAsync(RespMessageQueueKeys.Consumer(ConsumerId), 1, Options.HeartbeatExpiry)
                .ConfigureAwait(false);

            Interlocked.Exchange(ref lastHeartbeat, started);
        }

        private async Task TickAsync()
        {
            if (Volatile.Read(ref disposed) != 0 || Interlocked.Exchange(ref ticking, 1) != 0)
            {
                return;
            }

            try
            {
                await BeatAsync().ConfigureAwait(false);

                if (Environment.TickCount64 - lastSweep >= Options.SweepInterval.TotalMilliseconds
                    && Options.SweepSuspended?.Invoke() != true)
                {
                    lastSweep = Environment.TickCount64;
                    await SweepAsync().ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Log.Warn(
                    $"RESP message queue: the heartbeat or sweep failed ({ex.GetType().Name}) and runs again at the next interval.");
            }
            finally
            {
                Interlocked.Exchange(ref ticking, 0);
            }
        }
    }
}