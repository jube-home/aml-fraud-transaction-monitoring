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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;

namespace Jube.Test.Process
{
    public sealed class RecordingProcessEngine : IProcessEngine
    {
        private int started;

        public List<StartProcessRequest> Starts { get; } = [];
        public List<(string Message, string BusinessKey)> Correlations { get; } = [];
        public List<ProcessInstanceSummary> Instances { get; } = [];
        public Exception? StartFailure { get; set; }
        public Exception? FindFailure { get; set; }
        public bool CorrelationMatches { get; set; } = true;

        public Task<ProcessInstanceRef> StartAsync(StartProcessRequest request, CancellationToken token = default)
        {
            if (StartFailure is not null)
            {
                throw StartFailure;
            }

            Starts.Add(request);
            var id = $"engine-{Interlocked.Increment(ref started)}";

            Instances.Add(new ProcessInstanceSummary(id, request.DefinitionKey, request.BusinessKey,
                request.TenantId, "ACTIVE", DateTimeOffset.UtcNow, null, null));

            return Task.FromResult(new ProcessInstanceRef(id, request.DefinitionKey, request.BusinessKey,
                request.TenantId, false));
        }

        public Task<bool> CorrelateMessageAsync(string tenantId, string messageName, string businessKey,
            IReadOnlyDictionary<string, ProcessVariable>? variables, CancellationToken token = default)
        {
            Correlations.Add((messageName, businessKey));

            return Task.FromResult(CorrelationMatches);
        }

        public Task<IReadOnlyList<ProcessInstanceSummary>> FindInstancesAsync(string tenantId, string? businessKey,
            string? definitionKey, int maxResults, CancellationToken token = default)
        {
            if (FindFailure is not null)
            {
                throw FindFailure;
            }

            IReadOnlyList<ProcessInstanceSummary> found =
            [
                .. Instances.Where(i => i.TenantId == tenantId
                                        && (businessKey is null || i.BusinessKey == businessKey)
                                        && (definitionKey is null || i.DefinitionKey == definitionKey))
                    .Take(maxResults)
            ];

            return Task.FromResult(found);
        }

        public int VariableLookups { get; private set; }

        public Task<string?> FindInstanceIdByVariableAsync(string tenantId, string? definitionKey, string variableName,
            string variableValue, CancellationToken token = default)
        {
            VariableLookups++;

            if (FindFailure is not null)
            {
                throw FindFailure;
            }

            var held = Variables.TryGetValue(variableName, out var variable) && variable.Raw == variableValue;

            return Task.FromResult(held
                ? Instances.FirstOrDefault(i => i.TenantId == tenantId
                                                && (definitionKey is null || i.DefinitionKey == definitionKey))?.Id
                : null);
        }

        public Task<int> CountUnfinishedInstancesAsync(string tenantId, string definitionKey,
            CancellationToken token = default)
        {
            if (FindFailure is not null)
            {
                throw FindFailure;
            }

            return Task.FromResult(Instances.Count(i => i.TenantId == tenantId && i.DefinitionKey == definitionKey
                                                                               && string.Equals(i.State, "ACTIVE",
                                                                                   StringComparison
                                                                                       .OrdinalIgnoreCase)));
        }

        public EngineHealth Health { get; set; } = new(true, true, "3.2.0-test", null);
        public bool HealthThrows { get; set; }
        public IReadOnlyCollection<string>? LastTopics { get; private set; }

        public Task<EngineHealth> CheckHealthAsync(CancellationToken token = default)
        {
            return HealthThrows
                ? throw new ProcessEngineUnavailableException("down")
                : Task.FromResult(Health);
        }

        public Task<DeploymentResult> DeployAsync(GuardedDefinition definition, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<DeployedDefinition>> ListDefinitionsAsync(
            string tenantId, string? key, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<string> GetDefinitionXmlAsync(string definitionId, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task SuspendDefinitionAsync(string tenantId, string key, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<ActivityHistoryItem>> GetActivityHistoryAsync(
            string processInstanceId, CancellationToken token = default)
        {
            return Task.FromResult<IReadOnlyList<ActivityHistoryItem>>([.. Activities]);
        }

        public Task<IReadOnlyList<ProcessIncident>> GetIncidentsAsync(
            string processInstanceId, CancellationToken token = default)
        {
            return Task.FromResult<IReadOnlyList<ProcessIncident>>([.. Incidents]);
        }

        public List<(string TaskId, int Retries)> RetrySets { get; } = [];
        public Dictionary<string, ProcessVariable> Variables { get; } = [];
        public List<ProcessIncident> Incidents { get; } = [];
        public List<ActivityHistoryItem> Activities { get; } = [];

        public Task<IReadOnlyDictionary<string, ProcessVariable>> GetVariablesAsync(
            string processInstanceId, int maxResults, CancellationToken token = default)
        {
            return Task.FromResult<IReadOnlyDictionary<string, ProcessVariable>>(Variables);
        }

        public EngineLoad Load { get; set; } = new(0, 0, 0, []);

        public Task<EngineLoad> GetLoadAsync(
            string tenantId, IReadOnlyCollection<string> topics, CancellationToken token = default)
        {
            if (FindFailure is not null)
            {
                throw FindFailure;
            }

            LastTopics = topics;

            return Task.FromResult(Load);
        }

        public Task SetExternalTaskRetriesAsync(string externalTaskId, int retries, CancellationToken token = default)
        {
            RetrySets.Add((externalTaskId, retries));

            return Task.CompletedTask;
        }

        public List<(ProcessTask Task, string Group)> Tasks { get; } = [];

        public List<(string TaskId, IReadOnlyDictionary<string, ProcessVariable>? Variables)> CompletedTasks { get; } =
            [];

        public int CompleteTaskFailures { get; set; }

        public Task<IReadOnlyList<ProcessTask>> ListTasksAsync(string tenantId,
            IReadOnlyCollection<string> candidateGroups, string? businessKey, int maxResults,
            CancellationToken token = default)
        {
            IReadOnlyList<ProcessTask> found =
            [
                .. Tasks.Where(t => t.Task.TenantId == tenantId && candidateGroups.Contains(t.Group)
                                                                && CompletedTasks.All(c => c.TaskId != t.Task.Id))
                    .Select(t => t.Task).Take(maxResults)
            ];

            return Task.FromResult(found);
        }

        public Exception? OpenTaskFailure { get; set; }

        public Task<IReadOnlyList<ProcessTask>> ListOpenTasksAsync(string tenantId, string businessKey,
            int maxResults, CancellationToken token = default)
        {
            if (OpenTaskFailure is not null)
            {
                throw OpenTaskFailure;
            }

            IReadOnlyList<ProcessTask> found =
            [
                .. Tasks.Where(t => t.Task.TenantId == tenantId
                                    && CompletedTasks.All(c => c.TaskId != t.Task.Id)
                                    && Instances.Any(i => i.Id == t.Task.ProcessInstanceId
                                                          && i.BusinessKey == businessKey && i.State == "ACTIVE"))
                    .Select(t => t.Task).Take(maxResults)
            ];

            return Task.FromResult(found);
        }

        public Task<IReadOnlyList<ProcessTask>> ListAssignedTasksAsync(string tenantId,
            IReadOnlyCollection<string> assignees, int maxResults, CancellationToken token = default)
        {
            IReadOnlyList<ProcessTask> found =
            [
                .. Tasks.Where(t => t.Task.TenantId == tenantId && t.Task.Assignee is not null
                                                                && assignees.Contains(t.Task.Assignee)
                                                                && CompletedTasks.All(c => c.TaskId != t.Task.Id))
                    .Select(t => t.Task).Take(maxResults)
            ];

            return Task.FromResult(found);
        }

        public List<(string TaskId, string? UserId)> Claims { get; } = [];
        public Exception? ClaimFailure { get; set; }

        public Task ClaimTaskAsync(string taskId, string userId, CancellationToken token = default)
        {
            if (ClaimFailure is not null)
            {
                throw ClaimFailure;
            }

            Reassign(taskId, userId);
            Claims.Add((taskId, userId));

            return Task.CompletedTask;
        }

        public Task UnclaimTaskAsync(string taskId, CancellationToken token = default)
        {
            Reassign(taskId, null);
            Claims.Add((taskId, null));

            return Task.CompletedTask;
        }

        public List<(string InstanceId, string Reason)> Cancellations { get; } = [];

        public List<(string Tenant, IReadOnlyCollection<string> Ids)> Erasures { get; } = [];
        public Exception? EraseFailure { get; set; }

        public Task<int> EraseInstancesAsync(string tenantId, IReadOnlyCollection<string> processInstanceIds,
            CancellationToken token = default)
        {
            if (EraseFailure is not null)
            {
                throw EraseFailure;
            }

            Erasures.Add((tenantId, processInstanceIds));

            return Task.FromResult(processInstanceIds.Count);
        }

        public Task CancelInstanceAsync(string processInstanceId, string reason, CancellationToken token = default)
        {
            Cancellations.Add((processInstanceId, reason));

            return Task.CompletedTask;
        }

        private void Reassign(string taskId, string? userId)
        {
            var index = Tasks.FindIndex(t => t.Task.Id == taskId);

            if (index >= 0)
            {
                Tasks[index] = (Tasks[index].Task with { Assignee = userId }, Tasks[index].Group);
            }
        }

        public Task CompleteTaskAsync(string taskId, IReadOnlyDictionary<string, ProcessVariable>? variables,
            CancellationToken token = default)
        {
            if (CompleteTaskFailures > 0)
            {
                CompleteTaskFailures--;

                throw new ProcessEngineUnavailableException("down");
            }

            CompletedTasks.Add((taskId, variables));

            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<IReadOnlyDictionary<string, ProcessVariable>>> EvaluateDecisionAsync(
            string tenantId, string decisionKey, IReadOnlyDictionary<string, ProcessVariable> variables,
            CancellationToken token = default)
        {
            if (StandaloneHistoryId is not null)
            {
                DecisionHistory.Add(new DecisionEvaluation(StandaloneHistoryId, decisionKey, 1, tenantId, null, null,
                    DateTimeOffset.UtcNow, null,
                    [.. variables.Select(v => new DecisionInput(v.Key, v.Value.Type.ToString(), v.Value.Raw))],
                    [new DecisionOutput("rule-a", "queue", "String", "senior")]));
            }

            return Task.FromResult<IReadOnlyList<IReadOnlyDictionary<string, ProcessVariable>>>(StandaloneResult);
        }

        public List<IReadOnlyDictionary<string, ProcessVariable>> StandaloneResult { get; set; } = [];

        public string? StandaloneHistoryId { get; set; }

        public List<DecisionEvaluation> DecisionHistory { get; } = [];

        public List<string> DeletedDecisionHistory { get; } = [];

        public int DeleteDecisionHistoryFailures { get; set; }

        public Task<IReadOnlyList<DecisionEvaluation>> ListDecisionHistoryAsync(
            string? tenantId, string? decisionKey, DateTimeOffset? evaluatedAfter, int maxResults,
            CancellationToken token = default)
        {
            return Task.FromResult<IReadOnlyList<DecisionEvaluation>>([
                .. DecisionHistory
                    .Where(w => MatchesFilter(tenantId, w.TenantId)
                                && MatchesFilter(decisionKey, w.DecisionKey)
                                && (evaluatedAfter is null || w.Evaluated > evaluatedAfter))
                    .OrderBy(o => o.Evaluated).Take(maxResults)
            ]);
        }

        private static bool MatchesFilter(string? filter, string? actual)
        {
            return filter is null || actual == filter;
        }

        public Task DeleteDecisionHistoryAsync(string decisionInstanceId, CancellationToken token = default)
        {
            if (DeleteDecisionHistoryFailures > 0)
            {
                DeleteDecisionHistoryFailures--;

                throw new ProcessEngineUnavailableException("down");
            }

            DecisionHistory.RemoveAll(w => w.Id == decisionInstanceId);
            DeletedDecisionHistory.Add(decisionInstanceId);

            return Task.CompletedTask;
        }
    }
}