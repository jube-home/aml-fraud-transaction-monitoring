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

using Jube.Engine.BackgroundTasks.TaskStarters.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Engine.Observability;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Helpers.Models;
using Jube.Dto.Options;

namespace Jube.Engine.BackgroundTasks.TaskStarters
{
    public class InfrastructureHealthMetricsPurgeStarter(Context.Context context)
    {
        public const int MaximumConcurrentPurges = 4;

        public static readonly string[] RetentionSettings =
        [
            "CaseHistoryRetentionDays", "SecurityEventRetentionDays", "WafAttackRetentionDays",
            "ProcessRecordRetentionDays", "AskJoobyRunRetentionDays", "AskJoobyEvidentialRunRetentionDays",
            "AskJoobyConversationRetentionDays", "UserNotificationRetentionDays", "ActivationWatcherRetentionDays",
            "RuleCounterHistoryRetentionDays", "ModelActivityHistoryRetentionDays", "CaseKeyJournalJobRetentionDays",
            "OperationalLogRetentionDays", "FirstResponderRetentionDays"
        ];

        private static readonly string[] caseHistoryTables =
        [
            "CaseEvent", "CaseStatusTransition", "CaseChecklistEvent", "CaseServiceLevelBreach",
            "CaseRiskAssessment", "CaseWorkflowDispatch"
        ];

        private readonly SemaphoreSlim purgeGate = new(MaximumConcurrentPurges, MaximumConcurrentPurges);

        public async Task StartAsync()
        {
            var job = context.Services.BackgroundJobs.Register("InfrastructureHealthMetricsPurgeTask");

            context.Services.Log.Info(
                $"InfrastructureHealthMetricsPurgeStarter: retention in force, and rows older than these are deleted permanently on the next purge cycle: {RetentionSummary()}.");

            try
            {
                while (!context.Services.TaskCoordinator.CancellationToken.IsCancellationRequested)
                {
                    await PlatformHoldGate.WaitAsync("InfrastructureHealthMetricsPurgeTask",
                        context.Services.TaskCoordinator.CancellationToken).ConfigureAwait(false);

                    // codeql[cs/missed-using-statement]
                    var run = job.Start();

                    try
                    {
                        if ("True".Equals(context.Services.DynamicEnvironment
                                    .AppSettings("EnableInfrastructureHealthMetricsPurge"),
                                StringComparison.OrdinalIgnoreCase))
                        {
                            await PurgeAllAsync(context.Services.TaskCoordinator.CancellationToken)
                                .ConfigureAwait(false);
                        }
                        else
                        {
                            run.Skipped();
                        }

                        // codeql[cs/dispose-not-called-on-throw]
                        run.Dispose();

                        var wait = int.Parse(context.Services.DynamicEnvironment
                            .AppSettings("WaitInfrastructureHealthMetricsPurge"));

                        await Task.Delay(wait, context.Services.TaskCoordinator.CancellationToken)
                            .ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        run.Failed(ex);
                        run.Dispose();

                        context.Services.Log.Error(
                            $"InfrastructureHealthMetricsPurgeStarter: An error in the purge cycle has been observed as {ex}.");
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
                    $"Graceful Cancellation InfrastructureHealthMetricsPurgeStarter: has produced an error {ex}");
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                context.Services.Log.Error($"InfrastructureHealthMetricsPurgeStarter: has produced an error {ex}");
            }
        }

        private Task PurgeAllAsync(CancellationToken token)
        {
            var cutoffUtc = ComputeCutoffUtc();

            var chunkSize = int.Parse(context.Services.DynamicEnvironment
                .AppSettings("InfrastructureHealthMetricsPurgeDeleteLimit"));

            List<Task> purges =
            [
                PurgeTableAsync<ApplicationLogEntry>("ApplicationLogEntry",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<ContainerLogEntry>("ContainerLogEntry",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<DockerContainerMetric>("DockerContainerMetric",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<DockerEvent>("DockerEvent",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<DockerHostMetric>("DockerHostMetric",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<DotNetRuntimeMetric>("DotNetRuntimeMetric",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<EntityAnalysisModelResponseTimePipelineCounter>(
                    "EntityAnalysisModelResponseTimePipelineCounter",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<EntityAnalysisModelStagePerformanceCounter>(
                    "EntityAnalysisModelStagePerformanceCounter",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<EntityAnalysisModelTaskPerformanceCounter>(
                    "EntityAnalysisModelTaskPerformanceCounter",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<EtcdClusterEvent>("EtcdClusterEvent",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<EtcdMemberStatus>("EtcdMemberStatus",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<OpenTelemetryMetric>("OpenTelemetryMetric",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<OtlpDispatchCounter>("OtlpDispatchCounter",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<PatroniClusterEvent>("PatroniClusterEvent",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<PatroniMemberStatus>("PatroniMemberStatus",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<PostgresMetric>("PostgresMetric",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<PostgresReplicationStatus>("PostgresReplicationStatus",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<PostgresLogEntry>("PostgresLogEntry",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<RespConnectionEvent>("RespConnectionEvent",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<RespConnectionMultiplexerMetric>("RespConnectionMultiplexerMetric",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<RespCallCounter>("RespCallCounter",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<RespMetric>("RespMetric",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<RespSentinelEvent>("RespSentinelEvent",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<RespOrchestratorQuorum>("RespOrchestratorQuorum",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<RespOrchestratorStatus>("RespOrchestratorStatus",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<RespOrchestratorEvent>("RespOrchestratorEvent",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<ModelInvokeWarning>("ModelInvokeWarning",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<ArchiverStagePerformanceCounter>("ArchiverStagePerformanceCounter",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<CaseCreationStagePerformanceCounter>("CaseCreationStagePerformanceCounter",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<BackgroundJobPerformanceCounter>("BackgroundJobPerformanceCounter",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<BackgroundQueuePerformanceCounter>("BackgroundQueuePerformanceCounter",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<RespMessageQueuePerformanceCounter>("RespMessageQueuePerformanceCounter",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<DynamicSqlPerformanceCounter>("DynamicSqlPerformanceCounter",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<CaseCreationWarning>("CaseCreationWarning",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<ArchiverWarning>("ArchiverWarning",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<RespMessageQueueDeadLetter, Guid?>("RespMessageQueueDeadLetter",
                    w => w.CreatedDate < cutoffUtc, w => w.DeadLetterGuid,
                    ids => w => ids.Contains(w.DeadLetterGuid), chunkSize, token),
                PurgeTableAsync<CaptureQueueHealth>("CaptureQueueHealth",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<RespSentinelStatus>("RespSentinelStatus",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<RespSlowOperation>("RespSlowOperation",
                    w => w.OccurredDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<HttpProcessingCounter>("HttpProcessingCounter",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<EntityAnalysisAsynchronousQueueBalance>("EntityAnalysisAsynchronousQueueBalance",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<EntityAnalysisModelAsynchronousQueueBalance>(
                    "EntityAnalysisModelAsynchronousQueueBalance",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<EntityAnalysisModelProcessingCounter>("EntityAnalysisModelProcessingCounter",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<HaProxyServerStatus>("HAProxyServerStatus",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<HaProxyReachabilityProbe>("HAProxyReachabilityProbe",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<OverlayNetworkTaskDrift>("OverlayNetworkTaskDrift",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                .. CounterBatchAndJournalPurges(cutoffUtc, chunkSize, token),
                .. OperationalLogPurges(chunkSize, token),
                .. RetentionConfiguredPurges(chunkSize, token)
            ];

            return Task.WhenAll(purges);
        }

        private List<Task> CounterBatchAndJournalPurges(DateTime cutoffUtc, int chunkSize, CancellationToken token)
        {
            const string byCreatedDate = "p.\"CreatedDate\" < @cutoff";

            return
            [
                PurgeFamilyAsync("CachePayloadRemovalBatch", byCreatedDate,
                [
                    new PurgeChild("CachePayloadRemovalBatchEntry", "CachePayloadRemovalBatchId"),
                    new PurgeChild("CachePayloadRemovalBatchResponseTime", "CachePayloadRemovalBatchId")
                ], cutoffUtc, chunkSize, token),
                PurgeFamilyAsync("CachePayloadLatestRemovalBatch", byCreatedDate,
                [
                    new PurgeChild("CachePayloadLatestRemovalBatchEntry", "CachePayloadLatestRemovalBatchId"),
                    new PurgeChild("CachePayloadLatestRemovalBatchResponseTime",
                        "CachePayloadLatestRemovalBatchId")
                ], cutoffUtc, chunkSize, token),
                PurgeFamilyAsync("CacheTtlCounterEntryRemovalBatch", byCreatedDate,
                [
                    new PurgeChild("CacheTtlCounterEntryRemovalBatchEntry", "CacheTtlCounterEntryRemovalBatchId"),
                    new PurgeChild("CacheTtlCounterEntryRemovalBatchResponseTime",
                        "CacheTtlCounterEntryRemovalBatchId")
                ], cutoffUtc, chunkSize, token),
                PurgeTableAsync<HashCacheAssemblyInstanceJournal, long>("HashCacheAssemblyInstanceJournal",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<LocalCacheInstanceKey, long>("LocalCacheInstanceKey",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<LocalCacheInstanceLru, long>("LocalCacheInstanceLru",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token)
            ];
        }

        private List<Task> OperationalLogPurges(int chunkSize, CancellationToken token)
        {
            var cutoff = CutoffForDays("OperationalLogRetentionDays");

            if (cutoff == null)
            {
                return [];
            }

            var cutoffUtc = cutoff.Value;
            const short done = (short)ProcessOutboxStatus.Done;

            return
            [
                PurgeTableAsync<DynamicSqlQueryLog>("DynamicSqlQueryLog",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeFamilyAsync("VisualisationRegistryDatasourceExecutionLog", "p.\"CreatedDate\" < @cutoff",
                [
                    new PurgeChild("VisualisationRegistryDatasourceExecutionLogParameter",
                        "VisualisationRegistryDatasourceExecutionLogId")
                ], cutoffUtc, chunkSize, token),
                PurgeTableAsync<EntityAnalysisModelSampleExecutionLog>("EntityAnalysisModelSampleExecutionLog",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<SessionCaseSearchCompiledSqlExecution>("SessionCaseSearchCompiledSqlExecution",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<EntityAnalysisModelSynchronisationError>("EntityAnalysisModelSynchronisationError",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<ProcessOutbox, long>("ProcessOutbox",
                    w => w.StatusId == done && w.CreatedDate < cutoffUtc, w => w.Id,
                    ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeTableAsync<SanctionRescreenHit, long>("SanctionRescreenHit",
                    w => w.CreatedDate < cutoffUtc, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token),
                PurgeRulesAsync("SanctionRescreenRun", [],
                [
                    new InfrastructureHealthMetricsPurgeRule(
                        "p.\"StartDate\" < @cutoff AND " + RetentionSql.RescreenRunBelowWatermark,
                        cutoffUtc)
                ], chunkSize, token),
                PurgeRulesAsync("ModelDriftObservation", [],
                [
                    new InfrastructureHealthMetricsPurgeRule(
                        "p.\"ObservedDate\" < @cutoff AND " + RetentionSql.SupersededDriftObservation,
                        cutoffUtc)
                ], chunkSize, token)
            ];
        }

        private List<Task> RetentionConfiguredPurges(int chunkSize, CancellationToken token)
        {
            var purges = new List<Task>();

            var caseHistory = CutoffForDays("CaseHistoryRetentionDays");

            if (caseHistory != null)
            {
                var c = caseHistory.Value;
                var closed = RetentionSql.CaseHistory();

                purges.AddRange(caseHistoryTables
                    .Select(table => PurgeRulesAsync(table, [], [new InfrastructureHealthMetricsPurgeRule(closed, c)],
                        chunkSize, token, false)));
            }

            var security = CutoffForDays("SecurityEventRetentionDays");

            if (security != null)
            {
                var c = security.Value;

                purges.Add(PurgeTableAsync<UserLogin>("UserLogin",
                    w => w.CreatedDate < c, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token));
                purges.Add(PurgeTableAsync<UserLogout>("UserLogout",
                    w => w.CreatedDate < c, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token));
                purges.Add(PurgeTableAsync<UserInTenantSwitchLog>("UserInTenantSwitchLog",
                    w => w.SwitchedDate < c, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token));
                purges.Add(PurgeTableAsync<UploadScanEvent, long>("UploadScanEvent",
                    w => w.CreatedDate < c, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token));
            }

            var waf = CutoffForDays("WafAttackRetentionDays");

            if (waf != null)
            {
                var c = waf.Value;

                purges.Add(PurgeTableAsync<WafAttack, long>("WafAttack",
                    w => w.CreatedDate < c, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token));
            }

            var firstResponder = CutoffForDays("FirstResponderRetentionDays");

            if (firstResponder != null)
            {
                purges.Add(PurgeRulesAsync("FirstResponderInstance",
                    [new PurgeChild("FirstResponderResult", "FirstResponderInstanceId")],
                    [
                        new InfrastructureHealthMetricsPurgeRule(
                            "p.\"CreatedDate\" < @cutoff AND p.\"StatusId\" IN (3, 4)", firstResponder.Value)
                    ], chunkSize, token));
            }

            var notification = CutoffForDays("UserNotificationRetentionDays");

            if (notification != null)
            {
                purges.Add(PurgeRulesAsync("UserNotification", [],
                [
                    new InfrastructureHealthMetricsPurgeRule(
                        "p.\"CreatedDate\" < @cutoff AND (p.\"ResolvedDate\" IS NOT NULL OR p.\"DismissedDate\" IS NOT NULL) AND " +
                        RetentionSql.NotHeldCase("p.\"CaseId\""), notification.Value)
                ], chunkSize, token));
            }

            var process = CutoffForDays("ProcessRecordRetentionDays");

            if (process != null)
            {
                purges.Add(PurgeRulesAsync("ProcessEmission", [],
                [
                    new InfrastructureHealthMetricsPurgeRule(
                        "p.\"CreatedDate\" < @cutoff AND NOT EXISTS (SELECT 1 FROM \"Case\" hc WHERE hc.\"LegalHold\" = 1 AND hc.\"Id\"::text = p.\"BusinessKey\")",
                        process.Value)
                ], chunkSize, token));
                purges.AddRange(ProcessRecordPurges(process.Value, chunkSize, token));
                purges.Add(PurgeRulesAsync("ProcessDecisionLog", [],
                [
                    new InfrastructureHealthMetricsPurgeRule(
                        "p.\"CreatedDate\" < @cutoff AND (p.\"EngineDecisionInstanceId\" IS NULL OR p.\"EngineDeletedDate\" IS NOT NULL) AND " +
                        RetentionSql.NotHeldCase("p.\"CaseId\""), process.Value)
                ], chunkSize, token));
            }

            purges.AddRange(AskJoobyPurges(chunkSize, token));

            var watcher = CutoffForDays("ActivationWatcherRetentionDays");

            if (watcher != null)
            {
                var c = watcher.Value;

                purges.Add(PurgeTableAsync<ActivationWatcher>("ActivationWatcher",
                    w => w.CreatedDate < c, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token));
            }

            var counterHistory = CutoffForDays("RuleCounterHistoryRetentionDays");

            if (counterHistory != null)
            {
                var c = counterHistory.Value;

                purges.Add(PurgeTableAsync<EntityAnalysisModelActivationRuleCounterHistory>(
                    "EntityAnalysisModelActivationRuleCounterHistory",
                    w => w.CreatedDate < c, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token));
                purges.Add(PurgeTableAsync<EntityAnalysisModelGatewayRuleCounterHistory>(
                    "EntityAnalysisModelGatewayRuleCounterHistory",
                    w => w.CreatedDate < c, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize, token));
            }

            var activity = CutoffForDays("ModelActivityHistoryRetentionDays");

            if (activity != null)
            {
                var c = activity.Value;

                purges.Add(PurgeTableAsync<EntityAnalysisModelEngineSnapshot>("EntityAnalysisModelEngineSnapshot",
                    w => w.Deleted == 1 && w.CreatedDate < c, w => w.Id, ids => w => ids.Contains(w.Id), chunkSize,
                    token));
            }

            var journal = CutoffForDays("CaseKeyJournalJobRetentionDays");

            if (journal != null)
            {
                purges.Add(PurgeFamilyAsync("CaseKeyJournalTagJobRow",
                    "p.\"CaseKeyJournalTagJobId\" IN (SELECT j.\"Id\" FROM \"CaseKeyJournalTagJob\" j WHERE j.\"FinishedDate\" < @cutoff)",
                    [], journal.Value, chunkSize, token));
            }

            return purges;
        }

        private List<Task> ProcessRecordPurges(DateTime cutoff, int chunkSize, CancellationToken token)
        {
            const short running = (short)ProcessSearchRowState.Running;

            return
            [
                PurgeRulesAsync("ProcessStepLedger", [],
                [
                    new InfrastructureHealthMetricsPurgeRule(
                        "p.\"FinishedDate\" IS NOT NULL AND p.\"FinishedDate\" < @cutoff AND " +
                        RetentionSql.NotHeldBusinessKey("p.\"BusinessKey\""), cutoff)
                ], chunkSize, token),
                PurgeRulesAsync("ProcessTaskEmail", [],
                    [new InfrastructureHealthMetricsPurgeRule("p.\"CreatedDate\" < @cutoff", cutoff)], chunkSize,
                    token),
                PurgeRulesAsync("ProcessTaskCompletion", [],
                [
                    new InfrastructureHealthMetricsPurgeRule(
                        "p.\"AcknowledgedDate\" IS NOT NULL AND p.\"AcknowledgedDate\" < @cutoff", cutoff)
                ], chunkSize, token),
                PurgeRulesAsync("ProcessInstance", [],
                [
                    new InfrastructureHealthMetricsPurgeRule(
                        $"p.\"StateId\" <> {running} AND p.\"EndedDate\" IS NOT NULL AND p.\"EndedDate\" < @cutoff AND " +
                        RetentionSql.NotHeldBusinessKey("p.\"BusinessKey\""), cutoff)
                ], chunkSize, token)
            ];
        }

        private List<Task> AskJoobyPurges(int chunkSize, CancellationToken token)
        {
            var purges = new List<Task>();
            var telemetry = CutoffForDays("AskJoobyRunRetentionDays");
            var evidential = CutoffForDays("AskJoobyEvidentialRunRetentionDays");

            const string conversation = "p.\"AskJoobyConversationId\"";
            var telemetryRows = RetentionSql.TelemetryRows(conversation);
            var evidentialRows = RetentionSql.EvidentialRows(conversation);

            var runRules = Rules(
                "p.\"CreatedDate\" < @cutoff AND (p.\"LastActivityDate\" IS NULL OR p.\"LastActivityDate\" < @cutoff) AND NOT EXISTS (SELECT 1 FROM \"AskJoobyRun\" child WHERE child.\"ParentAskJoobyRunId\" = p.\"Id\")");

            if (runRules.Count > 0)
            {
                purges.Add(PurgeRulesAsync("AskJoobyRun",
                [
                    new PurgeChild("AskJoobyToolCall", "AskJoobyRunId"),
                    new PurgeChild("AskJoobyModelCall", "AskJoobyRunId"),
                    new PurgeChild("AskJoobyWebSearchCall", "AskJoobyRunId"),
                    new PurgeChild("AskJoobyOpenCorporatesCall", "AskJoobyRunId"),
                    new PurgeChild("AskJoobyEmbeddingCall", "AskJoobyRunId"),
                    new PurgeChild("AskJoobyRerankCall", "AskJoobyRunId"),
                    new PurgeChild("AskJoobyTurnCost", "AskJoobyRunId"),
                    new PurgeChild("AskJoobyTurnEvent", "AskJoobyRunId"),
                    new PurgeChild("AskJoobyTurnCommand", "AskJoobyRunId")
                ], runRules, chunkSize, token));
            }

            var byDate = Rules("p.\"CreatedDate\" < @cutoff");

            if (byDate.Count > 0)
            {
                purges.Add(PurgeRulesAsync("AskJoobyRouting", [], byDate, chunkSize, token));
                purges.Add(PurgeRulesAsync("AskJoobyAgentGuardRejection", [], byDate, chunkSize, token));
            }

            var messages = CutoffForDays("AskJoobyConversationRetentionDays");

            if (messages != null)
            {
                purges.Add(PurgeRulesAsync("AskJoobyMessage", [],
                [
                    new InfrastructureHealthMetricsPurgeRule(
                        "p.\"CreatedDate\" < @cutoff AND " + RetentionSql.ConversationNotUnderHold(conversation),
                        messages.Value)
                ], chunkSize, token));
            }

            return purges;

            List<InfrastructureHealthMetricsPurgeRule> Rules(string where)
            {
                var rules = new List<InfrastructureHealthMetricsPurgeRule>();

                if (telemetry != null)
                {
                    rules.Add(new InfrastructureHealthMetricsPurgeRule($"{where} AND {telemetryRows}",
                        telemetry.Value));
                }

                if (evidential != null)
                {
                    rules.Add(new InfrastructureHealthMetricsPurgeRule($"{where} AND {evidentialRows}",
                        evidential.Value));
                }

                return rules;
            }
        }

        public string RetentionSummary()
        {
            var parts = RetentionSettings.Select(setting =>
                int.TryParse(context.Services.DynamicEnvironment.AppSettings(setting), out var days) && days > 0
                    ? $"{setting}={days} days"
                    : $"{setting}=keep for ever");

            return string.Join("; ", parts);
        }

        private DateTime? CutoffForDays(string setting)
        {
            return int.TryParse(context.Services.DynamicEnvironment.AppSettings(setting), out var days) && days > 0
                ? DateTime.UtcNow.AddDays((double)days * -1)
                : null;
        }

        private DateTime ComputeCutoffUtc()
        {
            var intervalType = context.Services.DynamicEnvironment
                .AppSettings("InfrastructureHealthMetricsPurgeIntervalType");

            var intervalValue = int.Parse(context.Services.DynamicEnvironment
                .AppSettings("InfrastructureHealthMetricsPurgeIntervalValue"));

            var now = DateTime.UtcNow;

            return intervalType switch
            {
                "d" => now.AddDays((double)intervalValue * -1),
                "h" => now.AddHours((double)intervalValue * -1),
                "n" => now.AddMinutes((double)intervalValue * -1),
                "s" => now.AddSeconds((double)intervalValue * -1),
                "m" => now.AddMonths(intervalValue * -1),
                "y" => now.AddYears(intervalValue * -1),
                _ => now.AddDays((double)intervalValue * -1)
            };
        }

        private Task PurgeTableAsync<T>(string tableName, Expression<Func<T, bool>> olderThanPredicate,
            Expression<Func<T, int>> idSelector, Func<List<int>, Expression<Func<T, bool>>> byIdsPredicate,
            int chunkSize, CancellationToken token) where T : class
        {
            return PurgeTableAsync<T, int>(tableName, olderThanPredicate, idSelector, byIdsPredicate, chunkSize,
                token);
        }

        private Task PurgeTableAsync<T, TKey>(string tableName, Expression<Func<T, bool>> olderThanPredicate,
            Expression<Func<T, TKey>> idSelector, Func<List<TKey>, Expression<Func<T, bool>>> byIdsPredicate,
            int chunkSize, CancellationToken token) where T : class
        {
            return RunPurgeJobAsync(tableName,
                (dbContext, cancellation) => ChunkedPurge.DeleteOlderThanAsync(dbContext, olderThanPredicate,
                    idSelector, byIdsPredicate, chunkSize, cancellation), token);
        }

        private Task PurgeFamilyAsync(string tableName, string whereSql, IReadOnlyList<PurgeChild> children,
            DateTime cutoff, int chunkSize, CancellationToken token)
        {
            return RunPurgeJobAsync(tableName,
                (dbContext, cancellation) => ChunkedPurge.DeleteFamilyOlderThanAsync(dbContext, tableName, whereSql,
                    children, cutoff, chunkSize, token: cancellation), token);
        }

        private Task PurgeRulesAsync(string tableName, IReadOnlyList<PurgeChild> children,
            IReadOnlyList<InfrastructureHealthMetricsPurgeRule> rules, int chunkSize, CancellationToken token,
            bool orderById = true)
        {
            return RunPurgeJobAsync(tableName, async (dbContext, cancellation) =>
            {
                var deleted = 0L;

                // ReSharper disable once LoopCanBeConvertedToQuery
                foreach (var rule in rules)
                {
                    deleted += await ChunkedPurge.DeleteFamilyOlderThanAsync(dbContext, tableName, rule.WhereSql,
                        children, rule.Cutoff, chunkSize, orderById, cancellation).ConfigureAwait(false);
                }

                return deleted;
            }, token);
        }

        private async Task RunPurgeJobAsync(string tableName, Func<DbContext, CancellationToken, Task<long>> delete,
            CancellationToken token)
        {
            await purgeGate.WaitAsync(token).ConfigureAwait(false);

            try
            {
                await PurgeGatedTableAsync(tableName, delete, token).ConfigureAwait(false);
            }
            finally
            {
                purgeGate.Release();
            }
        }

        private async Task PurgeGatedTableAsync(string tableName, Func<DbContext, CancellationToken, Task<long>> delete,
            CancellationToken token)
        {
            using var scope = SamplerScope.Start($"{tableName}Purge", Dns.GetHostName());
            using var run = context.Services.BackgroundJobs.Register($"Purge:{tableName}").Start();

            var connectionString = context.Services.DynamicEnvironment.AppSettings("PurgeConnectionString")
                                   ?? context.Services.DynamicEnvironment.AppSettings("ConnectionString");

            var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, context.Services.Log);

            try
            {
                var deleted = await delete(dbContext, token).ConfigureAwait(false);

                run.Items(deleted);

                if (deleted == 0)
                {
                    scope.Skipped();
                    run.Skipped();
                }
                else
                {
                    scope.Rows((int)Math.Min(deleted, int.MaxValue));
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                scope.Error(ex);
                run.Failed(ex);

                context.Services.Log.Error(
                    $"InfrastructureHealthMetricsPurgeStarter: An error purging {tableName} has been observed as {ex}.");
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
    }
}