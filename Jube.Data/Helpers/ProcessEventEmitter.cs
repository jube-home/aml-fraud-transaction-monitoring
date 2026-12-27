/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetProcessEventRecordedQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using LinqToDB.Async;
using log4net;
using Newtonsoft.Json;

namespace Jube.Data.Helpers
{
    public static class ProcessEventEmitter
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(ProcessEventEmitter));
        private static int enabled;

        public static bool Enabled => Volatile.Read(ref enabled) == 1;

        public static Action Written { get; set; }

        public static void Enable(bool on)
        {
            Volatile.Write(ref enabled, on ? 1 : 0);
        }

        public static async Task WriteAsync(DbContext dbContext, ProcessEvent processEvent,
            CancellationToken token = default)
        {
            if (!ProcessEventCatalogue.IsDeclared(processEvent.Kind))
            {
                throw new ArgumentException($"The event kind {processEvent.Kind} is not declared.",
                    nameof(processEvent));
            }

            if (string.IsNullOrWhiteSpace(processEvent.BusinessKey)
                || processEvent.BusinessKey.Length > ProcessEventCatalogue.MaximumBusinessKeyCharacters)
            {
                throw new ArgumentException(
                    $"The business key must be 1 to {ProcessEventCatalogue.MaximumBusinessKeyCharacters} characters.",
                    nameof(processEvent));
            }

            var allowed = ProcessEventCatalogue.Variables(processEvent.Kind);

            var exposed = processEvent.Variables
                .Where(pair => allowed.Contains(pair.Key, StringComparer.Ordinal))
                .Take(ProcessEventCatalogue.MaximumVariables)
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

            var outboxId = await new ProcessOutboxRepository(dbContext).InsertAsync(new ProcessOutbox
            {
                TenantRegistryId = processEvent.TenantRegistryId,
                EventKindId = (short)processEvent.Kind,
                ScopeId = processEvent.ScopeId,
                BusinessKey = processEvent.BusinessKey,
                VariablesJson = JsonConvert.SerializeObject(exposed),
                Actor = processEvent.Actor,
                OriginProcessInstanceId = processEvent.OriginProcessInstanceId,
                CorrelationId = processEvent.CorrelationId
            }, token);

            await TrackAsync(dbContext, processEvent.TenantRegistryId, processEvent.Kind, processEvent.BusinessKey,
                ProcessEmissionStatus.Recorded, null, outboxId, new
                {
                    kind = processEvent.Kind.ToString(),
                    scopeId = processEvent.ScopeId,
                    businessKey = processEvent.BusinessKey,
                    actor = processEvent.Actor,
                    origin = processEvent.OriginProcessInstanceId,
                    correlationId = processEvent.CorrelationId,
                    variables = exposed
                }, token);

            NotifyWritten();
        }

        private static void NotifyWritten()
        {
            try
            {
                Written?.Invoke();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"Process event: the drain could not be woken ({ex.GetType().Name}).");
            }
        }

        private static async Task TrackAsync(DbContext dbContext, int? tenantRegistryId, ProcessEventKind kind,
            string businessKey, ProcessEmissionStatus status, string reasonCode, long? outboxId, object payload,
            CancellationToken token)
        {
            try
            {
                await new ProcessEmissionRepository(dbContext).InsertAsync(new ProcessEmission
                {
                    TenantRegistryId = tenantRegistryId,
                    EventKindId = (short)kind,
                    BusinessKey = businessKey?.Length > 100 ? businessKey[..100] : businessKey,
                    StatusId = (short)status,
                    OutboxId = outboxId,
                    ReasonCode = reasonCode,
                    EventJson = JsonConvert.SerializeObject(payload)
                }, token);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn($"Process event: the {kind} emission for {businessKey} could not be tracked " +
                         $"({ex.GetType().Name}); status {status}, reason {reasonCode}.");
            }
        }

        public static async Task<(int Id, int? TenantRegistryId)?> ResolveWorkflowAsync(DbContext dbContext,
            Guid caseWorkflowGuid, CancellationToken token = default)
        {
            var found = await (from w in dbContext.CaseWorkflow
                    from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId).DefaultIfEmpty()
                    where w.Guid == caseWorkflowGuid && (w.Deleted == 0 || w.Deleted == null)
                    orderby w.Id descending
                    select new { w.Id, Tenant = w.TenantRegistryId ?? m.TenantRegistryId })
                .FirstOrDefaultAsync(token);

            return found is null ? null : (found.Id, found.Tenant);
        }

        public static async Task EmitCaseStatusEnteredAsync(DbContext dbContext, int caseId,
            Guid caseWorkflowGuid, Guid caseWorkflowStatusGuid, Guid? previousStatusGuid, bool created,
            bool byEngine, bool escalated, string actor, bool reopened = false, CancellationToken token = default)
        {
            if (!Enabled)
            {
                return;
            }

            try
            {
                var workflow = await ResolveWorkflowAsync(dbContext, caseWorkflowGuid, token);

                if (workflow?.TenantRegistryId is null)
                {
                    await TrackAsync(dbContext, null,
                        created ? ProcessEventKind.CaseCreated : ProcessEventKind.CaseStatusChanged, caseId.ToString(),
                        ProcessEmissionStatus.Skipped,
                        "TenantUnresolved", null, new { caseId, actor }, token);

                    return;
                }

                var status = await dbContext.CaseWorkflowStatus
                    .Where(w => w.Guid == caseWorkflowStatusGuid && (w.Deleted == 0 || w.Deleted == null))
                    .OrderByDescending(o => o.Id)
                    .Select(s => new { s.Name, s.Priority })
                    .FirstOrDefaultAsync(token);

                var caseKeyValue = await dbContext.Case.Where(w => w.Id == caseId)
                    .Select(s => s.CaseKeyValue).FirstOrDefaultAsync(token);

                var variables = new Dictionary<string, object>
                {
                    ["caseId"] = (long)caseId,
                    ["caseWorkflowId"] = (long)workflow.Value.Id,
                    ["caseKeyValue"] = caseKeyValue,
                    ["priority"] = status?.Priority is null ? null : (long)status.Priority.Value,
                    ["status"] = status?.Name,
                    ["statusGuid"] = caseWorkflowStatusGuid.ToString()
                };

                if (!created)
                {
                    variables["previousStatus"] = previousStatusGuid is null
                        ? null
                        : await dbContext.CaseWorkflowStatus
                            .Where(w => w.Guid == previousStatusGuid && (w.Deleted == 0 || w.Deleted == null))
                            .OrderByDescending(o => o.Id).Select(s => s.Name).FirstOrDefaultAsync(token);

                    variables["changedByEngine"] = byEngine;
                }

                await WriteAsync(dbContext, new ProcessEvent(workflow.Value.TenantRegistryId!.Value,
                    created ? ProcessEventKind.CaseCreated : ProcessEventKind.CaseStatusChanged, workflow.Value.Id,
                    caseId.ToString(), variables, actor, ProcessEventOrigin.Current, Guid.NewGuid()), token);

                if (reopened)
                {
                    await WriteAsync(dbContext, new ProcessEvent(workflow.Value.TenantRegistryId!.Value,
                        ProcessEventKind.CaseReopened, workflow.Value.Id, caseId.ToString(), variables, actor,
                        ProcessEventOrigin.Current, Guid.NewGuid()), token);
                }

                if (escalated)
                {
                    await WriteAsync(dbContext, new ProcessEvent(workflow.Value.TenantRegistryId!.Value,
                        ProcessEventKind.CaseEscalated, workflow.Value.Id, caseId.ToString(), variables, actor,
                        ProcessEventOrigin.Current, Guid.NewGuid()), token);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn(
                    $"Process event: the status event for case {caseId} could not be recorded ({ex.GetType().Name}).");

                await TrackAsync(dbContext, null,
                    created ? ProcessEventKind.CaseCreated : ProcessEventKind.CaseStatusChanged, caseId.ToString(),
                    ProcessEmissionStatus.Failed,
                    ex.GetType().Name, null, new { caseId, actor }, CancellationToken.None);
            }
        }

        public static async Task EmitCaseActivityAsync(DbContext dbContext, int caseId, ProcessEventKind kind,
            IReadOnlyDictionary<string, object> extra, string actor, CancellationToken token = default)
        {
            if (!Enabled)
            {
                return;
            }

            try
            {
                var found = await dbContext.Case.Where(w => w.Id == caseId)
                    .Select(s => new { s.CaseWorkflowGuid, s.CaseKeyValue }).FirstOrDefaultAsync(token);

                if (found is null)
                {
                    await TrackAsync(dbContext, null, kind, caseId.ToString(), ProcessEmissionStatus.Skipped,
                        "CaseNotFound", null, new { caseId, actor }, token);

                    return;
                }

                var workflow = await ResolveWorkflowAsync(dbContext, found.CaseWorkflowGuid, token);

                if (workflow?.TenantRegistryId is null)
                {
                    await TrackAsync(dbContext, null, kind, caseId.ToString(), ProcessEmissionStatus.Skipped,
                        "TenantUnresolved", null, new { caseId, actor }, token);

                    return;
                }

                var variables = new Dictionary<string, object>
                {
                    ["caseId"] = (long)caseId,
                    ["caseWorkflowId"] = (long)workflow.Value.Id,
                    ["caseKeyValue"] = found.CaseKeyValue
                };

                foreach (var (key, value) in extra)
                {
                    variables[key] = value;
                }

                await WriteAsync(dbContext, new ProcessEvent(workflow.Value.TenantRegistryId!.Value, kind,
                    workflow.Value.Id,
                    caseId.ToString(), variables, actor, ProcessEventOrigin.Current, Guid.NewGuid()), token);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn(
                    $"Process event: the {kind} event for case {caseId} could not be recorded ({ex.GetType().Name}).");

                await TrackAsync(dbContext, null, kind, caseId.ToString(), ProcessEmissionStatus.Failed,
                    ex.GetType().Name, null, new { caseId, actor }, CancellationToken.None);
            }
        }

        public static async Task EmitActivationRuleMatchedAsync(DbContext dbContext, int tenantRegistryId,
            int entityAnalysisModelId, Guid entityAnalysisModelGuid, string entityAnalysisModelName,
            int activationRuleId, Guid activationRuleGuid, string activationRuleName, string processDefinitionKey,
            Guid entityAnalysisModelInstanceEntryGuid, double responseElevation, bool forced,
            DateTime? referenceDate, bool throwOnFailure = false, CancellationToken token = default)
        {
            if (!Enabled)
            {
                return;
            }

            var businessKey = entityAnalysisModelInstanceEntryGuid.ToString();
            var correlationId = ActivationCorrelationId(entityAnalysisModelInstanceEntryGuid, activationRuleGuid,
                processDefinitionKey);

            try
            {
                if (await new GetProcessEventRecordedQuery(dbContext).ExecuteAsync(tenantRegistryId,
                        ProcessEventKind.ActivationRuleMatched, businessKey, correlationId, token))
                {
                    return;
                }

                var variables = new Dictionary<string, object>
                {
                    ["entityAnalysisModelInstanceEntryGuid"] = businessKey,
                    ["entityAnalysisModelId"] = (long)entityAnalysisModelId,
                    ["entityAnalysisModelGuid"] = entityAnalysisModelGuid.ToString(),
                    ["entityAnalysisModelName"] = entityAnalysisModelName,
                    ["activationRuleId"] = (long)activationRuleId,
                    ["activationRuleGuid"] = activationRuleGuid.ToString(),
                    ["activationRuleName"] = activationRuleName,
                    ["processDefinitionKey"] = processDefinitionKey,
                    ["responseElevation"] = responseElevation,
                    ["forced"] = forced,
                    ["referenceDate"] = referenceDate?.ToString("o", CultureInfo.InvariantCulture)
                };

                await WriteAsync(dbContext, new ProcessEvent(tenantRegistryId, ProcessEventKind.ActivationRuleMatched,
                        entityAnalysisModelId, businessKey, variables, null, ProcessEventOrigin.Current, correlationId),
                    token);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn(
                    $"Process event: the {ProcessEventKind.ActivationRuleMatched} event for {businessKey} could not be recorded ({ex.GetType().Name}).");

                if (throwOnFailure)
                {
                    throw;
                }

                await TrackAsync(dbContext, tenantRegistryId, ProcessEventKind.ActivationRuleMatched, businessKey,
                    ProcessEmissionStatus.Failed, ex.GetType().Name, null,
                    new { activationRuleId, entityAnalysisModelId }, CancellationToken.None);
            }
        }

        private static Guid ActivationCorrelationId(Guid entityAnalysisModelInstanceEntryGuid,
            Guid activationRuleGuid, string processDefinitionKey)
        {
            var name = Encoding.UTF8.GetBytes(processDefinitionKey ?? string.Empty);
            var input = new byte[32 + name.Length];

            entityAnalysisModelInstanceEntryGuid.TryWriteBytes(input);
            activationRuleGuid.TryWriteBytes(input.AsSpan(16));
            name.CopyTo(input, 32);

            return new Guid(SHA256.HashData(input).AsSpan(0, 16));
        }

        public static async Task EmitCaseClosedAsync(DbContext dbContext, int caseId, bool byEngine, string actor,
            CancellationToken token = default)
        {
            if (!Enabled)
            {
                return;
            }

            try
            {
                var closed = await dbContext.Case.Where(w => w.Id == caseId)
                    .Select(s => new { s.CaseWorkflowGuid, s.CaseKeyValue, s.ClosedStatusId })
                    .FirstOrDefaultAsync(token);

                if (closed is null)
                {
                    await TrackAsync(dbContext, null, ProcessEventKind.CaseClosed, caseId.ToString(),
                        ProcessEmissionStatus.Skipped,
                        "CaseNotFound", null, new { caseId, actor }, token);

                    return;
                }

                var workflow = await ResolveWorkflowAsync(dbContext, closed.CaseWorkflowGuid, token);

                if (workflow?.TenantRegistryId is null)
                {
                    await TrackAsync(dbContext, null, ProcessEventKind.CaseClosed, caseId.ToString(),
                        ProcessEmissionStatus.Skipped,
                        "TenantUnresolved", null, new { caseId, actor }, token);

                    return;
                }

                await WriteAsync(dbContext, new ProcessEvent(workflow.Value.TenantRegistryId!.Value,
                    ProcessEventKind.CaseClosed, workflow.Value.Id, caseId.ToString(),
                    new Dictionary<string, object>
                    {
                        ["caseId"] = (long)caseId,
                        ["caseWorkflowId"] = (long)workflow.Value.Id,
                        ["caseKeyValue"] = closed.CaseKeyValue,
                        ["closeReason"] = closed.ClosedStatusId is null ? null : (long)closed.ClosedStatusId.Value,
                        ["closedByEngine"] = byEngine
                    }, actor, ProcessEventOrigin.Current, Guid.NewGuid()), token);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn(
                    $"Process event: the closed event for case {caseId} could not be recorded ({ex.GetType().Name}).");

                await TrackAsync(dbContext, null, ProcessEventKind.CaseClosed, caseId.ToString(),
                    ProcessEmissionStatus.Failed,
                    ex.GetType().Name, null, new { caseId, actor }, CancellationToken.None);
            }
        }
    }
}