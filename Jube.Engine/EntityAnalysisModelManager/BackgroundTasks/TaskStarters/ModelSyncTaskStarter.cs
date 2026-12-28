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
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Query.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Helpers;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Utilities;
using Jube.Engine.ModelSynchronisation;
using Jube.Engine.ModelSynchronisation.Models;
using Jube.BackgroundJobs.PlatformHold;
using RabbitMQ.Client;

namespace Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters
{
    public class ModelSyncTaskStarter
    {
        private readonly Context.Context context;
        private readonly IModel rabbitMqChannel;

        public ModelSyncTaskStarter(Context.Context context)
        {
            this.context = context;

            if (context.Services.RabbitMqConnection == null)
            {
                return;
            }

            rabbitMqChannel = context.Services.RabbitMqConnection.CreateModel();
            rabbitMqChannel.QueueDeclare("jubeNotifications", false, false, false, null);
            rabbitMqChannel.QueueDeclare("jubeWebhooks", false, false, false, null);
            rabbitMqChannel.QueueDeclare("jubeProcesses", false, false, false, null);
            rabbitMqChannel.ExchangeDeclare("jubeActivations", ExchangeType.Fanout);
            rabbitMqChannel.ExchangeDeclare("jubeOutbound", ExchangeType.Fanout);
        }

        public async Task StartAsync()
        {
            var job = context.Services.BackgroundJobs.Register("ModelSyncTask");

            try
            {
                var startupTenantRegistrySchedule = true;
                var lastSynchronisedWatermarks = new Dictionary<int, EntityAnalysisModelSyncWatermark>();

                while (!context.Services.TaskCoordinator.CancellationToken.IsCancellationRequested)
                {
                    await PlatformHoldGate.WaitAsync("ModelSyncTask:Loop",
                            context.Services.TaskCoordinator.CancellationToken)
                        .ConfigureAwait(false);

                    if (context.Services.Log.IsDebugEnabled)
                    {
                        context.Services.Log.Debug("Entity Model Sync: Making a connection to the Database database.");
                    }

                    // codeql[cs/missed-using-statement]
                    var run = job.Start();

                    try
                    {
                        var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                            context.Services.DynamicEnvironment.AppSettings("ConnectionString"), context.Services.Log);

                        int? synchronisingTenantRegistryId = null;

                        try
                        {
                            var binaryPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                            var frameworkPath = Path.GetDirectoryName(typeof(object).Assembly.Location);

                            if (context.Services.Log.IsDebugEnabled)
                            {
                                context.Services.Log.Debug("Entity Model Sync: Connected to the Database database.");
                            }

                            var scheduledModels = await TenantRegistryScheduleHelpers
                                .GetScheduledAsync(context.Services.Log, dbContext,
                                    context.Services.TaskCoordinator.CancellationToken).ConfigureAwait(false);

                            foreach (var scheduledModel in scheduledModels)
                            {
                                context.Services.TaskCoordinator.CancellationToken.ThrowIfCancellationRequested();

                                await PlatformHoldGate.WaitWithinRunAsync("ModelSyncTask:Tenant",
                                        context.Services.TaskCoordinator.CancellationToken)
                                    .ConfigureAwait(false);

                                var entityAnalysisModelContext = new EntityAnalysisModel.Context.Context
                                {
                                    JsonSerializationHelper = context.JsonSerializationHelper,
                                    Services =
                                    {
                                        CancellationToken = context.Services.TaskCoordinator.CancellationToken,
                                        Log = context.Services.Log,
                                        DbContext = dbContext,
                                        DynamicEnvironment = context.Services.DynamicEnvironment,
                                        RabbitMqChannel = rabbitMqChannel,
                                        CacheService = context.Services.CacheService,
                                        Svirfd = context.Services.Svirfd,
                                        ImplicitAsyncInvocationTracker = context.Services.ImplicitAsyncInvocationTracker
                                    },
                                    Paths =
                                    {
                                        BinaryPath = binaryPath,
                                        FrameworkPath = frameworkPath
                                    },
                                    EntityAnalysisModels =
                                    {
                                        EntityAnalysisModelInlineScripts = context.EntityAnalysisModels.InlineScripts,
                                        ActiveEntityAnalysisModels =
                                            context.EntityAnalysisModels.ActiveEntityAnalysisModels,
                                        EntityAnalysisInstanceGuid =
                                            context.EntityAnalysisModels.EntityAnalysisInstanceGuid,
                                        SanctionsEntries = context.Caching.SanctionsEntries,
                                        SanctionsStopTokens = context.Caching.SanctionsStopTokens,
                                        GraphRecall = context.Caching.GraphRecall
                                    },
                                    Caching =
                                    {
                                        HashCacheAssembly = context.Caching.HashCacheAssembly,
                                        HashCacheAssemblyMetadata = context.Caching.HashCacheAssemblyMetadata
                                    },
                                    ConcurrentQueues =
                                    {
                                        PersistToDatabaseAsync = context.ConcurrentQueues.PersistToDatabaseAsync,
                                        PersistToActivationWatcherAsync =
                                            context.ConcurrentQueues.PersistToActivationWatcher,
                                        PendingTagging = context.ConcurrentQueues.PendingTagging,
                                        PendingNotifications = context.ConcurrentQueues.PendingNotifications,
                                        PendingWebhooks = context.ConcurrentQueues.PendingWebhooks,
                                        PendingProcesses = context.ConcurrentQueues.PendingProcesses,
                                        Callbacks = context.ConcurrentQueues.Callbacks,
                                        PendingEntityInvoke = context.ConcurrentQueues.PendingEntityInvoke
                                    }
                                };

                                var watermark = await SyncWatermarkHelpers.GetAsync(context.Services.Log, dbContext,
                                    scheduledModel.TenantRegistryId,
                                    context.Services.TaskCoordinator.CancellationToken).ConfigureAwait(false);

                                lastSynchronisedWatermarks.TryGetValue(scheduledModel.TenantRegistryId,
                                    out var lastSynchronisedWatermark);

                                var wholeTenantRequired = startupTenantRegistrySchedule
                                                          || SyncWatermarkDecision
                                                              .RequiresSynchronisation(
                                                                  lastSynchronisedWatermark, watermark,
                                                                  DateTime.UtcNow);

                                if (scheduledModel.SynchronisationPending || wholeTenantRequired)
                                {
                                    synchronisingTenantRegistryId = scheduledModel.TenantRegistryId;

                                    ModelSynchronisationSignal.Notify(scheduledModel.TenantRegistryId,
                                        ModelSynchronisationPhase.Started);

                                    entityAnalysisModelContext.EntityAnalysisModels.SynchronisationScope =
                                        wholeTenantRequired || scheduledModel.EntityAnalysisModelIds == null
                                            ? null
                                            : [.. scheduledModel.EntityAnalysisModelIds];

                                    context.Services.TaskCoordinator.CancellationToken.ThrowIfCancellationRequested();

                                    await PlatformHoldGate.WaitWithinRunAsync("ModelSyncTask:Pass",
                                            context.Services.TaskCoordinator.CancellationToken)
                                        .ConfigureAwait(false);

                                    await entityAnalysisModelContext.SyncEntityAnalysisInlineScriptAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.ConfigureTokenParserForSecurityAsync()
                                        .ConfigureAwait(false);

                                    await entityAnalysisModelContext
                                        .SyncEntityAnalysisModelsAsync(scheduledModel.TenantRegistryId)
                                        .ConfigureAwait(false);

                                    if (entityAnalysisModelContext.EntityAnalysisModels.QueueOwners is { } queueOwners)
                                    {
                                        context.EntityAnalysisModels.QueueOwners = queueOwners;
                                    }

                                    await entityAnalysisModelContext.SyncEntityAnalysisModelListsAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelDictionariesAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelRequestXPathAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelGraphRecallAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelSvirfdAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelInlineScriptsAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelInlineFunctionsAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelParseIndexCacheAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelGatewayRulesAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelSanctionsAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelAbstractionRulesAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext
                                        .SyncEntityAnalysisModelAbstractionCalculationsAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelTtlCountersAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelHttpAdaptationAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncExhaustiveSearchInstancesAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncAskJoobyAnalyticsInstancesAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext
                                        .SyncEntityAnalysisModelResponseElevationRangesAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelActivationRulesAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelTagsAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncOverridesAsync().ConfigureAwait(false);
                                    await entityAnalysisModelContext
                                        .SyncEntityAnalysisModelApiUsersAsync(scheduledModel.TenantRegistryId)
                                        .ConfigureAwait(false);

                                    entityAnalysisModelContext.Snapshots.Publish();

                                    await PlatformHoldGate.WaitWithinRunAsync("ModelSyncTask:Published",
                                            context.Services.TaskCoordinator.CancellationToken)
                                        .ConfigureAwait(false);

                                    await entityAnalysisModelContext.StartupModelAsync().ConfigureAwait(false);

                                    await entityAnalysisModelContext.ConfirmSyncAsync(scheduledModel.TenantRegistryId,
                                            scheduledModel.ObservedDate)
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext
                                        .PersistEngineSnapshotAsync(scheduledModel.TenantRegistryId)
                                        .ConfigureAwait(false);

                                    synchronisingTenantRegistryId = null;

                                    ModelSynchronisationSignal.Notify(scheduledModel.TenantRegistryId,
                                        ModelSynchronisationPhase.Finished);

                                    if (entityAnalysisModelContext.EntityAnalysisModels.SynchronisationScope == null)
                                    {
                                        lastSynchronisedWatermarks[scheduledModel.TenantRegistryId] = watermark;
                                    }

                                    context.EntityAnalysisModels.EntityModelsHasLoadedForStartup = true;
                                }
                                else
                                {
                                    await entityAnalysisModelContext.ConfigureTokenParserForSecurityAsync()
                                        .ConfigureAwait(false);

                                    await entityAnalysisModelContext.SyncExhaustiveSearchInstancesAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncAskJoobyAnalyticsInstancesAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelListsAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncEntityAnalysisModelDictionariesAsync()
                                        .ConfigureAwait(false);
                                    await entityAnalysisModelContext.SyncOverridesAsync().ConfigureAwait(false);
                                    await entityAnalysisModelContext
                                        .SyncEntityAnalysisModelApiUsersAsync(scheduledModel.TenantRegistryId)
                                        .ConfigureAwait(false);

                                    entityAnalysisModelContext.Snapshots.Publish();

                                    await PlatformHoldGate.WaitWithinRunAsync("ModelSyncTask:Published",
                                            context.Services.TaskCoordinator.CancellationToken)
                                        .ConfigureAwait(false);
                                }

                                await PlatformHoldGate.WaitWithinRunAsync("ModelSyncTask:Counters",
                                        context.Services.TaskCoordinator.CancellationToken)
                                    .ConfigureAwait(false);

                                await entityAnalysisModelContext.StoreRuleCounterValuesAsync().ConfigureAwait(false);

                                await PlatformHoldGate.WaitWithinRunAsync("ModelSyncTask:Heartbeat",
                                        context.Services.TaskCoordinator.CancellationToken)
                                    .ConfigureAwait(false);

                                await entityAnalysisModelContext
                                    .HeartbeatThisModelAsync(scheduledModel.TenantRegistryId).ConfigureAwait(false);

                                run.Items(1);
                            }

                            if (run.ItemCount == 0)
                            {
                                run.Skipped();
                            }

                            // codeql[cs/dispose-not-called-on-throw]
                            run.Dispose();

                            if (context.Services.Log.IsDebugEnabled)
                            {
                                context.Services.Log.Debug("Entity Start: Closing the database connection. Waiting.");
                            }

                            if (startupTenantRegistrySchedule)
                            {
                                startupTenantRegistrySchedule = false;
                            }
                        }
                        catch (OperationCanceledException)
                        {
                            throw;
                        }
                        catch (Exception ex) when (ex is not OutOfMemoryException)
                        {
                            run.Failed(ex);
                            run.Dispose();

                            if (synchronisingTenantRegistryId.HasValue)
                            {
                                ModelSynchronisationSignal.Notify(synchronisingTenantRegistryId.Value,
                                    ModelSynchronisationPhase.Failed);
                            }

                            context.Services.Log.Error($"ModelSyncAsync: Has produced an error {ex} waiting.");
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

                        await PlatformHoldGate.WaitAsync("ModelSyncTask:Idle",
                                context.Services.TaskCoordinator.CancellationToken)
                            .ConfigureAwait(false);

                        await Task.Delay(
                            int.Parse(context.Services.DynamicEnvironment.AppSettings("ModelSynchronisationWait")),
                            context.Services.TaskCoordinator.CancellationToken).ConfigureAwait(false);
                    }
                    finally
                    {
                        run.Dispose();
                    }
                }
            }
            catch (OperationCanceledException ex)
            {
                context.Services.Log.Info($"Graceful Cancellation ModelSyncAsync: has produced an error {ex}");

                if (!PlatformHoldShutdown.SkipsStoreWork("ModelSyncTask", context.Services.Log.Info))
                {
                    await EngineNodeRetirement.RetireAsync(
                        context.Services.DynamicEnvironment.AppSettings("ConnectionString"), context.Services.Log,
                        Dns.GetHostName()).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                context.Services.Log.Error($"ModelSyncAsync: has produced an error {ex}");
            }
        }
    }
}