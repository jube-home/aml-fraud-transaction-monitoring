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

using System.ComponentModel;
using System.Globalization;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Query.GetProcessHiddenCaseIdsQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.ProcessMap;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessTask;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ProcessMap
{
    public sealed class ProcessMapService
    {
        public const int ViewPermission = 82;
        public const int MaximumCases = 200;
        private const short RunningState = 1;

        private static readonly int[] permissions = [ViewPermission];

        private static readonly Dictionary<short, string> decisionNames = new()
        {
            [0] = ProcessMapResources.DecisionStart,
            [1] = ProcessMapResources.DecisionClose,
            [2] = ProcessMapResources.DecisionStatus,
            [3] = ProcessMapResources.DecisionReopen,
            [4] = ProcessMapResources.DecisionReleaseHold,
            [5] = ProcessMapResources.DecisionRefuseHold,
            [6] = ProcessMapResources.DecisionSubmitForm,
            [7] = ProcessMapResources.DecisionRunMacro,
            [8] = ProcessMapResources.DecisionAddNote,
            [9] = ProcessMapResources.DecisionApproveChange
        };

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IProcessEngine? engine;
        private readonly IStringLocalizer strings;
        private readonly IStringLocalizerFactory stringLocalizerFactory;
        private readonly IProcessTenantMapper? tenantMapper;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessMapService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, IStringLocalizerFactory stringLocalizerFactory, IProcessEngine? engine,
            IProcessTenantMapper? tenantMapper)
        {
            this.userName = userName;
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.stringLocalizerFactory = stringLocalizerFactory;
            this.engine = engine;
            this.tenantMapper = tenantMapper;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<ProcessMapService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IProcessEngine? engine = null, IProcessTenantMapper? tenantMapper = null,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), engine, tenantMapper, token);
        }

        internal static async Task<ProcessMapService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            IProcessEngine? engine = null, IProcessTenantMapper? tenantMapper = null,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ProcessMapResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ProcessMap.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessMapResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessMap.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessMapResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessMapService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation, log,
                auditLog,
                serviceChangeBus, strings, stringLocalizerFactory, engine, tenantMapper);
        }

        [Description("Returns the process map of the caller's tenant as data: the Models, Case Workflows, " +
                     "statuses, forms, macros, actions and hooks that start a process, the processes they start, " +
                     "and the lines between them. Each node carries the instances running now and started in the " +
                     "last 24 hours; the hosts list is the same content as a table, one row per thing that starts a " +
                     "process. Leave the model out for every Model, or name one Model to see only its part. " +
                     "Nothing for a Model with no process attached or in another tenant (empty nodes and hosts). " +
                     "Read-only; the drawn picture is not returned.")]
        [ServiceOperation("ProcessMapGet", OperationKind.Read, Idempotent = true)]
        public Task<ProcessMapDto> GetAsync(
            [Description("Optional Guid of one Model, as listed by EntityAnalysisModelList, to show only that " +
                         "Model's part of the map. Leave it out for the whole tenant.")]
            Guid? modelGuid = null,
            CancellationToken token = default)
        {
            return BuildAsync("Get", modelGuid, null, token);
        }

        [Description("Returns the process map of one Case Workflow as data: its statuses, forms, macros, actions " +
                     "and hooks that start a process, the processes they start, and the lines between them, with " +
                     "the instances running now and started in the last 24 hours for each process. Use it to " +
                     "answer what happens, and who or what starts it, when a case moves through one workflow. " +
                     "Empty nodes and hosts when the Case Workflow is unknown or belongs to another tenant. " +
                     "Read-only; the drawn picture is not returned.")]
        [ServiceOperation("ProcessMapGetByCaseWorkflowGuid", OperationKind.Read, Idempotent = true)]
        public Task<ProcessMapDto> GetByCaseWorkflowGuidAsync(
            [Description("Guid of the Case Workflow, as listed by CaseWorkflowList.")]
            Guid caseWorkflowGuid,
            CancellationToken token = default)
        {
            return BuildAsync("GetByCaseWorkflowGuid", null, caseWorkflowGuid, token);
        }

        [Description("For each case id asked about, says how many process instances are running for the case that " +
                     "the caller may see and whether one of them waits on a process task the caller can take. A " +
                     "case the caller's roles cannot see shows no running instances and nothing waiting, so " +
                     "nothing about it is revealed. At most 200 case ids; more is refused. Read-only, in the " +
                     "caller's tenant.")]
        [ServiceOperation("ProcessMapListCaseStates", OperationKind.Read, Idempotent = true)]
        public async Task<List<ProcessMapCaseStateDto>> ListCaseStatesAsync(
            [Description("Numeric identifiers of the cases to report on, from CaseList or CaseSearchRun, at most " +
                         "200, for example [1021, 1022].")]
            List<int> caseIds,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caseIds);

            return await CaseStatesAsync([.. caseIds.Distinct()], await WaitingOnCallerAsync(token)
                .ConfigureAwait(false), token).ConfigureAwait(false);
        }

        private async Task<HashSet<int>> WaitingOnCallerAsync(CancellationToken token)
        {
            if (engine is null || tenantMapper is null)
            {
                return [];
            }

            try
            {
                var tasks = await (await ProcessTaskService.CreateAsync(dbContext, userName, log,
                        stringLocalizerFactory, serviceChangeBus, engine, tenantMapper, token).ConfigureAwait(false))
                    .ListAsync(token).ConfigureAwait(false);

                return [.. tasks.Where(t => t.CaseId is not null).Select(t => t.CaseId!.Value)];
            }
            catch (Exception e) when (e is ForbiddenException or InvalidOperationException or ProcessEngineException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessMap.ListCaseStates: tasks not available ({e.GetType().Name}).");
                }

                return [];
            }
        }

        private async Task<ProcessMapDto> BuildAsync(string operation, Guid? modelGuid, Guid? caseWorkflowGuid,
            CancellationToken token)
        {
            using var op = OperationScope.Start("ProcessMap", operation, userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted($"ProcessMap.{operation}");

                var models = (await new EntityAnalysisModelRepository(dbContext, tenantRegistryId).GetAsync(token)
                        .ConfigureAwait(false))
                    .Where(w => modelGuid == null || w.Guid == modelGuid)
                    .Select(s => new { s.Id, s.Guid, s.Name }).ToList();

                var modelIds = models.Select(m => m.Id).ToList();

                var workflows = (await new CaseWorkflowRepository(dbContext, tenantRegistryId)
                        .GetByEntityAnalysisModelIdsAsync(modelIds, token).ConfigureAwait(false))
                    .Select(s => new { s.Id, s.Guid, s.Name, s.EntityAnalysisModelId })
                    .Where(w => caseWorkflowGuid == null || w.Guid == caseWorkflowGuid).ToList();

                if (caseWorkflowGuid is not null)
                {
                    models = [.. models.Where(m => workflows.Any(w => w.EntityAnalysisModelId == m.Id))];
                }

                var workflowIds = workflows.Select(w => w.Id).ToList();

                List<(ProcessMapKind Kind, short EntityKind, Guid Guid, string Name, int WorkflowId)> children =
                [
                    .. (await new CaseWorkflowFormRepository(dbContext, tenantRegistryId)
                        .GetByCaseWorkflowIdsAsync(workflowIds, token).ConfigureAwait(false))
                    .Select(s => new { s.Guid, s.Name, Workflow = s.CaseWorkflowId!.Value })
                    .Select(row => (ProcessMapKind.Form, (short)ProcessBindingEntityKind.Form, row.Guid, row.Name,
                        row.Workflow)),
                    .. (await new CaseWorkflowMacroRepository(dbContext, tenantRegistryId)
                        .GetByCaseWorkflowIdsAsync(workflowIds, token).ConfigureAwait(false))
                    .Select(s => new { s.Guid, s.Name, Workflow = s.CaseWorkflowId!.Value })
                    .Select(row => (ProcessMapKind.Macro, (short)ProcessBindingEntityKind.Macro, row.Guid, row.Name,
                        row.Workflow)),
                    .. (await new CaseWorkflowStatusRepository(dbContext, tenantRegistryId)
                        .GetByCaseWorkflowIdsAsync(workflowIds, token).ConfigureAwait(false))
                    .Select(s => new { s.Guid, s.Name, Workflow = s.CaseWorkflowId!.Value })
                    .Select(row => (ProcessMapKind.Status, (short)ProcessBindingEntityKind.Status, row.Guid, row.Name,
                        row.Workflow)),
                    .. (await new CaseWorkflowActionRepository(dbContext, tenantRegistryId)
                        .GetByCaseWorkflowIdsAsync(workflowIds, token).ConfigureAwait(false))
                    .Select(s => new { s.Guid, s.Name, Workflow = s.CaseWorkflowId!.Value })
                    .Select(row => (ProcessMapKind.Action, (short)ProcessBindingEntityKind.Action, row.Guid, row.Name,
                        row.Workflow))
                ];

                var bindings = await new ProcessBindingRepository(dbContext, tenantRegistryId, userName)
                    .ListAsync(token)
                    .ConfigureAwait(false);

                var hooks = await new ProcessHookRepository(dbContext, tenantRegistryId, userName).ListAsync(token)
                    .ConfigureAwait(false);

                var names = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, string.Empty)
                    .GetNamesByDefinitionKeysAsync(
                        [.. bindings.Select(b => b.DefinitionKey).Concat(hooks.Select(h => h.DefinitionKey))],
                        token).ConfigureAwait(false);

                var since = DateTime.UtcNow.AddHours(-24);

                var instances = new ProcessInstanceRepository(dbContext, tenantRegistryId);

                var recent = await instances.CountByDefinitionKeyCreatedDateSinceAsync(since, token)
                    .ConfigureAwait(false);

                var recentRunning = await instances
                    .CountByDefinitionKeyStateIdCreatedDateSinceAsync(RunningState, since, token).ConfigureAwait(false);

                var runs = recent.ToDictionary(r => r.Key,
                    r => (Runs: r.Value, Running: recentRunning.GetValueOrDefault(r.Key)),
                    StringComparer.Ordinal);

                var running = await instances.CountByDefinitionKeyStateIdAsync(RunningState, token)
                    .ConfigureAwait(false);

                var nodes = new Dictionary<string, ProcessMapNodeDto>(StringComparer.Ordinal);
                var edges = new List<ProcessMapEdgeDto>();
                var hosts = new List<ProcessMapHostDto>();

                foreach (var model in models)
                {
                    var modelId = $"model:{model.Guid}";
                    var modelBindings = bindings.Where(b => caseWorkflowGuid == null
                                                            && b.EntityKindId == (short)ProcessBindingEntityKind.Model
                                                            && b.EntityGuid == model.Guid).ToList();

                    var releaseHooks = new List<(Guid Guid, string Name)>();

                    if (caseWorkflowGuid is null && bindings.Any(b =>
                            b.EntityKindId == (short)ProcessBindingEntityKind.ReleaseHook))
                    {
                        releaseHooks.AddRange((await new EntityAnalysisModelReleaseHookRepository(dbContext,
                                    tenantRegistryId)
                                .GetByEntityAnalysisModelIdOrderByIdAsync(model.Id, token: token).ConfigureAwait(false))
                            .Where(h => bindings.Any(b =>
                                b.EntityKindId == (short)ProcessBindingEntityKind.ReleaseHook &&
                                b.EntityGuid == h.Guid))
                            .Select(h => (h.Guid, h.Name)));
                    }

                    if (workflows.All(w => w.EntityAnalysisModelId != model.Id) && modelBindings.Count == 0
                        && releaseHooks.Count == 0 && modelGuid is null)
                    {
                        continue;
                    }

                    if (caseWorkflowGuid is null)
                    {
                        nodes[modelId] = new ProcessMapNodeDto(modelId, (int)ProcessMapKind.Model, model.Name, null,
                            true, 0, 0);
                    }

                    foreach (var binding in modelBindings)
                    {
                        Process(binding.DefinitionKey, modelId, Decision(binding.DecisionKindId), binding.Enabled);
                        hosts.Add(new ProcessMapHostDto((int)ProcessMapKind.Model, model.Name, null,
                            Decision(binding.DecisionKindId),
                            binding.DefinitionKey, binding.Enabled, RunsOf(binding.DefinitionKey).Running,
                            RunsOf(binding.DefinitionKey).Runs));
                    }

                    foreach (var releaseHook in releaseHooks)
                    {
                        var releaseHookId = $"releasehook:{releaseHook.Guid}";

                        nodes[releaseHookId] = new ProcessMapNodeDto(releaseHookId, (int)ProcessMapKind.ReleaseHook,
                            releaseHook.Name, null, true, 0, 0);
                        edges.Add(new ProcessMapEdgeDto(modelId, releaseHookId, null));

                        foreach (var binding in bindings.Where(b =>
                                     b.EntityKindId == (short)ProcessBindingEntityKind.ReleaseHook
                                     && b.EntityGuid == releaseHook.Guid))
                        {
                            Process(binding.DefinitionKey, releaseHookId, Decision(binding.DecisionKindId),
                                binding.Enabled);
                            hosts.Add(new ProcessMapHostDto((int)ProcessMapKind.ReleaseHook, releaseHook.Name, null,
                                Decision(binding.DecisionKindId), binding.DefinitionKey, binding.Enabled,
                                RunsOf(binding.DefinitionKey).Running, RunsOf(binding.DefinitionKey).Runs));
                        }
                    }

                    foreach (var workflow in workflows.Where(w => w.EntityAnalysisModelId == model.Id))
                    {
                        var workflowId = $"workflow:{workflow.Id}";

                        nodes[workflowId] = new ProcessMapNodeDto(workflowId, (int)ProcessMapKind.Workflow,
                            workflow.Name, null, true, 0, 0);

                        if (caseWorkflowGuid is null)
                        {
                            edges.Add(new ProcessMapEdgeDto(modelId, workflowId, null));
                        }

                        foreach (var binding in bindings.Where(b =>
                                     b.EntityKindId == (short)ProcessBindingEntityKind.Workflow
                                     && b.EntityGuid == workflow.Guid))
                        {
                            Process(binding.DefinitionKey, workflowId, Decision(binding.DecisionKindId),
                                binding.Enabled);
                            hosts.Add(new ProcessMapHostDto((int)ProcessMapKind.Workflow, workflow.Name, workflow.Name,
                                Decision(binding.DecisionKindId), binding.DefinitionKey, binding.Enabled,
                                RunsOf(binding.DefinitionKey).Running, RunsOf(binding.DefinitionKey).Runs));
                        }

                        foreach (var child in children.Where(c => c.WorkflowId == workflow.Id))
                        {
                            var matched = bindings.Where(b => b.EntityKindId == child.EntityKind
                                                              && b.EntityGuid == child.Guid).ToList();

                            var childId = $"{child.Kind.ToString().ToLowerInvariant()}:{child.Guid}";

                            nodes[childId] =
                                new ProcessMapNodeDto(childId, (int)child.Kind, child.Name, null, true, 0, 0);
                            edges.Add(new ProcessMapEdgeDto(workflowId, childId, null));

                            foreach (var binding in matched)
                            {
                                Process(binding.DefinitionKey, childId, Decision(binding.DecisionKindId),
                                    binding.Enabled);
                                hosts.Add(new ProcessMapHostDto((int)child.Kind,
                                    child.Name, workflow.Name, Decision(binding.DecisionKindId), binding.DefinitionKey,
                                    binding.Enabled, RunsOf(binding.DefinitionKey).Running,
                                    RunsOf(binding.DefinitionKey).Runs));
                            }
                        }

                        foreach (var hook in hooks.Where(h => h.ScopeId == workflow.Id
                                                              && h.EventKindId <=
                                                              (short)ProcessEventKind.ProcessTaskOverdue))
                        {
                            var hookId = $"hook:{hook.Id}";
                            var eventName = ((ProcessEventKind)hook.EventKindId).ToString();

                            nodes[hookId] = new ProcessMapNodeDto(hookId, (int)ProcessMapKind.Hook, hook.Name,
                                eventName, hook.Enabled, 0, 0);
                            edges.Add(new ProcessMapEdgeDto(workflowId, hookId, null));
                            Process(hook.DefinitionKey, hookId, eventName, hook.Enabled);
                            hosts.Add(new ProcessMapHostDto((int)ProcessMapKind.Hook, hook.Name, workflow.Name,
                                eventName,
                                hook.DefinitionKey, hook.Enabled, RunsOf(hook.DefinitionKey).Running,
                                RunsOf(hook.DefinitionKey).Runs));
                        }
                    }
                }

                return new ProcessMapDto([.. nodes.Values], edges, hosts);

                (int Runs, int Running) RunsOf(string key) =>
                    (runs.GetValueOrDefault(key).Runs, running.GetValueOrDefault(key));

                void Process(string key, string from, string label, bool enabled)
                {
                    var id = $"process:{key}";
                    var (count, live) = RunsOf(key);

                    nodes.TryAdd(id, new ProcessMapNodeDto(id, (int)ProcessMapKind.Process,
                        names.GetValueOrDefault(key) ?? key,
                        names.ContainsKey(key) ? key : null, true, live, count));
                    edges.Add(new ProcessMapEdgeDto(from, id,
                        enabled ? label : string.Format(strings[ProcessMapResources.EdgeOff], label)));
                }

                string Decision(short kind) =>
                    decisionNames.TryGetValue(kind, out var text)
                        ? strings[text]
                        : string.Format(strings[ProcessMapResources.DecisionOther],
                            kind.ToString(CultureInfo.InvariantCulture));
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ProcessMap.{operation}: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public async Task<List<ProcessMapCaseStateDto>> CaseStatesAsync(
            IReadOnlyCollection<int> caseIds, IReadOnlySet<int> waitingOnMe, CancellationToken token = default)
        {
            using var op = OperationScope.Start("ProcessMap", "CaseStates", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("ProcessMap.CaseStates");

                if (caseIds.Count > MaximumCases)
                {
                    throw Invalid("CaseIds", ProcessMapResources.CaseIdsMaxCount, "CaseIdsMaximumCount", MaximumCases);
                }

                var hidden = await new GetProcessHiddenCaseIdsQuery(dbContext, tenantRegistryId, userName)
                    .ExecuteAsync([.. caseIds], token).ConfigureAwait(false);

                var keys = caseIds.Where(id => !hidden.Contains(id))
                    .Select(id => id.ToString(CultureInfo.InvariantCulture)).ToList();

                var counts = await new ProcessInstanceRepository(dbContext, tenantRegistryId)
                    .CountByBusinessKeysStateIdAsync(keys, RunningState, token).ConfigureAwait(false);

                return
                [
                    .. caseIds.Select(id => new ProcessMapCaseStateDto(id,
                        !hidden.Contains(id) &&
                        counts.TryGetValue(id.ToString(CultureInfo.InvariantCulture), out var count)
                            ? count
                            : 0,
                        !hidden.Contains(id) && waitingOnMe.Contains(id)))
                ];
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ProcessMap.CaseStates: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.ActiveUser && permissionValidation.Validate(permissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", permissions)}]");
            }

            throw new ForbiddenException(strings[ProcessMapResources.PermissionDenied], permissions);
        }

        private DtoValidationException Invalid(string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"ProcessMap: validation failed user={userName} props=[{propertyName}] code={errorCode}");
            }

            return new DtoValidationException(new ValidationResult(
            [
                new ValidationFailure(propertyName, string.Format(strings[resourceKey], arguments))
                {
                    ErrorCode = errorCode
                }
            ]));
        }
    }
}