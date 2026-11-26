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

using Jube.Process.Abstractions.Models;

namespace Jube.Process.Abstractions.Interfaces
{
    public interface IProcessEngine
    {
        Task<EngineHealth> CheckHealthAsync(CancellationToken token = default);

        Task<DeploymentResult> DeployAsync(GuardedDefinition definition, CancellationToken token = default);

        Task<IReadOnlyList<DeployedDefinition>> ListDefinitionsAsync(
            string tenantId, string? key, CancellationToken token = default);

        Task<string> GetDefinitionXmlAsync(string definitionId, CancellationToken token = default);

        Task SuspendDefinitionAsync(string tenantId, string key, CancellationToken token = default);

        Task<ProcessInstanceRef> StartAsync(StartProcessRequest request, CancellationToken token = default);

        Task<bool> CorrelateMessageAsync(
            string tenantId, string messageName, string businessKey,
            IReadOnlyDictionary<string, ProcessVariable>? variables, CancellationToken token = default);

        Task<IReadOnlyList<ProcessInstanceSummary>> FindInstancesAsync(
            string tenantId, string? businessKey, string? definitionKey, int maxResults,
            CancellationToken token = default);

        Task<string?> FindInstanceIdByVariableAsync(
            string tenantId, string? definitionKey, string variableName, string variableValue,
            CancellationToken token = default);

        Task<int> CountUnfinishedInstancesAsync(
            string tenantId, string definitionKey, CancellationToken token = default);

        Task<IReadOnlyList<ActivityHistoryItem>> GetActivityHistoryAsync(
            string processInstanceId, CancellationToken token = default);

        Task<IReadOnlyList<ProcessIncident>> GetIncidentsAsync(
            string processInstanceId, CancellationToken token = default);

        Task<IReadOnlyDictionary<string, ProcessVariable>> GetVariablesAsync(
            string processInstanceId, int maxResults, CancellationToken token = default);

        Task<EngineLoad> GetLoadAsync(
            string tenantId, IReadOnlyCollection<string> topics, CancellationToken token = default);

        Task SetExternalTaskRetriesAsync(string externalTaskId, int retries, CancellationToken token = default);

        Task<IReadOnlyList<ProcessTask>> ListTasksAsync(
            string tenantId, IReadOnlyCollection<string> candidateGroups, string? businessKey, int maxResults,
            CancellationToken token = default);

        Task<IReadOnlyList<ProcessTask>> ListOpenTasksAsync(
            string tenantId, string businessKey, int maxResults, CancellationToken token = default);

        Task<IReadOnlyList<ProcessTask>> ListAssignedTasksAsync(
            string tenantId, IReadOnlyCollection<string> assignees, int maxResults, CancellationToken token = default);

        Task ClaimTaskAsync(string taskId, string userId, CancellationToken token = default);

        Task UnclaimTaskAsync(string taskId, CancellationToken token = default);

        Task CancelInstanceAsync(string processInstanceId, string reason, CancellationToken token = default);

        Task<int> EraseInstancesAsync(
            string tenantId, IReadOnlyCollection<string> processInstanceIds, CancellationToken token = default);

        Task CompleteTaskAsync(
            string taskId, IReadOnlyDictionary<string, ProcessVariable>? variables,
            CancellationToken token = default);

        Task<IReadOnlyList<IReadOnlyDictionary<string, ProcessVariable>>> EvaluateDecisionAsync(
            string tenantId, string decisionKey, IReadOnlyDictionary<string, ProcessVariable> variables,
            CancellationToken token = default);

        Task<IReadOnlyList<DecisionEvaluation>> ListDecisionHistoryAsync(
            string? tenantId, string? decisionKey, DateTimeOffset? evaluatedAfter, int maxResults,
            CancellationToken token = default);

        Task DeleteDecisionHistoryAsync(
            string decisionInstanceId, CancellationToken token = default);
    }
}
