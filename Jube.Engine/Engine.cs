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
using Jube.Cache;
using Jube.Data.Context;
using Jube.Engine.AdvancedAnalytics.Training;
using Jube.Engine.BackgroundTasks.Context;
using Jube.Engine.BackgroundTasks.TaskStarters;
using Jube.Engine.EntityAnalysisModelInvoke.ImplicitAsync.Interfaces;
using Jube.Engine.Exhaustive;
using Jube.Engine.Helpers;
using Jube.Engine.Observability;
using Jube.Engine.Retention;
using Jube.TaskCancellation.Interfaces;
using log4net;
using RabbitMQ.Client;
using Jube.Analytics;
using Jube.RespMessageQueue;
using Jube.Svirfd;
using Jube.Svirfd.Interfaces;

namespace Jube.Engine
{
    using Context = Context;

    public class Engine(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IConnection rabbitMqConnection,
        CacheService cacheService,
        RespMessageQueueConnection respMessageQueueConnection,
        JsonSerializationHelper jsonSerializationHelper,
        ITaskCoordinator taskCoordinator,
        IImplicitAsyncInvocationTracker implicitAsyncInvocationTracker,
        OpenTelemetryExcludeCache openTelemetryExcludeCache = null,
        LogCounterRuleCache logCounterRuleCache = null,
        ISvirfdLookup svirfdLookup = null)
    {
        public readonly Context Context = new()
        {
            JsonSerializationHelper = jsonSerializationHelper,
            Services =
            {
                DynamicEnvironment = dynamicEnvironment,
                Log = log,
                RabbitMqConnection = rabbitMqConnection,
                CacheService = cacheService,
                RespMessageQueueConnection = respMessageQueueConnection,
                TaskCoordinator = taskCoordinator,
                ImplicitAsyncInvocationTracker = implicitAsyncInvocationTracker,
                OpenTelemetryExcludeCache = openTelemetryExcludeCache,
                LogCounterRuleCache = logCounterRuleCache,
                Svirfd = svirfdLookup ?? new SvirfdNullLookup()
            }
        };

        public async Task StartAsync()
        {
            try
            {
                await SpinWaitAndConvergeCacheServiceAsync(Context.Services.TaskCoordinator.CancellationToken)
                    .ConfigureAwait(false);

                await StartSanctionsTaskAsync().ConfigureAwait(false);
                StartGraphRecallTask();
                await StartEntityModelServerAsync().ConfigureAwait(false);

                await Task.WhenAll(
                        SpinWaitAndConvergeSanctionsAsync(Context.Services.TaskCoordinator.CancellationToken),
                        SpinWaitEntityModelsAsync(Context.Services.TaskCoordinator.CancellationToken))
                    .ConfigureAwait(false);

                if (Context.Services.RabbitMqConnection != null)
                {
                    StartAmqp();
                    StartNotificationsViaAmqp();
                    StartWebhooksViaAmqp();
                    StartProcessesViaAmqp();
                }
                else
                {
                    StartNotificationsViaConcurrentQueue();
                    StartWebhooksViaConcurrentQueue();
                    StartProcessesViaConcurrentQueue();
                }

                StartInboundQueue();

                StartCaseAutomationServer();
                StartCaseRiskWorker();
                StartCaseChecklistSlaSweepWorker();
                StartCaseServiceLevelSweepWorker();
                StartRetentionPurgeWorker();
                StartErasureExecutionWorker();
                StartCaseDigestWorker();
                StartCaseEscalationWorker();
                StartAsyncEntityThreadsInLoop();
                StartManageCounters();
                StartApplicationLogEntry();
                StartInfrastructureHealthMetrics();
                StartInfrastructureHealthMetricsPurge();
                StartTaggingStorage();
                StartHoldLegStorage();
                StartExhaustiveTrainingServer();
                StartAdvancedAnalyticsTrainingServer();
                StartCaseCreation();

                if (Context.Services.Log.IsInfoEnabled)
                {
                    Context.Services.Log.Info(
                        "Start: The start routine has without error completed. Running.  Use cancel token to quit.");
                }

                Context.Ready = true;
            }
            catch (OperationCanceledException ex)
            {
                Context.Services.Log.Info($"Graceful Cancellation StartAsync: has produced an error {ex}");
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Context.Services.Log.Error($"StartAsync: has produced an error {ex}");
            }
        }

        private void StartCaseCreation()
        {
            try
            {
                int i;

                if (Context.Services.Log.IsDebugEnabled)
                {
                    Context.Services.Log.Debug(
                        $"Start Case Creation: There are {Context.Services.DynamicEnvironment.AppSettings("CaseCreationThreads")} threads about to start.");
                }

                var threadCount = int.Parse(Context.Services.DynamicEnvironment.AppSettings("CaseCreationThreads"));

                for (i = 1; i <= threadCount; i++)
                {
                    var caseCreationTaskStarter = new CaseCreationTaskStarter(Context);

                    Context.Tasks.CaseCreationTasks.Add(Context.Services.TaskCoordinator.RunAsync("CaseCreationTask",
                        _ => caseCreationTaskStarter.StartAsync()));

                    if (Context.Services.Log.IsDebugEnabled)
                    {
                        Context.Services.Log.Debug($"Start Case Creation: Started Database Persist Thread {i}.");
                    }
                }
            }
            catch (OperationCanceledException ex)
            {
                Context.Services.Log.Info($"Graceful Cancellation Archiver: has produced an error {ex}");
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Context.Services.Log.Error($"Start Case Creation: has produced an error {ex}");
            }
        }

        private async Task SpinWaitEntityModelsAsync(CancellationToken token = default)
        {
            while (!Context.Tasks.EntityAnalysisModelManager.Context.EntityAnalysisModels
                       .EntityModelsHasLoadedForStartup)
            {
                await Task.Delay(100, token).ConfigureAwait(false);
            }
        }

        private async Task SpinWaitAndConvergeSanctionsAsync(CancellationToken token = default)
        {
            while (!Context.Sanctions.SanctionsLoadedForStartup)
            {
                await Task.Delay(100, token).ConfigureAwait(false);
            }
        }

        private async Task SpinWaitAndConvergeCacheServiceAsync(CancellationToken token = default)
        {
            while (!Context.Services.CacheService.Ready)
            {
                await Task.Delay(100, token).ConfigureAwait(false);
            }
        }

        private void StartInboundQueue()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("EnableInboundQueue")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var starter = new InboundQueueTaskStarter(Context);

            Context.Tasks.InboundQueueTask =
                Context.Services.TaskCoordinator.RunAsync("InboundQueueTask", _ => starter.StartAsync());
        }

        private void StartAmqp()
        {
            var amqpTaskStarter = new AmqpTaskStarter(Context);

            Context.Tasks.AmqpTask =
                Context.Services.TaskCoordinator.RunAsync("AmqpTask", _ => amqpTaskStarter.StartAsync());
        }

        private void StartNotificationsViaAmqp()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("EnableNotification")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var notificationsViaAmqpStarter = new NotificationsViaAmqpStarter(Context);

            Context.Tasks.NotificationsViaAmqp = Context.Services.TaskCoordinator.RunAsync("NotificationsViaAmqpTask",
                _ => notificationsViaAmqpStarter.StartAsync());
        }

        private void StartProcessesViaAmqp()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("EnableProcess")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var processesViaAmqpStarter = new ProcessesViaAmqpStarter(Context);

            Context.Tasks.ProcessesViaAmqp = Context.Services.TaskCoordinator.RunAsync("ProcessesViaAmqpTask",
                _ => processesViaAmqpStarter.StartAsync());
        }

        private void StartWebhooksViaAmqp()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("EnableNotification")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var webhooksViaAmqpStarter = new WebhooksViaAmqpStarter(Context);

            Context.Tasks.WebhooksViaAmqp = Context.Services.TaskCoordinator.RunAsync("WebhooksViaAmqpTask",
                _ => webhooksViaAmqpStarter.StartAsync());
        }

        private Task StartSanctionsTaskAsync()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("EnableSanction")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return Task.CompletedTask;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Starting Sanctions routine.");
            }

            var sanctionsTaskStarter = new SanctionsTaskStarter(Context);

            Context.Tasks.SanctionsTask =
                Context.Services.TaskCoordinator.RunAsync("SanctionsTask", _ => sanctionsTaskStarter.StartAsync());

            if (Context.Services.Log.IsInfoEnabled)
            {
                Context.Services.Log.Info("Start: Starting Sanctions routine.");
            }

            return Task.CompletedTask;
        }

        private void StartGraphRecallTask()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("EnableGraphRecall")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Starting Graph Recall routine.");
            }

            var graphRecallTaskStarter = new GraphRecallTaskStarter(Context);

            Context.Tasks.GraphRecallTask = Context.Services.TaskCoordinator.RunAsync("GraphRecallTask",
                _ => graphRecallTaskStarter.StartAsync());

            if (Context.Services.Log.IsInfoEnabled)
            {
                Context.Services.Log.Info("Start: Starting Graph Recall routine.");
            }
        }

        private void StartExhaustiveTrainingServer()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("EnableExhaustiveTraining")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Starting Exhaustive Training Server.");
            }

            var exhaustiveTrainingStarter = new Training(Context.Services.Log, Context.Services.DynamicEnvironment,
                Context.JsonSerializationHelper, Context.Services.BackgroundJobs);

            Context.Tasks.ExhaustiveTrainingTask = Context.Services.TaskCoordinator.RunAsync("ExhaustiveTrainingTask",
                exhaustiveTrainingStarter.StartAsync);

            if (Context.Services.Log.IsInfoEnabled)
            {
                Context.Services.Log.Info("Start: Starting Exhaustive Training Server.");
            }
        }

        private void StartAdvancedAnalyticsTrainingServer()
        {
            AdvancedAnalyticsTrainingSettings.Current =
                AdvancedAnalyticsTrainingSettings.FromSettings(Context.Services.DynamicEnvironment.AppSettings);

            if (!Context.Services.DynamicEnvironment.AppSettings("EnableAdvancedAnalyticsTraining")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Starting Advanced Analytics Training Server.");
            }

            var advancedAnalyticsTrainingWorker = new AdvancedAnalyticsTrainingWorker(Context.Services.Log,
                AdvancedAnalyticsTrainingSettings.Current,
                () => DataConnectionDbContext.GetResilientDbContextDataConnection(
                    Context.Services.DynamicEnvironment.AppSettings("ConnectionString"),
                    Context.Services.Log),
                backgroundJobs: Context.Services.BackgroundJobs);

            Context.Tasks.AdvancedAnalyticsTrainingTask = Context.Services.TaskCoordinator.RunAsync(
                "AdvancedAnalyticsTrainingTask", advancedAnalyticsTrainingWorker.StartAsync);

            if (Context.Services.Log.IsInfoEnabled)
            {
                Context.Services.Log.Info("Start: Starting Advanced Analytics Training Server.");
            }
        }

        private void StartHoldLegStorage()
        {
            var holdLegStarter = new HoldLegStarter(Context);

            Context.Tasks.HoldLegTask =
                Context.Services.TaskCoordinator.RunAsync("HoldLegTask", _ => holdLegStarter.StartAsync());
        }

        private void StartTaggingStorage()
        {
            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Starting Tagging routine.");
            }

            var taggingStarter = new TaggingStarter(Context);

            Context.Tasks.TaggingTask =
                Context.Services.TaskCoordinator.RunAsync("TaggingTask", _ => taggingStarter.StartAsync());

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Started Tagging routine.");
            }
        }

        private void StartManageCounters()
        {
            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Starting Counters routine.");
            }

            var manageCountersStarter = new ManageCountersStarter(Context);

            Context.Tasks.ManageCountersTask =
                Context.Services.TaskCoordinator.RunAsync("CountersTask", _ => manageCountersStarter.StartAsync());

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Started Counters Thread in start routine.");
            }
        }

        private void StartApplicationLogEntry()
        {
            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Starting Application Log Entry routine.");
            }

            var applicationLogEntryStarter = new ApplicationLogEntryStarter(Context);

            Context.Tasks.ApplicationLogEntryTask = Context.Services.TaskCoordinator.RunAsync(
                "ApplicationLogEntryTask", _ => applicationLogEntryStarter.StartAsync());

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Started Application Log Entry Thread in start routine.");
            }
        }

        private void StartInfrastructureHealthMetrics()
        {
            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Starting Infrastructure Health Metrics routine.");
            }

            var infrastructureHealthMetricsStarter = new InfrastructureHealthMetricsStarter(Context);

            Context.Tasks.InfrastructureHealthMetricsTask = Context.Services.TaskCoordinator.RunAsync(
                "InfrastructureHealthMetricsTask", _ => infrastructureHealthMetricsStarter.StartAsync());

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Started Infrastructure Health Metrics Thread in start routine.");
            }
        }

        private void StartInfrastructureHealthMetricsPurge()
        {
            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Starting Infrastructure Health Metrics Purge routine.");
            }

            var infrastructureHealthMetricsPurgeStarter = new InfrastructureHealthMetricsPurgeStarter(Context);

            Context.Tasks.InfrastructureHealthMetricsPurgeTask = Context.Services.TaskCoordinator.RunAsync(
                "InfrastructureHealthMetricsPurgeTask", _ => infrastructureHealthMetricsPurgeStarter.StartAsync());

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug(
                    "Start: Started Infrastructure Health Metrics Purge Thread in start routine.");
            }
        }

        private void StartAsyncEntityThreadsInLoop()
        {
            var asyncThreads =
                int.Parse(Context.Services.DynamicEnvironment.AppSettings("ModelInvokeAsynchronousThreads"));

            for (var i = 1; i <= asyncThreads; i++)
            {
                if (Context.Services.Log.IsDebugEnabled)
                {
                    Context.Services.Log.Debug($"Starting Async Context routine for thread {i}.");
                }

                var asyncHttpContextCorrelationStarter = new AsyncHttpContextCorrelationStarter(Context);

                Context.Tasks.AsyncHttpContextCorrelationTasks.Add(
                    Context.Services.TaskCoordinator.RunAsync("AsyncHttpContextCorrelationTask",
                        _ => asyncHttpContextCorrelationStarter.StartAsync()));

                if (Context.Services.Log.IsDebugEnabled)
                {
                    Context.Services.Log.Debug($"Started Async Context in start routine for thread {i}.");
                }
            }
        }

        private void StartCaseAutomationServer()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("EnableCasesAutomation")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Starting the Cases Automation Thread.");
            }

            var caseAutomationStarter = new CaseAutomationStarter(Context);

            Context.Tasks.CaseAutomationTask =
                Context.Services.TaskCoordinator.RunAsync("CasesAutomationTask",
                    _ => caseAutomationStarter.StartAsync());

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Started the Cases Automation Thread.");
            }
        }

        private void StartCaseEscalationWorker()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("EnableCaseEscalation")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Starting the Case Escalation Thread.");
            }

            var caseEscalationStarter = new CaseEscalationStarter(Context);

            Context.Tasks.CaseEscalationTask = Context.Services.TaskCoordinator.RunAsync("CaseEscalationTask",
                _ => caseEscalationStarter.StartAsync());
        }

        private void StartCaseRiskWorker()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("EnableCaseRisk")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Starting the Case Risk Thread.");
            }

            var caseRiskStarter = new CaseRiskStarter(Context);

            Context.Tasks.CaseRiskTask =
                Context.Services.TaskCoordinator.RunAsync("CaseRiskTask", _ => caseRiskStarter.StartAsync());

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Started the Case Risk Thread.");
            }
        }

        private void StartCaseChecklistSlaSweepWorker()
        {
            if (!CaseChecklistSlaSweepStarter.IsEnabled(Context.Services.DynamicEnvironment))
            {
                return;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Starting the Case Checklist SLA Sweep Thread.");
            }

            var caseChecklistSlaSweepStarter = new CaseChecklistSlaSweepStarter(Context);

            Context.Tasks.CaseChecklistSlaSweepTask = Context.Services.TaskCoordinator.RunAsync(
                "CaseChecklistSlaSweepTask", _ => caseChecklistSlaSweepStarter.StartAsync());
        }

        private void StartCaseServiceLevelSweepWorker()
        {
            if (!CaseServiceLevelSweepStarter.IsEnabled(Context.Services.DynamicEnvironment))
            {
                return;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Starting the Case Service Level Sweep Thread.");
            }

            var caseServiceLevelSweepStarter = new CaseServiceLevelSweepStarter(Context);

            Context.Tasks.CaseServiceLevelSweepTask = Context.Services.TaskCoordinator.RunAsync(
                "CaseServiceLevelSweepTask", _ => caseServiceLevelSweepStarter.StartAsync());
        }

        private void StartCaseDigestWorker()
        {
            if (!CaseDigestStarter.IsEnabled(Context.Services.DynamicEnvironment))
            {
                return;
            }

            var caseDigestStarter = new CaseDigestStarter(Context);

            Context.Tasks.CaseDigestTask = Context.Services.TaskCoordinator.RunAsync("CaseDigestTask",
                _ => caseDigestStarter.StartAsync());
        }

        private void StartErasureExecutionWorker()
        {
            if (!ErasureExecutionStarter.IsEnabled(Context.Services.DynamicEnvironment))
            {
                return;
            }

            var erasureExecutionStarter = new ErasureExecutionStarter(Context);

            Context.Tasks.ErasureExecutionTask = Context.Services.TaskCoordinator.RunAsync("ErasureExecutionTask",
                _ => erasureExecutionStarter.StartAsync());
        }

        private void StartRetentionPurgeWorker()
        {
            CacheHashRetentionAdvisory.WarnWhenApplicable(Context.Services.DynamicEnvironment, Context.Services.Log);

            if (!RetentionPurgeStarter.IsEnabled(Context.Services.DynamicEnvironment))
            {
                return;
            }

            var retentionPurgeStarter = new RetentionPurgeStarter(Context);

            Context.Tasks.RetentionPurgeTask = Context.Services.TaskCoordinator.RunAsync("RetentionPurgeTask",
                _ => retentionPurgeStarter.StartAsync());
        }

        private void StartWebhooksViaConcurrentQueue()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("EnableNotification")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Starting the Webhooks Thread.");
            }

            var webhooksViaConcurrentQueueStarter = new WebhooksViaConcurrentQueueStarter(Context);

            Context.Tasks.WebhooksViaConcurrentQueueTask = Context.Services.TaskCoordinator.RunAsync(
                "WebhookRelayFromConcurrentQueueTask", _ => webhooksViaConcurrentQueueStarter.StartAsync());
        }

        private void StartProcessesViaConcurrentQueue()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("EnableProcess")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Starting the Processes Thread.");
            }

            var processesViaConcurrentQueueStarter = new ProcessesViaConcurrentQueueStarter(Context);

            Context.Tasks.ProcessesViaConcurrentQueueTask = Context.Services.TaskCoordinator.RunAsync(
                "ProcessRelayFromConcurrentQueueTask", _ => processesViaConcurrentQueueStarter.StartAsync());
        }

        private void StartNotificationsViaConcurrentQueue()
        {
            if (!Context.Services.DynamicEnvironment.AppSettings("EnableNotification")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Starting the Notifications Thread.");
            }

            var notificationsViaConcurrentQueueStarter = new NotificationsViaConcurrentQueueStarter(Context);

            Context.Tasks.NotificationsViaConcurrentQueueTask = Context.Services.TaskCoordinator.RunAsync(
                "NotificationRelayFromConcurrentQueueTask", _ => notificationsViaConcurrentQueueStarter.StartAsync());

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Entity Start: Started the Cases Automation Thread.");
            }
        }

        private Task StartEntityModelServerAsync()
        {
            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug(
                    $"Start: Checking if this is an entity model server, the conf332iguration key is set to {Context.Services.DynamicEnvironment.AppSettings("EnableEntityModel")}.");
            }

            if (!Context.Services.DynamicEnvironment.AppSettings("EnableEntityModel")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return Task.CompletedTask;
            }

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Starting the entity subsystem.");
            }

            Context.Tasks.EntityAnalysisModelManager =
                new EntityAnalysisModelManager.EntityAnalysisModelManager(Context);

            Context.Services.BackgroundJobs.Register("EntityAnalysisModelManagerTask", oneShot: true);

            Context.Tasks.EntityAnalysisModelManagerTask = Context.Services.TaskCoordinator.RunAsync(
                "EntityAnalysisModelManagerTask", _ => Context.Tasks.EntityAnalysisModelManager.StartAsync());

            if (Context.Services.Log.IsDebugEnabled)
            {
                Context.Services.Log.Debug("Start: Started the entity subsystem.");
            }

            return Task.CompletedTask;
        }
    }
}