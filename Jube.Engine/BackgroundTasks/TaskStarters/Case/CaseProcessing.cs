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
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Engine.CaseEscalation.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.CaseEscalation;
using Jube.Engine.Helpers;
using Jube.Engine.Observability;
using Jube.Engine.Observability.Models;
using log4net;
using Newtonsoft.Json;
using Jube.Data.Query.GetExistingCasePriorityQuery;
using Jube.Data.Query.MarkCaseChecklistStaleQuery;
using Jube.Data.Query.MarkCaseRiskRecheckQuery;

namespace Jube.Engine.BackgroundTasks.TaskStarters.Case
{
    public static class CaseProcessing
    {
        public static async Task CreateAsync(DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            CreateCase createCase,
            ILog log,
            JsonSerializationHelper jsonSerializationHelper,
            EntityAnalysisModelInstanceEntryPayload payload = null,
            bool throwOnFailure = false,
            CancellationToken token = default)
        {
            var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var warnThresholdMicroseconds =
                    int.Parse(dynamicEnvironment.AppSettings("CaseCreationWarnThresholdMilliseconds")) * 1000L;

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Case Creation: has received a case creation message with case entry GUID of {createCase.EntityAnalysisModelInstanceEntryGuid}.");
                }

                var repositoryCase = new CaseRepository(dbContext);
                var query = new GetExistingCasePriorityQuery(dbContext);

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Case Creation: connection to the database established for case entry GUID of {createCase.EntityAnalysisModelInstanceEntryGuid}.");
                }

                var model = new Data.Poco.Case
                {
                    EntityAnalysisModelInstanceEntryGuid = createCase.EntityAnalysisModelInstanceEntryGuid,
                    CaseWorkflowGuid = createCase.CaseWorkflowGuid,
                    CaseWorkflowStatusGuid = createCase.CaseWorkflowStatusGuid,
                    EntityAnalysisModelActivationRuleGuid = createCase.EntityAnalysisModelActivationRuleGuid,
                    CaseKey = createCase.CaseKey,
                    CaseKeyValue = createCase.CaseKeyValue,
                    Locked = 0,
                    Rating = 0,
                    CreatedDate = DateTime.UtcNow
                };

                if (createCase.SuspendBypass)
                {
                    model.Diary = 1;
                    model.DiaryDate = createCase.SuspendBypassDate;
                    model.ClosedStatusId = 4;
                }
                else
                {
                    model.Diary = 0;
                    model.DiaryDate = createCase.SuspendBypassDate;
                    model.ClosedStatusId = 0;
                    model.DiaryDate = DateTime.UtcNow;
                }

                model.Json = createCase.Json;

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Case Creation: Have created a case creation SQL command with Case Entry GUID of {createCase.EntityAnalysisModelInstanceEntryGuid}, " +
                        $"Case Workflow ID of {createCase.CaseWorkflowGuid}, " +
                        $"Case Workflow Status ID of {createCase.CaseWorkflowStatusGuid}, Case Key of {createCase.CaseKeyValue}, " +
                        $"Case XML Bytes {createCase.Json.Length}");
                }

                var existingCasePriorityLookupStopwatch = Stopwatch.StartNew();

                var existing = await query
                    .ExecuteAsync(model.CaseWorkflowGuid, model.CaseKey, model.CaseKeyValue, token)
                    .ConfigureAwait(false);

                var existingCasePriorityLookupDuration =
                    (long)(existingCasePriorityLookupStopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency));

                CaseCreationStagePerformanceCounters.Instance.Record(
                    nameof(CaseCreationStage.ExistingCasePriorityLookup), existingCasePriorityLookupDuration);

                EngineDiagnostics.CaseCreationStageDuration.Record(existingCasePriorityLookupDuration / 1000.0,
                    new KeyValuePair<string, object>("stage", nameof(CaseCreationStage.ExistingCasePriorityLookup)));

                if (existingCasePriorityLookupDuration >= warnThresholdMicroseconds)
                {
                    CaseCreationWarningCapture.Enqueue(new CaseCreationWarningCaptureRecord(
                        DateTime.UtcNow, createCase.TenantRegistryId, createCase.EntityAnalysisModelInstanceEntryGuid,
                        createCase.CaseWorkflowGuid, createCase.CaseKey, createCase.CaseKeyValue,
                        CaseCreationStage.ExistingCasePriorityLookup, null, existingCasePriorityLookupDuration));

                    EngineDiagnostics.CaseCreationWarnCount.Add(1,
                        new KeyValuePair<string, object>("stage",
                            nameof(CaseCreationStage.ExistingCasePriorityLookup)));
                }

                var repositoryCasesWorkflowsStatus =
                    new CaseWorkflowStatusRepository(dbContext, createCase.TenantRegistryId);

                var workflowStatusLookupAndPersistStopwatch = Stopwatch.StartNew();
                CaseWorkflowStatus finalCasesWorkflowsStatus = null;

                if (existing == null)
                {
                    finalCasesWorkflowsStatus =
                        await repositoryCasesWorkflowsStatus.GetByGuidAsync(model.CaseWorkflowStatusGuid, token)
                            .ConfigureAwait(false);

                    await repositoryCase.InsertAsync(model, token).ConfigureAwait(false);

                    await new CaseStatusTransitionRepository(dbContext).EnterAsync(model.Id, model.CaseWorkflowGuid,
                        model.CaseWorkflowStatusGuid, CaseTransitionEnterReason.Created, null,
                        model.CreatedDate ?? DateTime.UtcNow, token).ConfigureAwait(false);
                }
                else
                {
                    if (existing.EntityAnalysisModelInstanceEntryGuid ==
                        createCase.EntityAnalysisModelInstanceEntryGuid)
                    {
                        log.Warn($"Case Creation: entry {createCase.EntityAnalysisModelInstanceEntryGuid} was " +
                                 $"delivered again and its case already exists, so the status notification and " +
                                 $"HTTP call are not sent again and may not have run the first time. Tenant " +
                                 $"{createCase.TenantRegistryId}, case workflow {createCase.CaseWorkflowGuid}, " +
                                 $"case key {createCase.CaseKey} with value {createCase.CaseKeyValue}, case " +
                                 $"{existing.CaseId}.");
                    }

                    try
                    {
                        await new MarkCaseChecklistStaleQuery(dbContext).ExecuteAsync([existing.CaseId], token)
                            .ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        log.Error($"Case Creation: the checklist of case {existing.CaseId} could not be marked " +
                                  $"stale: {ex}");
                    }

                    try
                    {
                        await new MarkCaseRiskRecheckQuery(dbContext)
                            .ExecuteAsync([existing.CaseId], CaseRiskTrigger.ActivationAttached, token)
                            .ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        log.Error($"Case Creation: the risk of case {existing.CaseId} could not be marked for " +
                                  $"recheck: {ex}");
                    }

                    var existingCasesWorkflowsStatus =
                        await repositoryCasesWorkflowsStatus.GetByGuidAsync(model.CaseWorkflowStatusGuid, token)
                            .ConfigureAwait(false);

                    if (existingCasesWorkflowsStatus == null)
                    {
                        log.Warn($"Case Creation: case workflow status {model.CaseWorkflowStatusGuid} is deleted or " +
                                 $"unknown, so case {existing.CaseId} is not escalated for entry " +
                                 $"{createCase.EntityAnalysisModelInstanceEntryGuid}.");
                    }
                    else if (existingCasesWorkflowsStatus.Priority < existing.Priority)
                    {
                        finalCasesWorkflowsStatus =
                            await repositoryCasesWorkflowsStatus.GetByGuidAsync(model.CaseWorkflowStatusGuid, token)
                                .ConfigureAwait(false);

                        await CaseChecklistBypassSignal.RecordAsync(dbContext, existing.CaseId,
                            CaseChecklistBypassSignal.EscalationActor, token).ConfigureAwait(false);

                        model.Id = existing.CaseId;
                        model.Locked = 0;
                        model.CaseWorkflowStatusGuid = createCase.CaseWorkflowStatusGuid;
                        model.RiskRecheckTriggerId = (byte)CaseRiskTrigger.ActivationAttached;
                        await repositoryCase.UpdateCaseAsync(model, token).ConfigureAwait(false);

                        await new CaseStatusTransitionRepository(dbContext).EnterAsync(model.Id,
                            model.CaseWorkflowGuid, model.CaseWorkflowStatusGuid,
                            CaseTransitionEnterReason.Escalated, null, DateTime.UtcNow, token).ConfigureAwait(false);
                    }
                }

                var workflowStatusLookupAndPersistDuration =
                    (long)(workflowStatusLookupAndPersistStopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency));

                CaseCreationStagePerformanceCounters.Instance.Record(
                    nameof(CaseCreationStage.WorkflowStatusLookupAndPersist), workflowStatusLookupAndPersistDuration);

                EngineDiagnostics.CaseCreationStageDuration.Record(
                    workflowStatusLookupAndPersistDuration / 1000.0,
                    new KeyValuePair<string, object>("stage",
                        nameof(CaseCreationStage.WorkflowStatusLookupAndPersist)));

                if (workflowStatusLookupAndPersistDuration >= warnThresholdMicroseconds)
                {
                    CaseCreationWarningCapture.Enqueue(new CaseCreationWarningCaptureRecord(
                        DateTime.UtcNow, createCase.TenantRegistryId, createCase.EntityAnalysisModelInstanceEntryGuid,
                        createCase.CaseWorkflowGuid, createCase.CaseKey, createCase.CaseKeyValue,
                        CaseCreationStage.WorkflowStatusLookupAndPersist, null,
                        workflowStatusLookupAndPersistDuration));

                    EngineDiagnostics.CaseCreationWarnCount.Add(1,
                        new KeyValuePair<string, object>("stage",
                            nameof(CaseCreationStage.WorkflowStatusLookupAndPersist)));
                }

                var caseBytes = 0;

                if (createCase.Json != null)
                {
                    if (finalCasesWorkflowsStatus != null)
                    {
                        caseBytes = createCase.Json.Length;

                        if (finalCasesWorkflowsStatus.EnableNotification == 1 ||
                            finalCasesWorkflowsStatus.EnableHttpEndpoint == 1)
                        {
                            var context = payload ??
                                          JsonConvert.DeserializeObject<EntityAnalysisModelInstanceEntryPayload>(
                                              createCase.Json,
                                              jsonSerializationHelper.DefaultJsonSerializerSettingsSettings);

                            var dispatch = await CaseStatusNotifier.PrepareAsync(new CaseStatusDispatchRequest(
                                dbContext, createCase.TenantRegistryId, "Case creation", dynamicEnvironment, log,
                                model, finalCasesWorkflowsStatus, context,
                                jsonSerializationHelper.ArchiveJsonSerializer), token);

                            await ReleaseConnectionAsync().ConfigureAwait(false);

                            if (finalCasesWorkflowsStatus.EnableNotification == 1)
                            {
                                var notificationStopwatch = Stopwatch.StartNew();

                                var notificationDestination = await dispatch.NotifyAsync(token);

                                var notificationDuration =
                                    (long)(notificationStopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency));

                                CaseCreationStagePerformanceCounters.Instance.Record(
                                    nameof(CaseCreationStage.Notification), notificationDuration);

                                EngineDiagnostics.CaseCreationStageDuration.Record(notificationDuration / 1000.0,
                                    new KeyValuePair<string, object>("stage",
                                        nameof(CaseCreationStage.Notification)));

                                if (notificationDuration >= warnThresholdMicroseconds)
                                {
                                    CaseCreationWarningCapture.Enqueue(new CaseCreationWarningCaptureRecord(
                                        DateTime.UtcNow, createCase.TenantRegistryId,
                                        createCase.EntityAnalysisModelInstanceEntryGuid, createCase.CaseWorkflowGuid,
                                        createCase.CaseKey, createCase.CaseKeyValue, CaseCreationStage.Notification,
                                        notificationDestination, notificationDuration));

                                    EngineDiagnostics.CaseCreationWarnCount.Add(1,
                                        new KeyValuePair<string, object>("stage",
                                            nameof(CaseCreationStage.Notification)));
                                }
                            }

                            if (finalCasesWorkflowsStatus.EnableHttpEndpoint == 1)
                            {
                                var httpEndpointStopwatch = Stopwatch.StartNew();

                                var endpoint = await dispatch.CallAsync(token);

                                var httpEndpointDuration =
                                    (long)(httpEndpointStopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency));

                                CaseCreationStagePerformanceCounters.Instance.Record(
                                    nameof(CaseCreationStage.HttpEndpoint), httpEndpointDuration);

                                EngineDiagnostics.CaseCreationStageDuration.Record(httpEndpointDuration / 1000.0,
                                    new KeyValuePair<string, object>("stage",
                                        nameof(CaseCreationStage.HttpEndpoint)));

                                if (httpEndpointDuration >= warnThresholdMicroseconds)
                                {
                                    CaseCreationWarningCapture.Enqueue(new CaseCreationWarningCaptureRecord(
                                        DateTime.UtcNow, createCase.TenantRegistryId,
                                        createCase.EntityAnalysisModelInstanceEntryGuid, createCase.CaseWorkflowGuid,
                                        createCase.CaseKey, createCase.CaseKeyValue, CaseCreationStage.HttpEndpoint,
                                        endpoint, httpEndpointDuration));

                                    EngineDiagnostics.CaseCreationWarnCount.Add(1,
                                        new KeyValuePair<string, object>("stage",
                                            nameof(CaseCreationStage.HttpEndpoint)));
                                }
                            }
                        }
                    }
                }

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Case Creation: Executed Case Entry GUID of {createCase.EntityAnalysisModelInstanceEntryGuid}, " +
                        $"Case Workflow ID of {createCase.EntityAnalysisModelInstanceEntryGuid}, " +
                        $"Case Workflow Status ID of {createCase.CaseWorkflowStatusGuid}, " +
                        $"Case Key of {createCase.CaseKeyValue}, " +
                        $"Case JSON Bytes {caseBytes}");
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error($"Case Creation: error processing payload as {ex}.");

                if (throwOnFailure)
                {
                    throw;
                }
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

                if (log.IsInfoEnabled)
                {
                    log.Info("Case Creation: closed the database connection.");
                }
            }

            return;

            async Task ReleaseConnectionAsync()
            {
                await dbContext.CloseAsync().ConfigureAwait(false);
            }
        }
    }
}