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

using Jube.Cache.Observability;
using Jube.ResilientRespConnection;
using Jube.ResilientRespConnection.Interfaces;
using Jube.BackgroundJobs;
using Jube.TaskCancellation;
using log4net;
using StackExchange.Redis;

namespace Jube.Cache.Resp
{
    public class CacheActivationWatcherPublishSubscribe
    {
        private readonly BackgroundJob messageJob;
        public readonly Task SubscriptionTask;
        public bool Ready { get; private set; }
        private readonly RespConnectionHolder connectionHolder;
        private readonly ILog log;
        private readonly Action<int, string> onMessage;
        private readonly IHybridResilientRespDatabase resilientRespResilientRespDatabase;

        public CacheActivationWatcherPublishSubscribe(
            RespConnectionHolder connectionHolder,
            IHybridResilientRespDatabase resilientRespResilientRespDatabase,
            ILog log,
            TaskCoordinator taskCoordinator,
            Action<int, string> onMessage)
        {
            this.connectionHolder = connectionHolder;
            this.resilientRespResilientRespDatabase = resilientRespResilientRespDatabase;
            this.log = log;
            this.onMessage = onMessage;
            messageJob = taskCoordinator.BackgroundJobs.Register("ActivationWatcherListenAsync");

            SubscriptionTask = taskCoordinator.RunAsync("ActivationWatcherListenAsync",
                _ => StartSubscriptionAsync(taskCoordinator.CancellationToken));
        }

        internal CacheActivationWatcherPublishSubscribe(
            IHybridResilientRespDatabase resilientRespResilientRespDatabase,
            ILog log)
        {
            this.resilientRespResilientRespDatabase = resilientRespResilientRespDatabase;
            this.log = log;
            messageJob = new BackgroundJobRegistry().Register("ActivationWatcherListenAsync");
            SubscriptionTask = Task.CompletedTask;
            Ready = true;
        }

        private async Task StartSubscriptionAsync(CancellationToken token)
        {
            var channel = RedisChannel.Pattern("ActivationWatcher:*");
            RespSubscription subscription = null;

            try
            {
                subscription = await connectionHolder.SubscribeAsync(channel, (ch, msg) => HandleMessage(ch, msg));
                log.Info("Subscribed to RESP activation watcher events.");
                Ready = true;

                try
                {
                    await Task.Delay(Timeout.Infinite, token);
                }
                catch (OperationCanceledException)
                {
                    log.Info("Graceful cancellation of RESP activation watcher subscription.");
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"RESP activation watcher subscription error: {ex}");
            }
            finally
            {
                Ready = false;
                if (subscription != null)
                {
                    await subscription.DisposeAsync();
                }

                log.Info("Unsubscribed from RESP activation watcher events.");
            }
        }

        private void HandleMessage(string channel, string payload)
        {
            using var run = messageJob.Start();

            try
            {
                var tenantRegistryId = int.Parse(channel.Split(':')[1]);
                onMessage(tenantRegistryId, payload);
                run.Items(1);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                run.Failed(ex);
                log.Info($"Failed to parse activation watcher channel {channel} with error {ex}.");
            }
        }

        public Task PublishAsync(int tenantRegistryId, string payload, CancellationToken token = default)
        {
            return CacheDiagnostics.RecordAsync("CacheActivationWatcherPublishSubscribe.PublishAsync", async () =>
            {
                try
                {
                    await resilientRespResilientRespDatabase.PublishAsync(
                        RedisChannel.Pattern($"ActivationWatcher:{tenantRegistryId}"), payload,
                        CommandFlags.FireAndForget);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error($"Cache RESP: Has created an exception as {ex}.");
                }
            });
        }
    }
}