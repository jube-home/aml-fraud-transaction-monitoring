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
using System.Net;
using Jube.Cache.Observability;
using Jube.ResilientRespConnection;
using Jube.ResilientRespConnection.Interfaces;
using Jube.BackgroundJobs;
using Jube.TaskCancellation;
using log4net;
using StackExchange.Redis;

namespace Jube.Cache.Resp
{
    public class CacheCallbackPublishSubscribe
    {
        public const string DefaultContentType = "application/json";

        public readonly Task CallbackRemoveSubscriptionTask;
        public readonly Task CallbackSetSubscriptionTask;
        public readonly Task CallbackTimeoutTask;
        public readonly ConcurrentDictionary<Guid, TaskCompletionSource<Callback.Callback>> Callbacks;
        private readonly BackgroundJob addJob;
        private readonly BackgroundJob removeJob;
        private readonly BackgroundJob timeoutJob;
        private readonly int callbackTimeout;
        private readonly RespConnectionHolder connectionHolder;
        private readonly string localCacheInstanceGuidString;
        private int expiredCallbacks;
        private readonly ILog log;
        private readonly ConcurrentDictionary<Guid, DateTime> pendingSince = new();
        private readonly IHybridResilientRespDatabase resilientRespResilientRespDatabase;

        public CacheCallbackPublishSubscribe(RespConnectionHolder connectionHolder,
            IHybridResilientRespDatabase resilientRespResilientRespDatabase,
            ConcurrentDictionary<Guid, TaskCompletionSource<Callback.Callback>> callbacks,
            int callbackTimeout,
            ILog log,
            TaskCoordinator taskCoordinator)
        {
            this.connectionHolder = connectionHolder;
            this.resilientRespResilientRespDatabase = resilientRespResilientRespDatabase;
            Callbacks = callbacks;
            this.log = log;
            this.callbackTimeout = callbackTimeout;
            localCacheInstanceGuidString = Guid.NewGuid().ToString("N");

            addJob = taskCoordinator.BackgroundJobs.Register("CallbackListenAddAsync");
            removeJob = taskCoordinator.BackgroundJobs.Register("CallbackListenRemoveAsync");
            timeoutJob = taskCoordinator.BackgroundJobs.Register("CallbackTimeoutAsync");
            CallbackSetSubscriptionTask = taskCoordinator.RunAsync("CallbackListenAddAsync",
                _ => StartCallbackSubscriptionAddAsync(taskCoordinator.CancellationToken));
            CallbackRemoveSubscriptionTask = taskCoordinator.RunAsync("CallbackListenRemoveAsync",
                _ => StartCallbackSubscriptionRemoveAsync(taskCoordinator.CancellationToken));
            CallbackTimeoutTask = taskCoordinator.RunAsync("CallbackTimeoutAsync",
                _ => StartCallbackTimeoutAsync(taskCoordinator.CancellationToken));
        }

        internal CacheCallbackPublishSubscribe(
            ConcurrentDictionary<Guid, TaskCompletionSource<Callback.Callback>> callbacks,
            ILog log,
            string localCacheInstanceGuidString,
            IHybridResilientRespDatabase resilientRespResilientRespDatabase = null)
        {
            Callbacks = callbacks;
            this.log = log;
            this.localCacheInstanceGuidString = localCacheInstanceGuidString;
            this.resilientRespResilientRespDatabase = resilientRespResilientRespDatabase;
            var registry = new BackgroundJobRegistry();
            addJob = registry.Register("CallbackListenAddAsync");
            removeJob = registry.Register("CallbackListenRemoveAsync");
            timeoutJob = registry.Register("CallbackTimeoutAsync");
        }

        private async Task<Task> StartCallbackTimeoutAsync(CancellationToken token)
        {
            const int pollDelay = 1000;

            while (!token.IsCancellationRequested)
            {
                RunTimeoutSweep();

                await Task.Delay(pollDelay, token);
            }

            return Task.FromResult(Task.CompletedTask);
        }

        private void RunTimeoutSweep()
        {
            using var run = timeoutJob.Start();

            try
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug("Callback Timeout Management: Starting to inspect pending callbacks.");
                }

                var threshold = DateTime.UtcNow.AddMilliseconds(-callbackTimeout);

                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"Callback Timeout Management: Threshold for timeout is {threshold} and it has been offset from now by {callbackTimeout} ms.");
                }

                SweepExpiredCallbacks(threshold);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                run.Failed(ex);

                log.Error(
                    $"Callback Timeout Management: Has created an error trying to timeout callbacks {ex}.");
            }
        }

        internal void SweepExpiredCallbacks(DateTime threshold)
        {
            var stillPending = new HashSet<Guid>();

            foreach (var pendingCallback in Callbacks)
            {
                var guid = pendingCallback.Key;
                var tcs = pendingCallback.Value;

                if (tcs.Task.IsCompletedSuccessfully)
                {
                    pendingSince.TryRemove(guid, out _);

#pragma warning disable VSTHRD002
                    var callback = tcs.Task.GetAwaiter().GetResult();
#pragma warning restore VSTHRD002

                    if (callback.CreatedDate > threshold)
                    {
                        continue;
                    }

                    if (log.IsDebugEnabled)
                    {
                        log.Debug($"Callback Timeout Management: Expired callback {guid} found.");
                    }

                    RemoveExpired(pendingCallback);

                    if (log.IsDebugEnabled)
                    {
                        log.Debug($"Callback Timeout Management: Expired callback {guid} removed..");
                    }

                    continue;
                }

                stillPending.Add(guid);
                var firstSeenPending = pendingSince.GetOrAdd(guid, static _ => DateTime.UtcNow);

                if (firstSeenPending > threshold)
                {
                    continue;
                }

                if (log.IsDebugEnabled)
                {
                    log.Debug($"Callback Timeout Management: Pending callback {guid} has never arrived and is " +
                              "past its timeout; faulting it and removing it.");
                }

                tcs.TrySetException(
                    new TimeoutException($"Callback {guid} was never received within the configured timeout."));

                RemoveExpired(pendingCallback);
                pendingSince.TryRemove(guid, out _);
            }

            foreach (var trackedGuid in pendingSince.Keys.Where(trackedGuid => !stillPending.Contains(trackedGuid)))
            {
                pendingSince.TryRemove(trackedGuid, out _);
            }
        }

        public int TakeExpiredCallbackCount()
        {
            return Interlocked.Exchange(ref expiredCallbacks, 0);
        }

        private void RemoveExpired(KeyValuePair<Guid, TaskCompletionSource<Callback.Callback>> pendingCallback)
        {
            if (Callbacks.TryRemove(pendingCallback))
            {
                Interlocked.Increment(ref expiredCallbacks);
            }
        }

        internal void AddToDictionaryFromSubscription(string channel, byte[] value)
        {
            using var run = addJob.Start();

            try
            {
                var splits = channel.Split(":");

                if (splits[1] == Dns.GetHostName() && splits[2] == localCacheInstanceGuidString)
                {
                    run.Skipped();

                    return;
                }

                var guid = Guid.Parse(splits[3]);
                var tenantRegistryId = int.Parse(splits[4]);
                var contentType = splits.Length > 5 && splits[5].Length > 0
                    ? Uri.UnescapeDataString(splits[5])
                    : DefaultContentType;
                AddToDictionary(value, guid, tenantRegistryId, contentType);
                run.Items(1);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                run.Failed(ex);
                log.Info($"Failed to parse message from channel {channel} with error {ex}.");
            }
        }

        internal void AddToDictionary(byte[] value, Guid guid, int tenantRegistryId,
            string contentType = DefaultContentType)
        {
            var callback = new Callback.Callback
            {
                CreatedDate = DateTime.UtcNow,
                Payload = value,
                ContentType = contentType,
                TenantRegistryId = tenantRegistryId
            };

            var tcs = Callbacks.GetOrAdd(guid,
                _ => new TaskCompletionSource<Callback.Callback>(TaskCreationOptions.RunContinuationsAsynchronously));
            tcs.TrySetResult(callback);
        }

        internal void RemoveFromDictionaryFromSubscription(string channel, RedisValue value)
        {
            using var run = removeJob.Start();

            try
            {
                var splits = channel.Split(":");

                if (splits[1] == Dns.GetHostName() && splits[2] == localCacheInstanceGuidString)
                {
                    run.Skipped();

                    return;
                }

                var guid = Guid.Parse(value.ToString());
                Callbacks.TryRemove(guid, out _);
                run.Items(1);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                run.Failed(ex);
                log.Info($"Failed to parse resp value to guid {value} with error {ex}.");
            }
        }

        private async Task StartCallbackSubscriptionAddAsync(CancellationToken token = default)
        {
            var channel = RedisChannel.Pattern("CallbackSet:*");
            RespSubscription subscription = null;

            try
            {
                subscription = await connectionHolder.SubscribeAsync(channel,
                    (ch, msg) => AddToDictionaryFromSubscription(ch, msg));
                log.Info("Subscribed to RESP callbacks.");

                try
                {
                    await Task.Delay(Timeout.Infinite, token);
                }
                catch (OperationCanceledException)
                {
                    log.Info("Graceful cancellation of RESP callback subscription.");
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"RESP callback subscription error: {ex}");
            }
            finally
            {
                if (subscription != null)
                {
                    await subscription.DisposeAsync();
                }

                log.Info("Unsubscribed from RESP callbacks.");
            }
        }

        private async Task StartCallbackSubscriptionRemoveAsync(CancellationToken token = default)
        {
            var channel = RedisChannel.Pattern("CallbackRemove:*");
            RespSubscription subscription = null;

            try
            {
                subscription = await connectionHolder.SubscribeAsync(channel,
                    (ch, msg) => RemoveFromDictionaryFromSubscription(ch, msg));
                log.Info("Subscribed to RESP callbacks.");

                try
                {
                    await Task.Delay(Timeout.Infinite, token);
                }
                catch (OperationCanceledException)
                {
                    log.Info("Graceful cancellation of RESP callback subscription.");
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"RESP callback subscription error: {ex}");
            }
            finally
            {
                if (subscription != null)
                {
                    await subscription.DisposeAsync();
                }

                log.Info("Unsubscribed from RESP callbacks.");
            }
        }

        public Task PublishAsync(byte[] json, Guid entityAnalysisModelInstanceEntryGuid,
            int tenantRegistryId, string contentType = DefaultContentType, CancellationToken token = default)
        {
            return CacheDiagnostics.RecordAsync("CacheCallbackPublishSubscribe.PublishAsync", async () =>
            {
                try
                {
                    AddToDictionary(json, entityAnalysisModelInstanceEntryGuid, tenantRegistryId, contentType);

                    await resilientRespResilientRespDatabase.PublishAsync(
                        RedisChannel.Pattern(
                            $"CallbackSet:{Dns.GetHostName()}:{localCacheInstanceGuidString}:{entityAnalysisModelInstanceEntryGuid:N}:{tenantRegistryId}{ContentTypeSegment(contentType)}"),
                        json);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error($"Cache SQL: Has created an exception as {ex}.");
                }
            });
        }

        private static string ContentTypeSegment(string contentType)
        {
            return string.IsNullOrEmpty(contentType) || contentType == DefaultContentType
                ? string.Empty
                : ":" + Uri.EscapeDataString(contentType);
        }

        public Task DeleteAsync(Guid entityAnalysisModelInstanceEntryGuid, CancellationToken token = default)
        {
            return CacheDiagnostics.RecordAsync("CacheCallbackPublishSubscribe.DeleteAsync", async () =>
            {
                try
                {
                    Callbacks.TryRemove(entityAnalysisModelInstanceEntryGuid, out _);

                    await resilientRespResilientRespDatabase.PublishAsync(
                        RedisChannel.Pattern($"CallbackRemove:{Dns.GetHostName()}:{localCacheInstanceGuidString}")
                        , new RedisValue(entityAnalysisModelInstanceEntryGuid.ToString("N")));
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error($"Cache SQL: Has created an exception as {ex}.");
                }
            });
        }
    }
}