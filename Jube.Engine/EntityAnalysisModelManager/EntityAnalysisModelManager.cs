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
using System.Threading.Tasks;
using Jube.Engine.BackgroundTasks.Context;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Data.Poco;
using Jube.Engine.BackgroundTasks.TaskStarters.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.Graph.Models;

namespace Jube.Engine.EntityAnalysisModelManager
{
    public class EntityAnalysisModelManager
    {
        public EntityAnalysisModelManager(Context context)
        {
            Context = new BackgroundTasks.Context.Context
            {
                JsonSerializationHelper = context.JsonSerializationHelper,
                Services =
                {
                    Log = context.Services.Log,
                    DynamicEnvironment = context.Services.DynamicEnvironment,
                    RabbitMqConnection = context.Services.RabbitMqConnection,
                    CacheService = context.Services.CacheService,
                    Svirfd = context.Services.Svirfd,
                    TaskCoordinator = context.Services.TaskCoordinator,
                    RespMessageQueueConnection = context.Services.RespMessageQueueConnection,
                    ImplicitAsyncInvocationTracker = context.Services.ImplicitAsyncInvocationTracker
                },
                Caching =
                {
                    HashCacheAssembly = context.Services.HashCacheAssembly,
                    HashCacheAssemblyMetadata = context.Services.HashCacheAssemblyMetadata,
                    SanctionsEntries = context.Sanctions.SanctionsEntries,
                    SanctionsStopTokens = context.Sanctions.SanctionsStopTokens,
                    GraphRecall = context.GraphRecall
                },
                EntityAnalysisModels =
                {
                    EntityAnalysisInstanceGuid = Guid.NewGuid()
                }
            };

            var connection = context.Services.RespMessageQueueConnection;

            Context.ConcurrentQueues.PersistToDatabaseAsync =
                new RespMessageQueue<EntityAnalysisModelInstanceEntryPayload>(RespMessageQueueName.Archive,
                    connection, () => Context.EntityAnalysisModels.RespMessageQueueOwners);

            Context.ConcurrentQueues.PendingCases = new RespMessageQueue<CreateCase>(RespMessageQueueName.Case,
                connection, () => Context.EntityAnalysisModels.RespMessageQueueOwners);

            context.ConcurrentQueues.PendingCases = Context.ConcurrentQueues.PendingCases;

            Context.ConcurrentQueues.PersistToActivationWatcher = new RespMessageQueue<ActivationWatcher>(
                RespMessageQueueName.ActivationWatcher, connection,
                () => Context.EntityAnalysisModels.RespMessageQueueOwners);

            context.ConcurrentQueues.PendingTagging = new RespMessageQueue<TagMessage>(RespMessageQueueName.Tag,
                connection, () => Context.EntityAnalysisModels.TenantRespMessageQueueOwners);

            context.ConcurrentQueues.PendingNotifications = new RespMessageQueue<Notification>(
                RespMessageQueueName.Notification, connection,
                () => Context.EntityAnalysisModels.RespMessageQueueOwners);

            context.ConcurrentQueues.PendingWebhooks = new RespMessageQueue<Webhook>(RespMessageQueueName.Webhook,
                connection, () => Context.EntityAnalysisModels.RespMessageQueueOwners);

            context.ConcurrentQueues.PendingProcesses = new RespMessageQueue<ActivationProcess>(
                RespMessageQueueName.Process, connection,
                () => Context.EntityAnalysisModels.RespMessageQueueOwners);

            context.ConcurrentQueues.PendingEntityInvoke = new RespMessageQueue<AsyncInvokeMessage>(
                RespMessageQueueName.AsyncInvoke, connection,
                () => Context.EntityAnalysisModels.AsyncInvokeRespMessageQueueOwners);

            context.ConcurrentQueues.PendingGraphBuilds = new RespMessageQueue<GraphBuildMessage>(
                RespMessageQueueName.Graph, connection,
                () => Context.EntityAnalysisModels.RespMessageQueueOwners);

            context.ConcurrentQueues.PendingHoldLegs = new RespMessageQueue<HoldLegMessage>(
                RespMessageQueueName.HoldLeg, connection,
                () => Context.EntityAnalysisModels.RespMessageQueueOwners);

            Context.ConcurrentQueues.PendingTagging = context.ConcurrentQueues.PendingTagging;
            Context.ConcurrentQueues.PendingNotifications = context.ConcurrentQueues.PendingNotifications;
            Context.ConcurrentQueues.PendingWebhooks = context.ConcurrentQueues.PendingWebhooks;
            Context.ConcurrentQueues.PendingProcesses = context.ConcurrentQueues.PendingProcesses;
            Context.ConcurrentQueues.PendingEntityInvoke = context.ConcurrentQueues.PendingEntityInvoke;
            Context.ConcurrentQueues.PendingGraphBuilds = context.ConcurrentQueues.PendingGraphBuilds;
        }

        public BackgroundTasks.Context.Context Context { get; }

        public async Task StartAsync()
        {
            await Context.LogStartInstanceAsync().ConfigureAwait(false);

            StartModelSync();
            StartArchiver();
            StartActivationWatcherArchive();
            StartAbstractionRuleCaching();
            StartTtlCounterServer();
            StartReprocessing();
            StartBacktest();
            StartCachePrune();
            StartLruJournalPrune();
            StartHashCacheAssemblyObservability();
        }

        private void StartHashCacheAssemblyObservability()
        {
            var hashCacheAssemblyObservabilityTaskStarter = new HashCacheAssemblyObservabilityTaskStarter(Context);

            Context.Tasks.HashCacheAssemblyObservabilityTask = Context.Services.TaskCoordinator.RunAsync(
                "HashCacheAssemblyObservabilityTask", _ => hashCacheAssemblyObservabilityTaskStarter.StartAsync());
        }

        private void StartCachePrune()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("CachePruneServer")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var cachePruneTaskStarter = new CachePruneTaskStarter(Context);

            Context.Tasks.CachePruneAsyncTask =
                Context.Services.TaskCoordinator.RunAsync("CachePruneTask", _ => cachePruneTaskStarter.StartAsync());
        }

        private void StartLruJournalPrune()
        {
            var lruPruneTaskStarter = new LruJournalPruneTaskStarter(Context);

            Context.Tasks.LruJournalPruneAsyncTask =
                Context.Services.TaskCoordinator.RunAsync("LruJournalPruneTask", _ => lruPruneTaskStarter.StartAsync());
        }

        private void StartReprocessing()
        {
            if (Context.Services.DynamicEnvironment.AppSettings("EnableReprocessing")
                .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                int i;
                var threadCount = int.Parse(Context.Services.DynamicEnvironment.AppSettings("ReprocessingThreads"));

                for (i = 1; i <= threadCount; i++)
                {
                    if (Context.Services.Log.IsDebugEnabled)
                    {
                        Context.Services.Log.Debug($"Entity Start: Starting Reprocessing routine for thread {i}.");
                    }

                    var reprocessingTaskStarter = new ReprocessingTaskStarter(Context);

                    Context.Tasks.ReprocessingAsyncTasks.Add(
                        Context.Services.TaskCoordinator.RunAsync("EntityReprocessingTask",
                            _ => reprocessingTaskStarter.StartAsync()));

                    if (Context.Services.Log.IsDebugEnabled)
                    {
                        Context.Services.Log.Debug(
                            $"Entity Start: Started Reprocessing in start routine for thread {i}.");
                    }
                }
            }
            else
            {
                if (Context.Services.Log.IsDebugEnabled)
                {
                    Context.Services.Log.Debug("Entity Start: Has not started reprocessing as it is disabled.");
                }
            }
        }

        private void StartBacktest()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("EnableBacktest")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                if (Context.Services.Log.IsDebugEnabled)
                {
                    Context.Services.Log.Debug("Entity Start: Has not started backtesting as it is disabled.");
                }

                return;
            }

            var threadCount = int.TryParse(Context.Services.DynamicEnvironment.AppSettings("BacktestThreads"),
                out var configured)
                ? configured
                : 1;

            for (var i = 1; i <= threadCount; i++)
            {
                if (Context.Services.Log.IsDebugEnabled)
                {
                    Context.Services.Log.Debug($"Entity Start: Starting Backtest routine for thread {i}.");
                }

                var backtestTaskStarter = new BacktestTaskStarter(Context, i);

                Context.Tasks.BacktestAsyncTasks.Add(
                    Context.Services.TaskCoordinator.RunAsync("EntityBacktestTask",
                        _ => backtestTaskStarter.StartAsync()));
            }
        }

        private void StartTtlCounterServer()
        {
            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug(
                    $"Entity Start: TTL Counter Administration is set to be {Context.Services.DynamicEnvironment.AppSettings("EnableTtlCounter")} on this node.");
            }

            if (!Context.Services.DynamicEnvironment.AppSettings("EnableTtlCounter")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug(
                    $"Entity Start: Starting the TTL Counter Administration with a polling rate of {Context.Services.DynamicEnvironment.AppSettings("WaitTtlCounterDecrement")}.");
            }

            var ttlCounterAdministrationTaskStarter = new TtlCounterAdministrationTaskStarter(Context);

            Context.Tasks.TtlCounterAdministrationTask =
                Context.Services.TaskCoordinator.RunAsync("TtlCounterAdministrationTask",
                    _ => ttlCounterAdministrationTaskStarter.StartAsync());

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: TTL Counter Administration.");
            }
        }

        private void StartAbstractionRuleCaching()
        {
            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug(
                    $"Entity Start: The Rule Cache Server is set to be {Context.Services.DynamicEnvironment.AppSettings("EnableSearchKeyCache")} on this node.");
            }

            if (!Context.Services.DynamicEnvironment.AppSettings("EnableSearchKeyCache")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Starting the Rule Cache Engine.");
            }

            var abstractionRuleCachingTaskStarter = new AbstractionRuleCachingTaskStarter(Context);

            Context.Tasks.AbstractionRuleCachingTask =
                Context.Services.TaskCoordinator.RunAsync("AbstractionRuleCachingTask",
                    _ => abstractionRuleCachingTaskStarter.StartAsync());

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Started the Rule Cache Engine.");
            }
        }

        private void StartActivationWatcherArchive()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("ActivationWatcherAllowPersist")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            int i;

            var threadCount =
                int.Parse(Context.Services.DynamicEnvironment.AppSettings("ActivationWatcherPersistThreads"));

            for (i = 1; i <= threadCount; i++)
            {
                var persistToActivationWatcherPollingTaskStarter =
                    new PersistToActivationWatcherPollingTaskStarter(Context);

                Context.Tasks.PersistToActivationWatcherPollingTasks.Add(
                    Context.Services.TaskCoordinator.RunAsync("ActivationWatcherTask",
                        _ => persistToActivationWatcherPollingTaskStarter.StartAsync()));

                if (Context.Services.Log.IsDebugEnabled)
                {
                    Context.Services.Log.Debug(
                        string.Format("Entity Start: Started Activation Watcher Persist Thread " + i + "."));
                }
            }
        }

        private void StartArchiver()
        {
            try
            {
                int i;

                if (Context.Services.Log.IsDebugEnabled)
                {
                    Context.Services.Log.Debug(
                        $"Entity Start: There are {Context.Services.DynamicEnvironment.AppSettings("ArchiverPersistThreads")} SQL Persist threads about to start.");
                }

                var threadCount = int.Parse(Context.Services.DynamicEnvironment.AppSettings("ArchiverPersistThreads"));

                for (i = 1; i <= threadCount; i++)
                {
                    var archiverTaskStarter = new ArchiverTaskStarter(Context);

                    Context.Tasks.ArchiverTasks.Add(Context.Services.TaskCoordinator.RunAsync("ArchiverTask",
                        _ => archiverTaskStarter.StartAsync()));

                    if (Context.Services.Log.IsDebugEnabled)
                    {
                        Context.Services.Log.Debug($"Entity Start: Started Database Persist Thread {i}.");
                    }
                }
            }
            catch (OperationCanceledException ex)
            {
                Context.Services.Log.Info($"Graceful Cancellation Archiver: has produced an error {ex}");
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Context.Services.Log.Error($"Archiver: has produced an error {ex}");
            }
        }

        private void StartModelSync()
        {
            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Starting Model Sync.");
            }

            var modelSyncTaskStarter = new ModelSyncTaskStarter(Context);

            Context.Tasks.ModelSyncTask =
                Context.Services.TaskCoordinator.RunAsync("ModelSyncTask", _ => modelSyncTaskStarter.StartAsync());

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Started Model Sync in start routine.");
            }
        }
    }
}