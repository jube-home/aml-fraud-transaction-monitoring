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

using Jube.Data.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Cache;
using Jube.Cache.Orchestrator;
using Jube.Cache.Observability.CacheCallCounters;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Engine.BackgroundTasks.TaskStarters.Metrics;
using Jube.Engine.BackgroundTasks.TaskStarters.Metrics.OpenTelemetry;
using Jube.Engine.Observability;
using Jube.BackgroundJobs.PlatformHold;

namespace Jube.Engine.BackgroundTasks.TaskStarters
{
    public class InfrastructureHealthMetricsStarter(Context.Context context)
    {
        private const int SampleIntervalMilliseconds = 60000;
        private const int GroupTimeoutMilliseconds = 45000;
        private EtcdMetricSampler etcdMetricSampler;
        private DockerContainerMetricSampler dockerContainerMetricSampler;
        private DockerEventSampler dockerEventSampler;
        private DockerHostMetricSampler dockerHostMetricSampler;
        private DockerProxyClient dockerProxyClient;
        private bool postgresLogEntryLoggingCollectorWarningLogged;
        private PatroniMetricSampler patroniMetricSampler;
        private PostgresLogSampler postgresLogSampler;
        private PostgresMetricSampler postgresMetricSampler;
        private RespMetricSampler respMetricSampler;

        public async Task StartAsync()
        {
            var job = context.Services.BackgroundJobs.Register("InfrastructureHealthMetricsTask");

            try
            {
                postgresMetricSampler =
                    new PostgresMetricSampler(new ConnectionStringSource(() =>
                        context.Services.DynamicEnvironment.AppSettings("ConnectionString")));

                postgresLogSampler =
                    new PostgresLogSampler(new ConnectionStringSource(() =>
                        context.Services.DynamicEnvironment.AppSettings("ConnectionString")));

                respMetricSampler =
                    new RespMetricSampler(() =>
                        context.Services.DynamicEnvironment.AppSettings("RespConnectionString"));

                var etcdUsername = context.Services.DynamicEnvironment.AppSettings("EtcdClientUsername");
                var etcdPassword = context.Services.DynamicEnvironment.AppSettings("EtcdClientPassword");
                etcdMetricSampler = new EtcdMetricSampler(etcdUsername, etcdPassword);
                patroniMetricSampler = new PatroniMetricSampler(etcdUsername, etcdPassword);

                var dockerMonitoringProxyUrl =
                    context.Services.DynamicEnvironment.AppSettings("DockerMonitoringProxyUrl");

                if (!string.IsNullOrWhiteSpace(dockerMonitoringProxyUrl))
                {
                    dockerProxyClient = new DockerProxyClient(new HttpClient
                        { BaseAddress = new Uri(dockerMonitoringProxyUrl), Timeout = TimeSpan.FromSeconds(10) });

                    dockerContainerMetricSampler = new DockerContainerMetricSampler(dockerProxyClient);
                    dockerHostMetricSampler = new DockerHostMetricSampler(dockerProxyClient);
                    dockerEventSampler = new DockerEventSampler(dockerProxyClient);
                }

                while (!context.Services.TaskCoordinator.CancellationToken.IsCancellationRequested)
                {
                    await PlatformHoldGate.WaitAsync("InfrastructureHealthMetricsTask",
                        context.Services.TaskCoordinator.CancellationToken).ConfigureAwait(false);

                    // codeql[cs/missed-using-statement]
                    var run = job.Start();

                    try
                    {
                        await SampleAndFlushAsync(context.Services.TaskCoordinator.CancellationToken)
                            .ConfigureAwait(false);

                        // codeql[cs/dispose-not-called-on-throw]
                        run.Dispose();

                        await Task.Delay(SampleIntervalMilliseconds, context.Services.TaskCoordinator.CancellationToken)
                            .ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        run.Failed(ex);
                        run.Dispose();

                        context.Services.Log.Error(
                            $"InfrastructureHealthMetricsStarter: An error in infrastructure health metrics sampling has been observed as {ex}.");
                    }
                    finally
                    {
                        run.Dispose();
                    }
                }
            }
            catch (OperationCanceledException ex)
            {
                context.Services.Log.Info(
                    $"Graceful Cancellation InfrastructureHealthMetricsStarter: has produced an error {ex}");
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                context.Services.Log.Error($"InfrastructureHealthMetricsStarter: has produced an error {ex}");
            }
            finally
            {
                await DisposeSamplersAsync().ConfigureAwait(false);
            }
        }

        private async Task DisposeSamplersAsync()
        {
            await TryDisposeAsync(postgresMetricSampler).ConfigureAwait(false);
            await TryDisposeAsync(postgresLogSampler).ConfigureAwait(false);
            await TryDisposeAsync(respMetricSampler).ConfigureAwait(false);
            await TryDisposeAsync(etcdMetricSampler).ConfigureAwait(false);
            await TryDisposeAsync(patroniMetricSampler).ConfigureAwait(false);
            await TryDisposeAsync(dockerProxyClient).ConfigureAwait(false);
        }

        private async Task TryDisposeAsync(object disposable)
        {
            try
            {
                switch (disposable)
                {
                    case IAsyncDisposable asyncDisposable:
                        await asyncDisposable.DisposeAsync().ConfigureAwait(false);
                        break;
                    case IDisposable syncDisposable:
                        syncDisposable.Dispose();
                        break;
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                context.Services.Log.Warn(
                    $"InfrastructureHealthMetricsStarter: A sampler could not be disposed cleanly as {ex}.");
            }
        }

        private async Task SampleAndFlushAsync(CancellationToken token)
        {
            var instance = Dns.GetHostName();
            var createdDate = DateTime.UtcNow;

            using var cycleActivity = EngineDiagnostics.ActivitySource.StartActivity();
            cycleActivity?.SetTag("jube.instance", instance);
            EngineDiagnostics.TagCurrentCodeLocation(cycleActivity);

            var etcdEndpointsTask =
                EtcdPatroniDiscovery.DiscoverEtcdEndpointsAsync(context.Services.DynamicEnvironment, token);

            Task[] groups =
            [
                RunGroupAsync((dbContext, groupToken) =>
                    FlushHttpProcessingCounterAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushQueueBalanceAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushDotNetRuntimeMetricAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync(async (dbContext, groupToken) =>
                {
                    await FlushPostgresMetricAsync(dbContext, instance, createdDate, groupToken)
                        .ConfigureAwait(false);
                    await FlushPostgresReplicationStatusAsync(dbContext, instance, createdDate, groupToken)
                        .ConfigureAwait(false);
                }, token),
                RunGroupAsync(async (dbContext, groupToken) =>
                {
                    await FlushRespMetricAsync(dbContext, instance, createdDate, groupToken).ConfigureAwait(false);
                    await FlushRespSlowOperationsAsync(dbContext, instance, createdDate, groupToken)
                        .ConfigureAwait(false);
                    await FlushRespSentinelStatusAsync(dbContext, instance, createdDate, groupToken)
                        .ConfigureAwait(false);
                }, token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushRespConnectionMultiplexerMetricAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushRespConnectionEventsAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushRespSentinelEventsAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushModelInvokeWarningsAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                        FlushCaseCreationStagePerformanceCountersAsync(dbContext, instance, createdDate, groupToken),
                    token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushBackgroundJobPerformanceCountersAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushBackgroundQueuePerformanceCountersAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushRespMessageQueuePerformanceCountersAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushDynamicSqlPerformanceCountersAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushCaseCreationWarningsAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushArchiverWarningsAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushCaptureQueueHealthAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushRespCallCountersAsync(dbContext, instance, createdDate, groupToken), token),
#pragma warning disable VSTHRD003 // etcdEndpointsTask is deliberately started once above and shared by both groups
                // ReSharper disable once VSTHRD003
                RunGroupAsync((dbContext, groupToken) =>
                    FlushEtcdMemberStatusAsync(dbContext, instance, createdDate, etcdEndpointsTask, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                        FlushPatroniMemberStatusAsync(dbContext, instance, createdDate, etcdEndpointsTask, groupToken),
                    token),
#pragma warning restore VSTHRD003
                RunGroupAsync((dbContext, groupToken) =>
                    FlushOpenTelemetryMetricsAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushPostgresLogEntryAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushDockerContainerMetricAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushDockerHostMetricAsync(dbContext, instance, createdDate, groupToken), token),
                RunGroupAsync((dbContext, groupToken) =>
                    FlushDockerEventAsync(dbContext, instance, createdDate, groupToken), token)
            ];

            await Task.WhenAll(groups).ConfigureAwait(false);
        }

        private async Task RunGroupAsync(Func<DbContext, CancellationToken, Task> group, CancellationToken token)
        {
            var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                context.Services.DynamicEnvironment.AppSettings("ConnectionString"), context.Services.Log);

            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(GroupTimeoutMilliseconds);

            try
            {
                await group(dbContext, deadline.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: A sampler group did not complete within " +
                    $"{GroupTimeoutMilliseconds}ms and was abandoned so the sampling cycle could proceed. " +
                    "This usually means a dependency (Postgres, RESP, etcd or Patroni) is slow or unreachable.");
            }
            finally
            {
                try
                {
                    await dbContext.CloseAsync().ConfigureAwait(false);
                }
                finally
                {
                    await dbContext.DisposeAsync().ConfigureAwait(false);
                }
            }
        }

        private async Task FlushHttpProcessingCounterAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("HttpProcessingCounter", instance);

            try
            {
                var model = new HttpProcessingCounter
                {
                    Instance = instance,
                    All = context.Counters.HttpCounterAllRequests,
                    Model = context.Counters.HttpCounterModel,
                    AsynchronousModel = context.Counters.HttpCounterModelAsync,
                    Error = context.Counters.HttpCounterAllError,
                    Tag = context.Counters.HttpCounterTag,
                    Sanction = context.Counters.HttpCounterSanction,
                    Callback = context.Counters.HttpCounterCallback,
                    CallbackTimeout = context.Counters.HttpCounterCallbackTimeout,
                    Exhaustive = context.Counters.HttpCounterExhaustive,
                    CreatedDate = createdDate
                };

                var repository = new HttpProcessingCounterRepository(dbContext);
                await repository.InsertAsync(model, token).ConfigureAwait(false);

                Interlocked.Exchange(ref context.Counters.HttpCounterAllRequests, 0);
                Interlocked.Exchange(ref context.Counters.HttpCounterModel, 0);
                Interlocked.Exchange(ref context.Counters.HttpCounterModelAsync, 0);
                Interlocked.Exchange(ref context.Counters.HttpCounterAllError, 0);
                Interlocked.Exchange(ref context.Counters.HttpCounterTag, 0);
                Interlocked.Exchange(ref context.Counters.HttpCounterSanction, 0);
                Interlocked.Exchange(ref context.Counters.HttpCounterCallback, 0);
                Interlocked.Exchange(ref context.Counters.HttpCounterCallbackTimeout, 0);
                Interlocked.Exchange(ref context.Counters.HttpCounterExhaustive, 0);

                scope.Rows(1);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing HTTP processing counters has been observed as {ex}.");
            }
        }

        private async Task FlushQueueBalanceAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("EntityAnalysisAsynchronousQueueBalance", instance);

            try
            {
                var modelQueues = context.Tasks.EntityAnalysisModelManager?.Context.EntityAnalysisModels;
                var owners = modelQueues?.RespMessageQueueOwners ?? [];
                var tenantOwners = modelQueues?.TenantRespMessageQueueOwners ?? [];

                var model = new EntityAnalysisAsynchronousQueueBalance
                {
                    AsynchronousInvoke = await DepthAsync(context.ConcurrentQueues.PendingEntityInvoke, owners, token)
                        .ConfigureAwait(false),
                    AsynchronousCallback =
                        context.Services.CacheService.CacheCallbackPublishSubscribe.Callbacks.Count,
                    AsynchronousCallbackTimeout = context.Services.CacheService.CacheCallbackPublishSubscribe
                        .TakeExpiredCallbackCount(),
                    CaseCreation = await DepthAsync(context.ConcurrentQueues.PendingCases, owners, token)
                        .ConfigureAwait(false),
                    Tagging = await DepthAsync(context.ConcurrentQueues.PendingTagging, tenantOwners, token)
                        .ConfigureAwait(false),
                    Notification = await DepthAsync(context.ConcurrentQueues.PendingNotifications, owners, token)
                        .ConfigureAwait(false),
                    Webhook = await DepthAsync(context.ConcurrentQueues.PendingWebhooks, owners, token)
                        .ConfigureAwait(false),
                    Process = await DepthAsync(context.ConcurrentQueues.PendingProcesses, owners, token)
                        .ConfigureAwait(false),
                    CreatedDate = createdDate,
                    Instance = instance,
                    AsynchronousImplicitAsyncOverdue = context.Services.ImplicitAsyncInvocationTracker.PendingCount
                };

                var repository = new EntityAnalysisAsynchronousQueueBalanceRepository(dbContext);
                await repository.InsertAsync(model, token).ConfigureAwait(false);
                scope.Rows(1);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing the asynchronous queue balance has been observed as {ex}.");
            }
        }

        private static async Task<int> DepthAsync<T>(RespMessageQueue<T> queue,
            IReadOnlyList<RespMessageQueueOwner> owners, CancellationToken token)
        {
            if (queue == null)
            {
                return 0;
            }

            var depths = await Task.WhenAll(owners.Select(owner => queue.CountAsync(owner, token)))
                .ConfigureAwait(false);

            return (int)Math.Min(int.MaxValue, depths.Sum());
        }

        private async Task FlushDotNetRuntimeMetricAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("DotNetRuntimeMetric", instance);

            try
            {
                var metric = DotNetRuntimeMetricSampler.Sample();
                metric.Instance = instance;
                metric.CreatedDate = createdDate;

                var repository = new DotNetRuntimeMetricRepository(dbContext);
                await repository.InsertAsync(metric, token).ConfigureAwait(false);
                scope.Rows(1);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error sampling .NET runtime metrics has been observed as {ex}.");
            }
        }

        private async Task FlushPostgresMetricAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("PostgresMetric", instance);

            try
            {
                var metric = await postgresMetricSampler.SampleAsync(token).ConfigureAwait(false);

                if (metric == null)
                {
                    scope.Skipped();

                    return;
                }

                metric.Instance = instance;
                metric.CreatedDate = createdDate;

                var repository = new PostgresMetricRepository(dbContext);
                await repository.InsertAsync(metric, token).ConfigureAwait(false);
                scope.Rows(1);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error sampling Postgres metrics has been observed as {ex}.");
            }
        }

        private async Task FlushPostgresReplicationStatusAsync(DbContext dbContext, string instance,
            DateTime createdDate, CancellationToken token)
        {
            using var scope = SamplerScope.Start("PostgresReplicationStatus", instance);

            try
            {
                var replicas = await postgresMetricSampler.SampleReplicationAsync(token).ConfigureAwait(false);

                if (replicas.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var repository = new PostgresReplicationStatusRepository(dbContext);

                foreach (var replica in replicas)
                {
                    replica.OccurredDate = createdDate;
                    replica.Instance = instance;
                    replica.CreatedDate = createdDate;
                    await repository.InsertAsync(replica, token).ConfigureAwait(false);
                }

                scope.Rows(replicas.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error sampling Postgres replication status has been observed as {ex}.");
            }
        }

        private async Task FlushPostgresLogEntryAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("PostgresLogEntry", instance);

            try
            {
                var entries = await postgresLogSampler.SampleAsync(token).ConfigureAwait(false);

                if (postgresLogSampler.LoggingCollectorOff)
                {
                    if (!postgresLogEntryLoggingCollectorWarningLogged)
                    {
                        postgresLogEntryLoggingCollectorWarningLogged = true;

                        context.Services.Log.Warn(
                            "InfrastructureHealthMetricsStarter: PostgresLogEntry capture requires " +
                            "logging_collector = on server-side; it is currently off, so this table will stay " +
                            "empty until it is enabled and Postgres is restarted. This warning is logged once.");
                    }

                    scope.Skipped();

                    return;
                }

                if (entries == null || entries.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                foreach (var entry in entries)
                {
                    entry.Instance = instance;
                    entry.CreatedDate = createdDate;
                    context.Services.LogCounterRuleCache?.CheckAndIncrement(entry.Message);
                }

                var repository = new PostgresLogEntryRepository(dbContext);
                await repository.BulkCopyAsync(entries, token).ConfigureAwait(false);
                scope.Rows(entries.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error sampling Postgres log entries has been observed as {ex}.");
            }
        }

        private async Task FlushRespMetricAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("RespMetric", instance);

            try
            {
                var metric = await respMetricSampler.SampleAsync().ConfigureAwait(false);

                if (metric == null)
                {
                    scope.Skipped();

                    return;
                }

                metric.Instance = instance;
                metric.CreatedDate = createdDate;

                var repository = new RespMetricRepository(dbContext);
                await repository.InsertAsync(metric, token).ConfigureAwait(false);
                scope.Rows(1);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error sampling RESP metrics has been observed as {ex}.");
            }
        }

        private async Task FlushRespSlowOperationsAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("RespSlowOperation", instance);

            try
            {
                var slowOperations = await respMetricSampler.SampleSlowOperationsAsync().ConfigureAwait(false);

                if (slowOperations.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var repository = new RespSlowOperationRepository(dbContext);

                foreach (var slowOperation in slowOperations)
                {
                    slowOperation.Instance = instance;
                    slowOperation.CreatedDate = createdDate;
                    context.Services.LogCounterRuleCache?.CheckAndIncrement(slowOperation.Command);
                    await repository.InsertAsync(slowOperation, token).ConfigureAwait(false);
                }

                scope.Rows(slowOperations.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error sampling RESP slow operations has been observed as {ex}.");
            }
        }

        private async Task FlushRespConnectionMultiplexerMetricAsync(DbContext dbContext, string instance,
            DateTime createdDate, CancellationToken token)
        {
            using var scope = SamplerScope.Start("RespConnectionMultiplexerMetric", instance);

            try
            {
                var multiplexer = context.Services.CacheService?.ConnectionMultiplexer;

                if (multiplexer == null)
                {
                    scope.Skipped();

                    return;
                }

                var metric = RespConnectionMultiplexerMetricSampler.Sample(multiplexer,
                    context.Services.CacheService.ConnectionDiagnostics);

                metric.Instance = instance;
                metric.CreatedDate = createdDate;

                var repository = new RespConnectionMultiplexerMetricRepository(dbContext);
                await repository.InsertAsync(metric, token).ConfigureAwait(false);
                scope.Rows(1);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error sampling the RESP connection multiplexer has been observed as {ex}.");
            }
        }

        private async Task FlushRespSentinelStatusAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("RespSentinelStatus", instance);

            try
            {
                var cacheService = context.Services.CacheService;

                if (cacheService?.SentinelMultiplexer == null)
                {
                    scope.Skipped();

                    return;
                }

                var replicationLagByEndpoint = await respMetricSampler.SampleReplicationLagAsync()
                    .ConfigureAwait(false);

                var entries = await RespSentinelStatusSampler
                    .SampleAsync(cacheService.SentinelMultiplexer, cacheService.SentinelServiceName,
                        replicationLagByEndpoint)
                    .ConfigureAwait(false);

                if (entries.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var repository = new RespSentinelStatusRepository(dbContext);

                foreach (var entry in entries)
                {
                    entry.OccurredDate = createdDate;
                    entry.Instance = instance;
                    entry.CreatedDate = createdDate;
                    await repository.InsertAsync(entry, token).ConfigureAwait(false);
                }

                scope.Rows(entries.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error sampling RESP Sentinel status has been observed as {ex}.");
            }
        }

        private async Task FlushRespSentinelEventsAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("RespSentinelEvent", instance);

            try
            {
                var drained = RespSentinelEventCapture.DrainAll();

                if (drained.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var models = drained.Select(record => new RespSentinelEvent
                {
                    OccurredDate = record.OccurredDate,
                    Channel = record.Channel,
                    Message = record.Message,
                    CreatedDate = createdDate,
                    Instance = instance
                }).ToList();

                var repository = new RespSentinelEventRepository(dbContext);
                await repository.BulkCopyAsync(models, token).ConfigureAwait(false);
                scope.Rows(models.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing captured RESP Sentinel events has been observed as {ex}.");
            }
        }

        private async Task FlushModelInvokeWarningsAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("ModelInvokeWarning", instance);

            try
            {
                var drained = ModelInvokeWarningCapture.DrainAll();

                if (drained.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var models = drained.Select(record => new ModelInvokeWarning
                {
                    OccurredDate = record.OccurredDate,
                    EntityAnalysisModelGuid = record.EntityAnalysisModelGuid,
                    EntityAnalysisModelName = record.EntityAnalysisModelName,
                    EntityAnalysisModelInstanceEntryGuid = record.EntityAnalysisModelInstanceEntryGuid,
                    Message = record.Message,
                    ElapsedMicroseconds = record.ElapsedMicroseconds,
                    SinceLastEntryMicroseconds = record.SinceLastEntryMicroseconds,
                    ThreadId = record.ThreadId,
                    CreatedDate = createdDate,
                    Instance = instance
                }).ToList();

                var repository = new ModelInvokeWarningRepository(dbContext);
                await repository.BulkCopyAsync(models, token).ConfigureAwait(false);
                scope.Rows(models.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing captured model invoke warnings has been observed as {ex}.");
            }
        }

        private async Task FlushCaseCreationStagePerformanceCountersAsync(DbContext dbContext, string instance,
            DateTime createdDate, CancellationToken token)
        {
            using var scope = SamplerScope.Start("CaseCreationStagePerformanceCounter", instance);

            try
            {
                var stageNames = CaseCreationStagePerformanceCounters.Instance.Stages.Keys.ToList();

                if (stageNames.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var models = new List<CaseCreationStagePerformanceCounter>();

                foreach (var stageName in stageNames)
                {
                    if (!CaseCreationStagePerformanceCounters.Instance.Stages.TryGetValue(stageName,
                            out var accumulator))
                    {
                        continue;
                    }

                    var totalMicroseconds = Interlocked.Exchange(ref accumulator.TotalMicroseconds, 0);
                    var minMicroseconds = Interlocked.Exchange(ref accumulator.MinMicroseconds, long.MaxValue);
                    var maxMicroseconds = Interlocked.Exchange(ref accumulator.MaxMicroseconds, long.MinValue);
                    var invokeCount = Interlocked.Exchange(ref accumulator.InvokeCount, 0);

                    if (invokeCount == 0)
                    {
                        continue;
                    }

                    models.Add(new CaseCreationStagePerformanceCounter
                    {
                        StageId = (int)Enum.Parse<CaseCreationStage>(stageName),
                        TotalMicroseconds = totalMicroseconds,
                        MinMicroseconds = minMicroseconds,
                        MaxMicroseconds = maxMicroseconds,
                        InvokeCount = invokeCount,
                        CreatedDate = createdDate,
                        Instance = instance
                    });
                }

                if (models.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var repository = new CaseCreationStagePerformanceCounterRepository(dbContext);
                await repository.BulkCopyAsync(models, token).ConfigureAwait(false);
                scope.Rows(models.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing case creation stage performance counters has been observed as {ex}.");
            }
        }

        private async Task FlushBackgroundJobPerformanceCountersAsync(DbContext dbContext, string instance,
            DateTime createdDate, CancellationToken token)
        {
            using var scope = SamplerScope.Start("BackgroundJobPerformanceCounter", instance);

            try
            {
                var rows = await JobAndSqlCounterFlush.FlushBackgroundJobsAsync(dbContext, instance, createdDate,
                    context.Services.Log, context.Services.BackgroundJobs, token).ConfigureAwait(false);

                if (rows == 0)
                {
                    scope.Skipped();

                    return;
                }

                scope.Rows(rows);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing background job performance counters has been observed as {ex}.");
            }
        }

        private async Task FlushBackgroundQueuePerformanceCountersAsync(DbContext dbContext, string instance,
            DateTime createdDate, CancellationToken token)
        {
            using var scope = SamplerScope.Start("BackgroundQueuePerformanceCounter", instance);

            try
            {
                var rows = await BackgroundQueueFlush.FlushAsync(dbContext, instance, createdDate, context.Services.Log,
                    context.Services.RabbitMqConnection, context.Services.BackgroundJobs.Queues,
                    BackgroundQueueFlush.ParseDepthWarnThreshold(
                        context.Services.DynamicEnvironment.AppSettings("BackgroundQueueDepthWarnThreshold")),
                    token).ConfigureAwait(false);

                if (rows == 0)
                {
                    scope.Skipped();

                    return;
                }

                scope.Rows(rows);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing background queue performance counters has been observed as {ex}.");
            }
        }

        private async Task FlushRespMessageQueuePerformanceCountersAsync(DbContext dbContext, string instance,
            DateTime createdDate, CancellationToken token)
        {
            using var scope = SamplerScope.Start("RespMessageQueuePerformanceCounter", instance);

            try
            {
                var connection = context.Services.RespMessageQueueConnection;

                if (connection == null)
                {
                    scope.Skipped();

                    return;
                }

                var rows = await RespMessageQueueFlush.FlushAsync(dbContext, instance, createdDate, connection,
                    context.Tasks.EntityAnalysisModelManager?.Context.EntityAnalysisModels.QueueOwners ?? [],
                    token).ConfigureAwait(false);

                if (rows == 0)
                {
                    scope.Skipped();

                    return;
                }

                scope.Rows(rows);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing message queue performance counters has been observed as {ex}.");
            }
        }

        private async Task FlushDynamicSqlPerformanceCountersAsync(DbContext dbContext, string instance,
            DateTime createdDate, CancellationToken token)
        {
            using var scope = SamplerScope.Start("DynamicSqlPerformanceCounter", instance);

            try
            {
                var rows = await JobAndSqlCounterFlush.FlushDynamicSqlAsync(dbContext, instance, createdDate, token)
                    .ConfigureAwait(false);

                if (rows == 0)
                {
                    scope.Skipped();

                    return;
                }

                scope.Rows(rows);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing dynamic SQL performance counters has been observed as {ex}.");
            }
        }

        private async Task FlushCaseCreationWarningsAsync(DbContext dbContext, string instance,
            DateTime createdDate, CancellationToken token)
        {
            using var scope = SamplerScope.Start("CaseCreationWarning", instance);

            try
            {
                var drained = CaseCreationWarningCapture.DrainAll();

                if (drained.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var models = drained.Select(record => new CaseCreationWarning
                {
                    OccurredDate = record.OccurredDate,
                    TenantRegistryId = record.TenantRegistryId,
                    EntityAnalysisModelInstanceEntryGuid = record.EntityAnalysisModelInstanceEntryGuid,
                    CaseWorkflowGuid = record.CaseWorkflowGuid,
                    CaseKey = record.CaseKey,
                    CaseKeyValue = record.CaseKeyValue,
                    StageId = (int)record.StageId,
                    Destination = record.Destination,
                    DurationMicroseconds = record.DurationMicroseconds,
                    CreatedDate = createdDate,
                    Instance = instance
                }).ToList();

                var repository = new CaseCreationWarningRepository(dbContext);
                await repository.BulkCopyAsync(models, token).ConfigureAwait(false);
                scope.Rows(models.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing captured case creation warnings has been observed as {ex}.");
            }
        }

        private async Task FlushArchiverWarningsAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("ArchiverWarning", instance);

            try
            {
                var drained = ArchiverWarningCapture.DrainAll();

                if (drained.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var models = drained.Select(record => new ArchiverWarning
                {
                    OccurredDate = record.OccurredDate,
                    EntityAnalysisModelGuid = record.EntityAnalysisModelGuid,
                    EntityAnalysisModelName = record.EntityAnalysisModelName,
                    EntityAnalysisModelInstanceEntryGuid = record.EntityAnalysisModelInstanceEntryGuid,
                    StageId = (int)record.StageId,
                    DurationMicroseconds = record.DurationMicroseconds,
                    CreatedDate = createdDate,
                    Instance = instance
                }).ToList();

                var repository = new ArchiverWarningRepository(dbContext);
                await repository.BulkCopyAsync(models, token).ConfigureAwait(false);
                scope.Rows(models.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing captured archiver warnings has been observed as {ex}.");
            }
        }

        private async Task FlushCaptureQueueHealthAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("CaptureQueueHealth", instance);

            var modelInvokeWarningDropped = ModelInvokeWarningCapture.TakeDroppedCount();
            var caseCreationWarningDropped = CaseCreationWarningCapture.TakeDroppedCount();
            var archiverWarningDropped = ArchiverWarningCapture.TakeDroppedCount();
            var respSentinelEventDropped = RespSentinelEventCapture.TakeDroppedCount();
            var respConnectionEventDropped = RespConnectionEventCapture.TakeDroppedCount();
            var openTelemetryMetricDropped = OpenTelemetryMetricCapture.TakeDroppedNewSeriesCount();
            var respOrchestratorEventDropped = RespOrchestratorEventCapture.TakeDroppedCount();

            try
            {
                var models = new List<CaptureQueueHealth>
                {
                    new()
                    {
                        QueueId = (int)CaptureQueueType.ModelInvokeWarning,
                        QueueDepth = ModelInvokeWarningCapture.QueueDepth,
                        DroppedCount = modelInvokeWarningDropped,
                        CreatedDate = createdDate,
                        Instance = instance
                    },
                    new()
                    {
                        QueueId = (int)CaptureQueueType.CaseCreationWarning,
                        QueueDepth = CaseCreationWarningCapture.QueueDepth,
                        DroppedCount = caseCreationWarningDropped,
                        CreatedDate = createdDate,
                        Instance = instance
                    },
                    new()
                    {
                        QueueId = (int)CaptureQueueType.ArchiverWarning,
                        QueueDepth = ArchiverWarningCapture.QueueDepth,
                        DroppedCount = archiverWarningDropped,
                        CreatedDate = createdDate,
                        Instance = instance
                    },
                    new()
                    {
                        QueueId = (int)CaptureQueueType.RespSentinelEvent,
                        QueueDepth = RespSentinelEventCapture.QueueDepth,
                        DroppedCount = respSentinelEventDropped,
                        CreatedDate = createdDate,
                        Instance = instance
                    },
                    new()
                    {
                        QueueId = (int)CaptureQueueType.RespConnectionEvent,
                        QueueDepth = RespConnectionEventCapture.QueueDepth,
                        DroppedCount = respConnectionEventDropped,
                        CreatedDate = createdDate,
                        Instance = instance
                    },
                    new()
                    {
                        QueueId = (int)CaptureQueueType.OpenTelemetryMetric,
                        QueueDepth = OpenTelemetryMetricCapture.QueueDepth,
                        DroppedCount = openTelemetryMetricDropped,
                        CreatedDate = createdDate,
                        Instance = instance
                    },
                    new()
                    {
                        QueueId = (int)CaptureQueueType.RespOrchestratorEvent,
                        QueueDepth = RespOrchestratorEventCapture.QueueDepth,
                        DroppedCount = respOrchestratorEventDropped,
                        CreatedDate = createdDate,
                        Instance = instance
                    }
                };

                var repository = new CaptureQueueHealthRepository(dbContext);
                await repository.BulkCopyAsync(models, token).ConfigureAwait(false);
                scope.Rows(models.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                ModelInvokeWarningCapture.AddDroppedCount(modelInvokeWarningDropped);
                CaseCreationWarningCapture.AddDroppedCount(caseCreationWarningDropped);
                ArchiverWarningCapture.AddDroppedCount(archiverWarningDropped);
                RespSentinelEventCapture.AddDroppedCount(respSentinelEventDropped);
                RespConnectionEventCapture.AddDroppedCount(respConnectionEventDropped);
                OpenTelemetryMetricCapture.AddDroppedNewSeriesCount(openTelemetryMetricDropped);
                RespOrchestratorEventCapture.AddDroppedCount(respOrchestratorEventDropped);

                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing capture queue health has been observed as {ex}.");
            }
        }

        private async Task FlushRespConnectionEventsAsync(DbContext dbContext, string instance,
            DateTime createdDate, CancellationToken token)
        {
            using var scope = SamplerScope.Start("RespConnectionEvent", instance);

            try
            {
                var drained = RespConnectionEventCapture.DrainAll();

                if (drained.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var models = drained.Select(record => new RespConnectionEvent
                {
                    OccurredDate = record.OccurredDate,
                    EventTypeId = (int)record.EventType,
                    EndPoint = record.EndPoint,
                    ConnectionTypeId = (int?)record.ConnectionType,
                    FailureTypeId = (int?)record.FailureType,
                    Origin = record.Origin,
                    Message = record.Message,
                    Exception = record.Exception,
                    CreatedDate = createdDate,
                    Instance = instance,
                    RetryCount = record.RetryCount,
                    BackoffMilliseconds = record.BackoffMilliseconds,
                    TransactionsImpacted = record.TransactionsImpacted
                }).ToList();

                var repository = new RespConnectionEventRepository(dbContext);
                await repository.BulkCopyAsync(models, token).ConfigureAwait(false);
                scope.Rows(models.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing captured RESP connection events has been observed as {ex}.");
            }
        }

        private async Task FlushRespCallCountersAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("RespCallCounter", instance);

            try
            {
                var snapshot = CacheCallCounters.TakeSnapshot();

                if (snapshot.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var models = snapshot.Select(entry => new RespCallCounter
                {
                    Call = entry.Call,
                    Count = entry.Count,
                    TotalMicroseconds = entry.TotalMicroseconds,
                    MinMicroseconds = entry.MinMicroseconds,
                    MaxMicroseconds = entry.MaxMicroseconds,
                    CreatedDate = createdDate,
                    Instance = instance
                }).ToList();

                var repository = new RespCallCounterRepository(dbContext);
                await repository.BulkCopyAsync(models, token).ConfigureAwait(false);
                scope.Rows(models.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing RESP call counters has been observed as {ex}.");
            }
        }

        private async Task FlushEtcdMemberStatusAsync(DbContext dbContext, string instance, DateTime createdDate,
            Task<List<string>> etcdEndpointsTask, CancellationToken token)
        {
            using var scope = SamplerScope.Start("EtcdMemberStatus", instance);

            try
            {
#pragma warning disable VSTHRD003 // shared task, started once in SampleAndFlushAsync -- see comment there
                var endpoints = await etcdEndpointsTask.ConfigureAwait(false);
#pragma warning restore VSTHRD003

                if (endpoints.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var statusRepository = new EtcdMemberStatusRepository(dbContext);
                var eventRepository = new EtcdClusterEventRepository(dbContext);
                var rows = 0;

                foreach (var endpoint in endpoints)
                {
                    var (status, events) = await etcdMetricSampler.SampleAsync(endpoint, token)
                        .ConfigureAwait(false);

                    if (status != null)
                    {
                        status.OccurredDate = createdDate;
                        status.CreatedDate = createdDate;
                        status.Instance = instance;
                        await statusRepository.InsertAsync(status, token).ConfigureAwait(false);
                        rows++;
                    }

                    foreach (var clusterEvent in events)
                    {
                        clusterEvent.OccurredDate = createdDate;
                        clusterEvent.CreatedDate = createdDate;
                        clusterEvent.Instance = instance;

                        context.Services.LogCounterRuleCache?.CheckAndIncrement(
                            $"{(EtcdClusterEventType)clusterEvent.EventTypeId.GetValueOrDefault()} {clusterEvent.PreviousValue} -> {clusterEvent.NewValue}");

                        await eventRepository.InsertAsync(clusterEvent, token).ConfigureAwait(false);
                        rows++;
                    }
                }

                scope.Rows(rows);

                if (rows == 0)
                {
                    scope.Tag("jube.etcd.last.error", etcdMetricSampler.LastError ?? string.Empty);

                    context.Services.Log.Error(
                        "InfrastructureHealthMetricsStarter: No etcd member status could be sampled from any of " +
                        $"the {endpoints.Count} discovered endpoints. " +
                        $"{etcdMetricSampler.LastError ?? "No endpoint returned a usable response."} " +
                        "Where etcd requires client authentication, check EtcdClientUsername and EtcdClientPassword " +
                        "are both set on this service.");
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error sampling etcd member status has been observed as {ex}.");
            }
        }

        private async Task FlushPatroniMemberStatusAsync(DbContext dbContext, string instance, DateTime createdDate,
            Task<List<string>> etcdEndpointsTask, CancellationToken token)
        {
            using var scope = SamplerScope.Start("PatroniMemberStatus", instance);

            try
            {
                var endpoints = await EtcdPatroniDiscovery
                    .DiscoverPatroniEndpointsAsync(context.Services.DynamicEnvironment, token)
                    .ConfigureAwait(false);

                if (endpoints.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var (statuses, events) = await patroniMetricSampler.SampleAsync(endpoints, token)
                    .ConfigureAwait(false);

                var eventRepository = new PatroniClusterEventRepository(dbContext);
                var rows = 0;

                if (statuses.Count > 0)
                {
                    var statusRepository = new PatroniMemberStatusRepository(dbContext);

                    foreach (var status in statuses)
                    {
                        status.OccurredDate = createdDate;
                        status.CreatedDate = createdDate;
                        status.Instance = instance;
                        await statusRepository.InsertAsync(status, token).ConfigureAwait(false);
                        rows++;
                    }
                }

                foreach (var clusterEvent in events)
                {
                    clusterEvent.OccurredDate = createdDate;
                    clusterEvent.CreatedDate = createdDate;
                    clusterEvent.Instance = instance;

                    context.Services.LogCounterRuleCache?.CheckAndIncrement(
                        $"{(PatroniClusterEventType)clusterEvent.EventTypeId.GetValueOrDefault()} {clusterEvent.Reason} {clusterEvent.PreviousValue} -> {clusterEvent.NewValue}");

                    await eventRepository.InsertAsync(clusterEvent, token).ConfigureAwait(false);
                    rows++;
                }

                var scopeName = statuses.Select(s => s.Scope).FirstOrDefault(s => s != null);

                if (scopeName != null)
                {
#pragma warning disable VSTHRD003 // shared task, started once in SampleAndFlushAsync -- see comment there
                    var etcdEndpoints = await etcdEndpointsTask.ConfigureAwait(false);
#pragma warning restore VSTHRD003
                    var dcsNamespace = context.Services.DynamicEnvironment.AppSettings("PatroniDcsNamespace");

                    var historyEvents = await patroniMetricSampler
                        .SampleHistoryEventsAsync(etcdEndpoints, scopeName, dcsNamespace, token)
                        .ConfigureAwait(false);

                    foreach (var historyEvent in historyEvents)
                    {
                        historyEvent.OccurredDate ??= createdDate;
                        historyEvent.CreatedDate = createdDate;
                        historyEvent.Instance = instance;

                        context.Services.LogCounterRuleCache?.CheckAndIncrement(
                            $"{(PatroniClusterEventType)historyEvent.EventTypeId.GetValueOrDefault()} {historyEvent.Reason} {historyEvent.PreviousValue} -> {historyEvent.NewValue}");

                        await eventRepository.InsertAsync(historyEvent, token).ConfigureAwait(false);
                        rows++;
                    }

                    if (patroniMetricSampler.LastError != null)
                    {
                        scope.Tag("jube.etcd.last.error", patroniMetricSampler.LastError);

                        context.Services.Log.Error(
                            "InfrastructureHealthMetricsStarter: Patroni's DCS history could not be read from etcd. " +
                            $"{patroniMetricSampler.LastError} Where etcd requires client authentication, check " +
                            "EtcdClientUsername and EtcdClientPassword are both set on this service.");
                    }
                }

                if (rows == 0)
                {
                    scope.Skipped();
                }
                else
                {
                    scope.Rows(rows);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error sampling Patroni member status has been observed as {ex}.");
            }
        }

        private async Task FlushOpenTelemetryMetricsAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("OpenTelemetryMetric", instance);

            try
            {
                scope.Tag("jube.otel_capture.sampled_out_count", OpenTelemetryMetricCapture.SampledOutCount);

                var aggregations = OpenTelemetryMetricCapture.DrainAll();

                if (aggregations.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var models = aggregations.Select(aggregation => new OpenTelemetryMetric
                {
                    OccurredDate = createdDate,
                    MetricName = aggregation.InstrumentName,
                    InstrumentType = aggregation.InstrumentType,
                    Tags = aggregation.Tags,
                    Count = aggregation.Count,
                    Sum = aggregation.Sum,
                    Min = aggregation.Min,
                    Max = aggregation.Max,
                    CreatedDate = createdDate,
                    Instance = instance
                }).ToList();

                var repository = new OpenTelemetryMetricRepository(dbContext);
                await repository.BulkCopyAsync(models, token).ConfigureAwait(false);
                scope.Rows(models.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error flushing captured OpenTelemetry metrics has been observed as {ex}.");
            }
        }

        private async Task FlushDockerContainerMetricAsync(DbContext dbContext, string instance,
            DateTime createdDate, CancellationToken token)
        {
            using var scope = SamplerScope.Start("DockerContainerMetric", instance);

            if (dockerContainerMetricSampler == null)
            {
                scope.Skipped();

                return;
            }

            try
            {
                var metrics = await dockerContainerMetricSampler.SampleAsync(token).ConfigureAwait(false);

                if (metrics.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                var repository = new DockerContainerMetricRepository(dbContext);

                foreach (var metric in metrics)
                {
                    metric.OccurredDate = createdDate;
                    metric.CreatedDate = createdDate;
                    metric.Instance = instance;
                    await repository.InsertAsync(metric, token).ConfigureAwait(false);
                }

                scope.Rows(metrics.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error sampling Docker container metrics has been observed as {ex}.");
            }
        }

        private async Task FlushDockerHostMetricAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("DockerHostMetric", instance);

            if (dockerHostMetricSampler == null)
            {
                scope.Skipped();

                return;
            }

            try
            {
                var metric = await dockerHostMetricSampler.SampleAsync(token).ConfigureAwait(false);

                if (metric == null)
                {
                    scope.Skipped();

                    return;
                }

                metric.CreatedDate = createdDate;
                metric.Instance = instance;

                var repository = new DockerHostMetricRepository(dbContext);
                await repository.InsertAsync(metric, token).ConfigureAwait(false);
                scope.Rows(1);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error sampling Docker host metrics has been observed as {ex}.");
            }
        }

        private async Task FlushDockerEventAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start("DockerEvent", instance);

            if (dockerEventSampler == null)
            {
                scope.Skipped();

                return;
            }

            try
            {
                var events = await dockerEventSampler.SampleAsync(token).ConfigureAwait(false);

                if (events.Count == 0)
                {
                    scope.Skipped();

                    return;
                }

                foreach (var dockerEvent in events)
                {
                    dockerEvent.CreatedDate = createdDate;
                    dockerEvent.Instance = instance;
                }

                var repository = new DockerEventRepository(dbContext);
                await repository.BulkCopyAsync(events, token).ConfigureAwait(false);
                scope.Rows(events.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsStarter: An error sampling Docker events has been observed as {ex}.");
            }
        }
    }
}