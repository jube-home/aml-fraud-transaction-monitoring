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

using System.Globalization;
using Jube.Data.Context;
using Jube.Data.Query.GetProcessCaseScopeQuery;
using Jube.Data.Repository;
using Jube.Dto.Repository.ProcessMap;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;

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
            [0] = "Starts a process when used",
            [1] = "Decides closing the case",
            [2] = "Decides moving the status",
            [3] = "Decides reopening the case",
            [4] = "Decides releasing a hold",
            [5] = "Decides refusing a hold",
            [6] = "Decides submitting the form",
            [7] = "Decides running the macro",
            [8] = "Decides adding the note",
            [9] = "Decides approving a change"
        };

        private readonly DbContext dbContext;
        private readonly PermissionValidation permissionValidation;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessMapService(
            DbContext dbContext, string userName, int tenantRegistryId, PermissionValidation permissionValidation)
        {
            this.userName = userName;
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static async Task<ProcessMapService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false) ?? throw new NotAuthenticatedException("The request is not authenticated.");

            return new ProcessMapService(dbContext, userName, tenant,
                await PermissionValidation.CreateAsync(dbContext, userName, log, token).ConfigureAwait(false));
        }

        public async Task<ProcessMapDto> GetAsync(Guid? modelGuid, CancellationToken token = default)
        {
            Require();

            var models = await dbContext.EntityAnalysisModel
                .Where(w => w.TenantRegistryId == tenantRegistryId && (w.Deleted == 0 || w.Deleted == null)
                            && (modelGuid == null || w.Guid == modelGuid))
                .Select(s => new { s.Id, s.Guid, s.Name }).ToListAsync(token).ConfigureAwait(false);

            var modelIds = models.Select(m => m.Id).ToList();

            var workflows = await dbContext.CaseWorkflow
                .Where(w => w.EntityAnalysisModelId != null && modelIds.Contains(w.EntityAnalysisModelId.Value)
                            && (w.Deleted == 0 || w.Deleted == null))
                .Select(s => new { s.Id, s.Guid, s.Name, s.EntityAnalysisModelId }).ToListAsync(token)
                .ConfigureAwait(false);

            var workflowIds = workflows.Select(w => w.Id).ToList();

            var children = new List<(string Kind, short EntityKind, Guid Guid, string Name, int WorkflowId)>();

            foreach (var row in await dbContext.CaseWorkflowForm
                         .Where(w => w.CaseWorkflowId != null && workflowIds.Contains(w.CaseWorkflowId.Value)
                                     && (w.Deleted == 0 || w.Deleted == null))
                         .Select(s => new { s.Guid, s.Name, Workflow = s.CaseWorkflowId!.Value })
                         .ToListAsync(token).ConfigureAwait(false))
            {
                children.Add(("form", (short)ProcessBindingEntityKind.Form, row.Guid, row.Name, row.Workflow));
            }

            foreach (var row in await dbContext.CaseWorkflowMacro
                         .Where(w => w.CaseWorkflowId != null && workflowIds.Contains(w.CaseWorkflowId.Value)
                                     && (w.Deleted == 0 || w.Deleted == null))
                         .Select(s => new { s.Guid, s.Name, Workflow = s.CaseWorkflowId!.Value })
                         .ToListAsync(token).ConfigureAwait(false))
            {
                children.Add(("macro", (short)ProcessBindingEntityKind.Macro, row.Guid, row.Name, row.Workflow));
            }

            foreach (var row in await dbContext.CaseWorkflowStatus
                         .Where(w => w.CaseWorkflowId != null && workflowIds.Contains(w.CaseWorkflowId.Value)
                                     && (w.Deleted == 0 || w.Deleted == null))
                         .Select(s => new { s.Guid, s.Name, Workflow = s.CaseWorkflowId!.Value })
                         .ToListAsync(token).ConfigureAwait(false))
            {
                children.Add(("status", (short)ProcessBindingEntityKind.Status, row.Guid, row.Name, row.Workflow));
            }

            foreach (var row in await dbContext.CaseWorkflowAction
                         .Where(w => w.CaseWorkflowId != null && workflowIds.Contains(w.CaseWorkflowId.Value)
                                     && (w.Deleted == 0 || w.Deleted == null))
                         .Select(s => new { s.Guid, s.Name, Workflow = s.CaseWorkflowId!.Value })
                         .ToListAsync(token).ConfigureAwait(false))
            {
                children.Add(("action", (short)ProcessBindingEntityKind.Action, row.Guid, row.Name, row.Workflow));
            }

            var bindings = await dbContext.ProcessBinding.Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .ToListAsync(token).ConfigureAwait(false);

            var hooks = await dbContext.ProcessHook.Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .ToListAsync(token).ConfigureAwait(false);

            var names = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, string.Empty)
                .NamesByKeysAsync([.. bindings.Select(b => b.DefinitionKey).Concat(hooks.Select(h => h.DefinitionKey))],
                    token).ConfigureAwait(false);

            var since = DateTime.UtcNow.AddHours(-24);

            var runs = (await dbContext.ProcessInstance
                    .Where(w => w.TenantRegistryId == tenantRegistryId && w.CreatedDate >= since)
                    .GroupBy(g => g.DefinitionKey)
                    .Select(s => new { Key = s.Key, Runs = s.Count(), Running = s.Count(c => c.StateId == RunningState) })
                    .ToListAsync(token).ConfigureAwait(false))
                .ToDictionary(r => r.Key, r => (r.Runs, r.Running), StringComparer.Ordinal);

            var running = (await dbContext.ProcessInstance
                    .Where(w => w.TenantRegistryId == tenantRegistryId && w.StateId == RunningState)
                    .GroupBy(g => g.DefinitionKey).Select(s => new { Key = s.Key, Running = s.Count() })
                    .ToListAsync(token).ConfigureAwait(false))
                .ToDictionary(r => r.Key, r => r.Running, StringComparer.Ordinal);

            var nodes = new Dictionary<string, ProcessMapNodeDto>(StringComparer.Ordinal);
            var edges = new List<ProcessMapEdgeDto>();
            var hosts = new List<ProcessMapHostDto>();

            (int Runs, int Running) RunsOf(string key) =>
                (runs.TryGetValue(key, out var r) ? r.Runs : 0, running.TryGetValue(key, out var live) ? live : 0);

            void Process(string key, string from, string label, bool enabled)
            {
                var id = $"process:{key}";
                var (count, live) = RunsOf(key);

                nodes.TryAdd(id, new ProcessMapNodeDto(id, "process", names.GetValueOrDefault(key) ?? key,
                    names.ContainsKey(key) ? key : null, true, live, count));
                edges.Add(new ProcessMapEdgeDto(from, id, enabled ? label : $"{label} (off)"));
            }

            string Decision(short kind) =>
                decisionNames.TryGetValue(kind, out var text) ? text : $"Decision {kind.ToString(CultureInfo.InvariantCulture)}";

            foreach (var model in models)
            {
                var modelId = $"model:{model.Guid}";
                var modelBindings = bindings.Where(b => b.EntityKindId == (short)ProcessBindingEntityKind.Model
                                                        && b.EntityGuid == model.Guid).ToList();

                if (workflows.All(w => w.EntityAnalysisModelId != model.Id) && modelBindings.Count == 0
                    && modelGuid is null)
                {
                    continue;
                }

                nodes[modelId] = new ProcessMapNodeDto(modelId, "model", model.Name, null, true, 0, 0);

                foreach (var binding in modelBindings)
                {
                    Process(binding.DefinitionKey, modelId, Decision(binding.DecisionKindId), binding.Enabled);
                    hosts.Add(new ProcessMapHostDto("Model", model.Name, null, Decision(binding.DecisionKindId),
                        binding.DefinitionKey, binding.Enabled, RunsOf(binding.DefinitionKey).Running,
                        RunsOf(binding.DefinitionKey).Runs));
                }

                foreach (var workflow in workflows.Where(w => w.EntityAnalysisModelId == model.Id))
                {
                    var workflowId = $"workflow:{workflow.Id}";

                    nodes[workflowId] = new ProcessMapNodeDto(workflowId, "workflow", workflow.Name, null, true, 0, 0);
                    edges.Add(new ProcessMapEdgeDto(modelId, workflowId, null));

                    foreach (var binding in bindings.Where(b => b.EntityKindId == (short)ProcessBindingEntityKind.Workflow
                                                                && b.EntityGuid == workflow.Guid))
                    {
                        Process(binding.DefinitionKey, workflowId, Decision(binding.DecisionKindId), binding.Enabled);
                        hosts.Add(new ProcessMapHostDto("Workflow", workflow.Name, workflow.Name,
                            Decision(binding.DecisionKindId), binding.DefinitionKey, binding.Enabled,
                            RunsOf(binding.DefinitionKey).Running, RunsOf(binding.DefinitionKey).Runs));
                    }

                    foreach (var child in children.Where(c => c.WorkflowId == workflow.Id))
                    {
                        var matched = bindings.Where(b => b.EntityKindId == child.EntityKind
                                                          && b.EntityGuid == child.Guid).ToList();

                        var childId = $"{child.Kind}:{child.Guid}";

                        nodes[childId] = new ProcessMapNodeDto(childId, child.Kind, child.Name, null, true, 0, 0);
                        edges.Add(new ProcessMapEdgeDto(workflowId, childId, null));

                        foreach (var binding in matched)
                        {
                            Process(binding.DefinitionKey, childId, Decision(binding.DecisionKindId), binding.Enabled);
                            hosts.Add(new ProcessMapHostDto(char.ToUpperInvariant(child.Kind[0]) + child.Kind[1..],
                                child.Name, workflow.Name, Decision(binding.DecisionKindId), binding.DefinitionKey,
                                binding.Enabled, RunsOf(binding.DefinitionKey).Running,
                                RunsOf(binding.DefinitionKey).Runs));
                        }
                    }

                    foreach (var hook in hooks.Where(h => h.ScopeId == workflow.Id))
                    {
                        var hookId = $"hook:{hook.Id}";
                        var eventName = ((ProcessEventKind)hook.EventKindId).ToString();

                        nodes[hookId] = new ProcessMapNodeDto(hookId, "hook", hook.Name, eventName, hook.Enabled, 0, 0);
                        edges.Add(new ProcessMapEdgeDto(workflowId, hookId, null));
                        Process(hook.DefinitionKey, hookId, eventName, hook.Enabled);
                        hosts.Add(new ProcessMapHostDto("Hook", hook.Name, workflow.Name, eventName,
                            hook.DefinitionKey, hook.Enabled, RunsOf(hook.DefinitionKey).Running,
                            RunsOf(hook.DefinitionKey).Runs));
                    }
                }
            }

            return new ProcessMapDto(nodes.Values.ToList(), edges, hosts);
        }

        public async Task<List<ProcessCaseStateDto>> CaseStatesAsync(
            IReadOnlyCollection<int> caseIds, IReadOnlySet<int> waitingOnMe, CancellationToken token = default)
        {
            Require();

            if (caseIds.Count > MaximumCases)
            {
                throw new ValidationException($"At most {MaximumCases} cases can be asked about at once.");
            }

            var hidden = await new GetProcessCaseScopeQuery(dbContext, tenantRegistryId, userName)
                .HiddenIdsAsync([.. caseIds], token).ConfigureAwait(false);

            var keys = caseIds.Where(id => !hidden.Contains(id)).Select(id => id.ToString(CultureInfo.InvariantCulture)).ToList();

            var counts = (await dbContext.ProcessInstance
                    .Where(w => w.TenantRegistryId == tenantRegistryId && w.StateId == RunningState
                                && keys.Contains(w.BusinessKey))
                    .GroupBy(g => g.BusinessKey).Select(s => new { s.Key, Count = s.Count() })
                    .ToListAsync(token).ConfigureAwait(false))
                .ToDictionary(r => r.Key, r => r.Count, StringComparer.Ordinal);

            return caseIds.Select(id => new ProcessCaseStateDto(id,
                !hidden.Contains(id) && counts.TryGetValue(id.ToString(CultureInfo.InvariantCulture), out var count)
                    ? count
                    : 0,
                !hidden.Contains(id) && waitingOnMe.Contains(id))).ToList();
        }

        private void Require()
        {
            if (!permissionValidation.ActiveUser || !permissionValidation.Validate(permissions))
            {
                throw new ForbiddenException("The permission needed to see how processes are arranged is not held.",
                    permissions);
            }
        }
    }
}
