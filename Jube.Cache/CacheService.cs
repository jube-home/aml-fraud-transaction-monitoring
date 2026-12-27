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

// ReSharper disable UnusedAutoPropertyAccessor.Global

using Jube.Data.Repository.Models;
using System.Collections.Concurrent;
using Jube.Cache.Models;
using Jube.Cache.Orchestrator;
using Jube.Cache.Resp;
using Jube.Cache.Resp.CacheUserRegistryApiKey;
using Jube.Cache.Resp.CacheUserState;
using Jube.Cache.Resp.Callback;
using Jube.ResilientRespConnection;
using Jube.ResilientRespConnection.Interfaces;
using Jube.ResilientRespConnection.Models;
using Jube.TaskCancellation;
using log4net;
using StackExchange.Redis;

namespace Jube.Cache
{
    public class CacheService : IAsyncDisposable
    {
        private readonly bool activationRuleIdempotency;
        private readonly int callbackTimeout;
        private readonly ConcurrentDictionary<Guid, TaskCompletionSource<Callback>> callbacks;
        private readonly Func<RespConnectSettings> connectSettings;
        private readonly bool localCache;
        private readonly long localCacheBytes;
        private readonly bool localCacheFill;
        private readonly TimeSpan maxLruAge;
        private readonly bool messagePackCompression;
        private readonly Func<string> postgresConnectionString;
        private readonly bool publishSubscribe;
        private readonly SemaphoreSlim reconnectGate = new(1, 1);
        private readonly bool storePayloadCountsAndBytes;
        private string currentRespConnectionString;

        public CacheService(string respConnectionString,
            Func<string> postgresConnectionString,
            ConcurrentDictionary<Guid, TaskCompletionSource<Callback>> callbacks, int callbackTimeout,
            bool localCache, bool localCacheFill, long localCacheBytes,
            bool messagePackCompression, bool storePayloadCountsAndBytes, bool publishSubscribe,
            bool hsetOffload,
            TimeSpan maxLruAge,
            bool activationRuleIdempotency, ILog log,
            int sentinelConnectTimeoutMilliseconds = 2000,
            int sentinelSyncTimeoutMilliseconds = 2000,
            int sentinelConnectRetry = 1,
            int reconnectRetryBaseDelayMilliseconds = 100,
            int reconnectRetryMaxDelayMilliseconds = 3000,
            bool backlogFailFast = false,
            Func<RespConnectSettings> connectSettings = null,
            int scanPageSize = 10000)
        {
            var initialSettings = new RespConnectSettings(sentinelConnectTimeoutMilliseconds,
                sentinelSyncTimeoutMilliseconds, sentinelConnectRetry, reconnectRetryBaseDelayMilliseconds,
                reconnectRetryMaxDelayMilliseconds, backlogFailFast);

            this.connectSettings = connectSettings ?? (() => initialSettings);
            currentRespConnectionString = respConnectionString;
            Log = log;
            this.localCache = localCache;
            this.localCacheFill = localCacheFill;
            this.localCacheBytes = localCacheBytes;
            this.messagePackCompression = messagePackCompression;
            this.storePayloadCountsAndBytes = storePayloadCountsAndBytes;
            this.publishSubscribe = publishSubscribe;
            this.callbacks = callbacks;
            this.callbackTimeout = callbackTimeout;
            this.postgresConnectionString = postgresConnectionString;
            this.maxLruAge = maxLruAge;
            this.activationRuleIdempotency = activationRuleIdempotency;

            ConnectionHolder = new RespConnectionHolder(BuildConnection(respConnectionString, initialSettings));

            ResilientRespResilientRespDatabase =
                new ResilientRespConnection.ResilientRespConnection(ConnectionHolder, postgresConnectionString,
                        hsetOffload, log)
                    .GetDatabase();

            CacheAbstractionRepository = new CacheAbstractionRepository(ResilientRespResilientRespDatabase, Log);

            CachePayloadLatestRepository =
                new CachePayloadLatestRepository(postgresConnectionString, ResilientRespResilientRespDatabase, Log,
                    scanPageSize);

            CacheReferenceDateRepository = new CacheReferenceDateRepository(ResilientRespResilientRespDatabase, Log);
            CacheActivationWatcherLastLocationRepository =
                new CacheActivationWatcherLastLocationRepository(ResilientRespResilientRespDatabase, Log);
            CacheSanctionRepository = new CacheSanctionRepository(ResilientRespResilientRespDatabase, Log);
            CacheTtlCounterEntryRepository =
                new CacheTtlCounterEntryRepository(ResilientRespResilientRespDatabase, Log, scanPageSize);
            CacheTtlCounterRepository = new CacheTtlCounterRepository(ResilientRespResilientRespDatabase, Log);
            CacheRateLimitRepository = new CacheRateLimitRepository(
                new ResilientRespConnection.ResilientRespConnection(ConnectionHolder, postgresConnectionString,
                    false, log).GetDatabase(), Log);
            CacheWireReplayRepository = new CacheWireReplayRepository(ResilientRespResilientRespDatabase, Log);

            CacheInvokeIdempotencyRepository =
                new CacheInvokeIdempotencyRepository(ResilientRespResilientRespDatabase, Log);

            CacheUserRegistryApiKeyRepository = new CacheUserRegistryApiKeyRepository(ConnectionHolder,
                ResilientRespResilientRespDatabase, Log);

            CacheUserStateRepository = new CacheUserStateRepository(ConnectionHolder,
                ResilientRespResilientRespDatabase, Log);

            CacheTtlCounterIdempotencyRepository =
                new CacheTtlCounterIdempotencyRepository(ResilientRespResilientRespDatabase, log);
            CacheActivationCaseIdempotencyRepository =
                new CacheActivationCaseIdempotencyRepository(ResilientRespResilientRespDatabase, log);
            CacheActivationNotificationIdempotencyRepository =
                new CacheActivationNotificationIdempotencyRepository(ResilientRespResilientRespDatabase, log);
        }

        public Task InstantiateRepositoriesTask { get; set; }
        public RespConnectionHolder ConnectionHolder { get; }
        public ConnectionMultiplexer ConnectionMultiplexer => ConnectionHolder?.Current.Multiplexer;
        public ConnectionMultiplexer SentinelMultiplexer => ConnectionHolder?.Current.SentinelMultiplexer;
        public string SentinelServiceName => ConnectionHolder?.Current.SentinelServiceName;
        public TimeSpan OldConnectionGrace { get; set; } = TimeSpan.FromSeconds(2);
        public RespConnectionDiagnosticsCounters ConnectionDiagnostics { get; } = new();
        public IHybridResilientRespDatabase ResilientRespResilientRespDatabase { get; set; }
        public CacheAbstractionRepository CacheAbstractionRepository { get; set; }
        public CachePayloadLatestRepository CachePayloadLatestRepository { get; set; }
        public CachePayloadRepository CachePayloadRepository { get; set; }
        public CacheReferenceDateRepository CacheReferenceDateRepository { get; set; }
        public CacheActivationWatcherLastLocationRepository CacheActivationWatcherLastLocationRepository { get; set; }
        public CacheSanctionRepository CacheSanctionRepository { get; set; }
        public CacheTtlCounterEntryRepository CacheTtlCounterEntryRepository { get; set; }
        public CacheTtlCounterRepository CacheTtlCounterRepository { get; set; }
        public CacheRateLimitRepository CacheRateLimitRepository { get; set; }
        public CacheWireReplayRepository CacheWireReplayRepository { get; set; }
        public CacheInvokeIdempotencyRepository CacheInvokeIdempotencyRepository { get; set; }
        public CacheCallbackPublishSubscribe CacheCallbackPublishSubscribe { get; set; }
        public CacheActivationWatcherPublishSubscribe CacheActivationWatcherPublishSubscribe { get; set; }
        public CacheUserRegistryApiKeyRepository CacheUserRegistryApiKeyRepository { get; set; }
        public CacheUserStateRepository CacheUserStateRepository { get; set; }
        public CacheTtlCounterIdempotencyRepository CacheTtlCounterIdempotencyRepository { get; set; }
        public CacheActivationCaseIdempotencyRepository CacheActivationCaseIdempotencyRepository { get; set; }

        public CacheActivationNotificationIdempotencyRepository CacheActivationNotificationIdempotencyRepository
        {
            get;
            set;
        }

        public bool Ready { get; private set; }

        private ILog Log { get; }

        public async Task StartAsync(TaskCoordinator taskCoordinator, Action<int, string> onActivationWatcherMessage)
        {
            using var run = taskCoordinator.BackgroundJobs.Register("InstantiateRepositoriesAsync", oneShot: true)
                .Start();

            CachePayloadRepository = await CachePayloadRepository.CreateAsync(ConnectionHolder,
                ResilientRespResilientRespDatabase,
                postgresConnectionString, Log,
                localCacheFill, localCache, localCacheBytes, messagePackCompression,
                storePayloadCountsAndBytes, publishSubscribe, maxLruAge, activationRuleIdempotency,
                taskCoordinator.BackgroundJobs, taskCoordinator.CancellationToken).ConfigureAwait(false);

            CacheCallbackPublishSubscribe = new CacheCallbackPublishSubscribe(ConnectionHolder,
                ResilientRespResilientRespDatabase, callbacks, callbackTimeout, Log, taskCoordinator);

            CacheActivationWatcherPublishSubscribe = new CacheActivationWatcherPublishSubscribe(ConnectionHolder,
                ResilientRespResilientRespDatabase, Log, taskCoordinator, onActivationWatcherMessage);

            Ready = true;
            run.Items(1);
        }

        public async Task<RespReconnectOutcome> ReconnectAsync(string respConnectionString,
            CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(respConnectionString);

            await reconnectGate.WaitAsync(token).ConfigureAwait(false);

            try
            {
                if (string.Equals(respConnectionString, currentRespConnectionString, StringComparison.Ordinal))
                {
                    return RespReconnectOutcome.Unchanged;
                }

                RespConnection next;

                try
                {
                    var settings = connectSettings();
                    next = await Task.Run(() => BuildConnection(respConnectionString, settings), token)
                        .ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    Log.Error(
                        $"Cache RESP: the new RESP connection could not be established ({ex.GetType().Name}); the previous connection is kept and the next change of the setting will try again.");

                    return RespReconnectOutcome.Failed;
                }

                RespConnection previous;

                try
                {
                    previous = await ConnectionHolder.SwapAsync(next).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    Log.Error(
                        $"Cache RESP: the new RESP connection could not be subscribed ({ex.GetType().Name}); the previous connection is kept.");

                    await DisposeConnectionAsync(next).ConfigureAwait(false);

                    return RespReconnectOutcome.Failed;
                }

                currentRespConnectionString = respConnectionString;
                CachePayloadRepository?.ClearLocalCache();

                Log.Info(
                    "Cache RESP: the connection now points at the new RESP server and the previous connection is being closed.");

                if (OldConnectionGrace > TimeSpan.Zero)
                {
                    await Task.Delay(OldConnectionGrace, token).ConfigureAwait(false);
                }

                await DisposeConnectionAsync(previous).ConfigureAwait(false);

                return RespReconnectOutcome.Switched;
            }
            finally
            {
                reconnectGate.Release();
            }
        }

        public async Task ReconfigureAsync(CancellationToken token)
        {
            try
            {
                var changed = await ConnectionHolder.Current.Multiplexer.ConfigureAsync().WaitAsync(token)
                    .ConfigureAwait(false);

                Log.Info($"Cache RESP: the connection re-read the topology, success {changed}.");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Log.Warn($"Cache RESP: the connection could not re-read the topology ({ex.GetType().Name}).");
            }
        }

        public async ValueTask DisposeAsync()
        {
            CachePayloadRepository?.Dispose();

            if (ConnectionHolder != null)
            {
                await DisposeConnectionAsync(ConnectionHolder.Current).ConfigureAwait(false);
            }

            GC.SuppressFinalize(this);
        }

        private RespConnection BuildConnection(string respConnectionString, RespConnectSettings settings)
        {
            var options = ConfigurationOptions.Parse(respConnectionString);

            options.ReconnectRetryPolicy = new RespReconnectRetryPolicy(
                new ExponentialRetry(settings.ReconnectRetryBaseDelayMilliseconds,
                    settings.ReconnectRetryMaxDelayMilliseconds),
                Log);

            if (settings.BacklogFailFast)
            {
                options.BacklogPolicy = BacklogPolicy.FailFast;
            }

            ConnectionMultiplexer multiplexer;
            ConnectionMultiplexer sentinelMultiplexer = null;

            if (string.IsNullOrEmpty(options.ServiceName))
            {
                multiplexer = ConnectionMultiplexer.Connect(options);
            }
            else
            {
                multiplexer = ConnectViaSentinelWithSplitTimeouts(options,
                    settings.SentinelConnectTimeoutMilliseconds, settings.SentinelSyncTimeoutMilliseconds,
                    settings.SentinelConnectRetry, out sentinelMultiplexer);

                SubscribeToSentinelEvents(sentinelMultiplexer, Log);
            }

            SubscribeToConnectionDiagnostics(multiplexer, ConnectionDiagnostics, Log);

            return new RespConnection(multiplexer, sentinelMultiplexer, options.ServiceName);
        }

        private async Task DisposeConnectionAsync(RespConnection connection)
        {
            await DisposeMultiplexerAsync(connection.Multiplexer).ConfigureAwait(false);
            await DisposeMultiplexerAsync(connection.SentinelMultiplexer).ConfigureAwait(false);
        }

        private async Task DisposeMultiplexerAsync(ConnectionMultiplexer multiplexer)
        {
            if (multiplexer == null)
            {
                return;
            }

            try
            {
                await multiplexer.CloseAsync(false).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Log.Warn($"Cache RESP: a multiplexer could not be closed cleanly as {ex}.");
            }
            finally
            {
                await multiplexer.DisposeAsync().ConfigureAwait(false);
            }
        }

        private static ConnectionMultiplexer ConnectViaSentinelWithSplitTimeouts(ConfigurationOptions dataOptions,
            int sentinelConnectTimeoutMilliseconds, int sentinelSyncTimeoutMilliseconds, int sentinelConnectRetry,
            out ConnectionMultiplexer sentinelMultiplexer)
        {
            var sentinelOptions = dataOptions.Clone();
            sentinelOptions.ConnectTimeout = sentinelConnectTimeoutMilliseconds;
            sentinelOptions.SyncTimeout = sentinelSyncTimeoutMilliseconds;
            sentinelOptions.ConnectRetry = sentinelConnectRetry;
            sentinelOptions.AbortOnConnectFail = false;

            var sentinel = ConnectionMultiplexer.SentinelConnect(sentinelOptions);

            try
            {
                var master = sentinel.GetSentinelMasterConnection(dataOptions);
                sentinelMultiplexer = sentinel;

                return master;
            }
            catch
            {
                sentinel.Dispose();

                throw;
            }
        }

        private static void SubscribeToSentinelEvents(ConnectionMultiplexer sentinelMultiplexer, ILog log)
        {
            sentinelMultiplexer.GetSubscriber().Subscribe(RedisChannel.Pattern("*"),
                (channel, message) => HandleSentinelEvent(log, channel, message));
        }

        internal static void HandleSentinelEvent(ILog log, RedisChannel channel, RedisValue message)
        {
            RespSentinelEventCapture.Enqueue(
                new RespSentinelEventCaptureRecord(DateTime.UtcNow, channel, message));

            log.Warn($"Cache RESP Sentinel: event on channel {channel}: {message}.");
        }

        private static void SubscribeToConnectionDiagnostics(ConnectionMultiplexer connectionMultiplexer,
            RespConnectionDiagnosticsCounters diagnostics, ILog log)
        {
            connectionMultiplexer.ConnectionFailed += (_, args) => HandleConnectionFailed(diagnostics, log, args);
            connectionMultiplexer.ConnectionRestored += (_, args) => HandleConnectionRestored(diagnostics, log, args);
            connectionMultiplexer.ErrorMessage += (_, args) => HandleErrorMessage(diagnostics, log, args);
            connectionMultiplexer.InternalError += (_, args) => HandleInternalError(diagnostics, log, args);
            connectionMultiplexer.ConfigurationChanged +=
                (_, args) => HandleConfigurationChanged(diagnostics, log, args);
            connectionMultiplexer.ConfigurationChangedBroadcast +=
                (_, args) => HandleConfigurationChangedBroadcast(diagnostics, log, args);
        }

        internal static void HandleConnectionFailed(RespConnectionDiagnosticsCounters diagnostics, ILog log,
            ConnectionFailedEventArgs args)
        {
            diagnostics.IncrementConnectionFailed();
            RespFailureSignal.Raise(args.EndPoint?.ToString(), args.ConnectionType, args.FailureType, DateTime.UtcNow);

            RespConnectionEventCapture.Enqueue(new RespConnectionEventCaptureRecord(
                DateTime.UtcNow, RespConnectionEventType.ConnectionFailed, args.EndPoint?.ToString(),
                args.ConnectionType, args.FailureType, null, null, args.Exception?.ToString()));

            log.Error($"Cache RESP: connection failed for endpoint {args.EndPoint} " +
                      $"({args.ConnectionType}), failure type {args.FailureType}.", args.Exception);
        }

        internal static void HandleConnectionRestored(RespConnectionDiagnosticsCounters diagnostics, ILog log,
            ConnectionFailedEventArgs args)
        {
            diagnostics.IncrementConnectionRestored();
            RespFailureSignal.Raise(args.EndPoint?.ToString(), args.ConnectionType, args.FailureType, DateTime.UtcNow);

            RespConnectionEventCapture.Enqueue(new RespConnectionEventCaptureRecord(
                DateTime.UtcNow, RespConnectionEventType.ConnectionRestored, args.EndPoint?.ToString(),
                args.ConnectionType, args.FailureType, null, null, args.Exception?.ToString()));

            log.Warn($"Cache RESP: connection restored for endpoint {args.EndPoint} " +
                     $"({args.ConnectionType}) after failure type {args.FailureType}.");
        }

        internal static void HandleErrorMessage(RespConnectionDiagnosticsCounters diagnostics, ILog log,
            RedisErrorEventArgs args)
        {
            diagnostics.IncrementErrorMessage();

            RespConnectionEventCapture.Enqueue(new RespConnectionEventCaptureRecord(
                DateTime.UtcNow, RespConnectionEventType.ErrorMessage, args.EndPoint.ToString(), null, null,
                null, args.Message, null));

            log.Error($"Cache RESP: server {args.EndPoint} returned error message {args.Message}.");
        }

        internal static void HandleInternalError(RespConnectionDiagnosticsCounters diagnostics, ILog log,
            InternalErrorEventArgs args)
        {
            diagnostics.IncrementInternalError();

            RespConnectionEventCapture.Enqueue(new RespConnectionEventCaptureRecord(
                DateTime.UtcNow, RespConnectionEventType.InternalError, args.EndPoint?.ToString(),
                args.ConnectionType, null, args.Origin, null, args.Exception.ToString()));

            log.Error($"Cache RESP: internal error on endpoint {args.EndPoint} " +
                      $"during {args.Origin}.", args.Exception);
        }

        internal static void HandleConfigurationChanged(RespConnectionDiagnosticsCounters diagnostics, ILog log,
            EndPointEventArgs args)
        {
            diagnostics.IncrementConfigurationChanged();

            RespConnectionEventCapture.Enqueue(new RespConnectionEventCaptureRecord(
                DateTime.UtcNow, RespConnectionEventType.ConfigurationChanged, args.EndPoint.ToString(), null,
                null, null, null, null));

            log.Warn($"Cache RESP: configuration changed for endpoint {args.EndPoint}.");
        }

        internal static void HandleConfigurationChangedBroadcast(RespConnectionDiagnosticsCounters diagnostics,
            ILog log, EndPointEventArgs args)
        {
            diagnostics.IncrementConfigurationChangedBroadcast();

            RespConnectionEventCapture.Enqueue(new RespConnectionEventCaptureRecord(
                DateTime.UtcNow, RespConnectionEventType.ConfigurationChangedBroadcast,
                args.EndPoint.ToString(), null, null, null, null, null));

            log.Warn($"Cache RESP: configuration change broadcast received from endpoint {args.EndPoint}.");
        }
    }
}