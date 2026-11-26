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
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Test.Process
{
    internal sealed class ProcessDefinitionServiceFakeEngine : IProcessEngine
    {
        private int deployments;

        public bool Fail { get; set; }
        public List<GuardedDefinition> Deployments { get; } = [];
        public List<string> Suspended { get; } = [];
        public List<DeployedDefinition> Listed { get; } = [];

        public Task<DeploymentResult> DeployAsync(GuardedDefinition definition, CancellationToken token = default)
        {
            if (Fail)
            {
                throw new ProcessEngineUnavailableException("The engine is down.");
            }

            Deployments.Add(definition);
            var number = Interlocked.Increment(ref deployments);

            return Task.FromResult(new DeploymentResult($"dep-{number}",
            [
                new DeployedDefinition($"{definition.DefinitionKey}:1:fake", definition.DefinitionKey, 1,
                    $"jube-{definition.TenantRegistryId}", false, definition.Kind)
            ]));
        }

        public Task SuspendDefinitionAsync(string tenantId, string key, CancellationToken token = default)
        {
            Suspended.Add(tenantId + "/" + key);

            return Task.CompletedTask;
        }

        public Task<EngineHealth> CheckHealthAsync(CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<DeployedDefinition>> ListDefinitionsAsync(
            string tenantId, string? key, CancellationToken token = default)
        {
            if (Fail)
            {
                throw new ProcessEngineUnavailableException("The engine is down.");
            }

            return Task.FromResult<IReadOnlyList<DeployedDefinition>>(
                [.. Listed.Where(d => d.TenantId == tenantId && (key is null || d.Key == key))]);
        }

        public Task<string> GetDefinitionXmlAsync(string definitionId, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<ProcessInstanceRef> StartAsync(StartProcessRequest request, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<bool> CorrelateMessageAsync(string tenantId, string messageName, string businessKey,
            IReadOnlyDictionary<string, ProcessVariable>? variables, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<ProcessInstanceSummary>> FindInstancesAsync(string tenantId, string? businessKey,
            string? definitionKey, int maxResults, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<string?> FindInstanceIdByVariableAsync(string tenantId, string? definitionKey, string variableName,
            string variableValue, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<int> CountUnfinishedInstancesAsync(string tenantId, string definitionKey,
            CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<ActivityHistoryItem>> GetActivityHistoryAsync(
            string processInstanceId, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<ProcessIncident>> GetIncidentsAsync(
            string processInstanceId, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyDictionary<string, ProcessVariable>> GetVariablesAsync(
            string processInstanceId, int maxResults, CancellationToken token = default)
        {
            return Task.FromResult<IReadOnlyDictionary<string, ProcessVariable>>(
                new Dictionary<string, ProcessVariable>());
        }

        public Task<EngineLoad> GetLoadAsync(
            string tenantId, IReadOnlyCollection<string> topics, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task SetExternalTaskRetriesAsync(string externalTaskId, int retries, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<ProcessTask>> ListTasksAsync(string tenantId,
            IReadOnlyCollection<string> candidateGroups, string? businessKey, int maxResults,
            CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<ProcessTask>> ListOpenTasksAsync(string tenantId, string businessKey,
            int maxResults, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<ProcessTask>> ListAssignedTasksAsync(string tenantId,
            IReadOnlyCollection<string> assignees, int maxResults, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task ClaimTaskAsync(string taskId, string userId, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task UnclaimTaskAsync(string taskId, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<int> EraseInstancesAsync(string tenantId, IReadOnlyCollection<string> processInstanceIds,
            CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task CancelInstanceAsync(string processInstanceId, string reason, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task CompleteTaskAsync(string taskId, IReadOnlyDictionary<string, ProcessVariable>? variables,
            CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<IReadOnlyDictionary<string, ProcessVariable>>> EvaluateDecisionAsync(
            string tenantId, string decisionKey, IReadOnlyDictionary<string, ProcessVariable> variables,
            CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<DecisionEvaluation>> ListDecisionHistoryAsync(
            string? tenantId, string? decisionKey, DateTimeOffset? evaluatedAfter, int maxResults,
            CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        public Task DeleteDecisionHistoryAsync(string decisionInstanceId, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }
    }
}
