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

using System.Globalization;
using System.Net.Http.Headers;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Process.Fluxnova
{
    public sealed class FluxnovaProcessEngine(FluxnovaClient client, IProcessTenantMapper tenants) : IProcessEngine
    {
        private const int MaximumEraseDepth = 8;

        public async Task<EngineHealth> CheckHealthAsync(CancellationToken token = default)
        {
            try
            {
                var version = await client.GetAsync("version", token).ConfigureAwait(false);

                return new EngineHealth(true, true, FluxnovaJson.Text(version, "version"), null);
            }
            catch (ProcessEngineAuthenticationException)
            {
                return new EngineHealth(true, false, null, "The engine refused the service credentials.");
            }
            catch (ProcessEngineUnavailableException exception)
            {
                return new EngineHealth(false, false, null, exception.Message);
            }
        }

        public async Task<DeploymentResult> DeployAsync(GuardedDefinition definition, CancellationToken token = default)
        {
            var tenantId = tenants.ToEngineTenantId(definition.TenantRegistryId);
            var extension = definition.Kind == ProcessDefinitionKind.Bpmn ? ".bpmn" : ".dmn";

            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(tenantId + "-" + definition.Name), "deployment-name");
            content.Add(new StringContent(tenantId), "tenant-id");
            content.Add(new StringContent("false"), "deploy-changed-only");
            content.Add(new StringContent("false"), "enable-duplicate-filtering");

            var file = new ByteArrayContent(definition.EngineContent);
            file.Headers.ContentType = new MediaTypeHeaderValue("application/xml");
            content.Add(file, "data", definition.DefinitionKey + extension);

            var response = await client.SendMultipartAsync("deployment/create", content, token).ConfigureAwait(false);

            var deployed = new List<DeployedDefinition>();

            AddDeployed(deployed, response?["deployedProcessDefinitions"], ProcessDefinitionKind.Bpmn);
            AddDeployed(deployed, response?["deployedDecisionDefinitions"], ProcessDefinitionKind.Dmn);

            return new DeploymentResult(FluxnovaJson.Text(response, "id") ?? string.Empty, deployed);
        }

        public async Task<IReadOnlyList<DeployedDefinition>> ListDefinitionsAsync(
            string tenantId, string? key, CancellationToken token = default)
        {
            var query = FluxnovaJson.Query([
                new KeyValuePair<string, string?>("tenantIdIn", tenantId),
                new KeyValuePair<string, string?>("key", key),
                new KeyValuePair<string, string?>("latestVersion", "true")
            ]);

            var response = await client.GetAsync("process-definition" + query, token).ConfigureAwait(false);

            return [.. (response as JArray ?? []).Select(item => ToDefinition(item, ProcessDefinitionKind.Bpmn))];
        }

        public async Task<string> GetDefinitionXmlAsync(string definitionId, CancellationToken token = default)
        {
            var response = await client.GetAsync(
                "process-definition/" + Uri.EscapeDataString(definitionId) + "/xml", token).ConfigureAwait(false);

            return FluxnovaJson.Text(response, "bpmn20Xml") ?? string.Empty;
        }

        public Task SuspendDefinitionAsync(string tenantId, string key, CancellationToken token = default)
        {
            return client.SendAsync(HttpMethod.Put,
                $"process-definition/key/{Uri.EscapeDataString(key)}/tenant-id/{Uri.EscapeDataString(tenantId)}/suspended",
                new JObject { ["suspended"] = true, ["includeProcessInstances"] = false }, token);
        }

        public async Task<ProcessInstanceRef> StartAsync(StartProcessRequest request, CancellationToken token = default)
        {
            var body = new JObject
            {
                ["businessKey"] = request.BusinessKey,
                ["variables"] = FluxnovaVariables.ToWire(request.Variables)
            };

            var response = await client.SendAsync(HttpMethod.Post,
                $"process-definition/key/{Uri.EscapeDataString(request.DefinitionKey)}/tenant-id/" +
                $"{Uri.EscapeDataString(request.TenantId)}/start", body, token).ConfigureAwait(false);

            return new ProcessInstanceRef(
                FluxnovaJson.Text(response, "id") ?? string.Empty,
                FluxnovaJson.Text(response, "definitionKey") ?? request.DefinitionKey,
                FluxnovaJson.Text(response, "businessKey"),
                FluxnovaJson.Text(response, "tenantId"),
                FluxnovaJson.Flag(response, "ended"));
        }

        public async Task<bool> CorrelateMessageAsync(
            string tenantId, string messageName, string businessKey,
            IReadOnlyDictionary<string, ProcessVariable>? variables, CancellationToken token = default)
        {
            var body = new JObject
            {
                ["messageName"] = messageName,
                ["businessKey"] = businessKey,
                ["tenantId"] = tenantId,
                ["processVariables"] = FluxnovaVariables.ToWire(variables)
            };

            try
            {
                await client.SendAsync(HttpMethod.Post, "message", body, token).ConfigureAwait(false);

                return true;
            }
            catch (ProcessEngineException exception)
                when (exception.EngineType == "RestException"
                      && exception.Message.Contains("MismatchingMessageCorrelationException",
                          StringComparison.Ordinal))
            {
                return false;
            }
        }

        public async Task<IReadOnlyList<ProcessInstanceSummary>> FindInstancesAsync(
            string tenantId, string? businessKey, string? definitionKey, int maxResults,
            CancellationToken token = default)
        {
            var query = FluxnovaJson.Query([
                new KeyValuePair<string, string?>("tenantIdIn", tenantId),
                new KeyValuePair<string, string?>("processInstanceBusinessKey", businessKey),
                new KeyValuePair<string, string?>("processDefinitionKey", definitionKey),
                new KeyValuePair<string, string?>("maxResults", maxResults.ToString()),
                new KeyValuePair<string, string?>("sortBy", "startTime"),
                new KeyValuePair<string, string?>("sortOrder", "desc")
            ]);

            var response = await client.GetAsync("history/process-instance" + query, token).ConfigureAwait(false);

            return
            [
                .. (response as JArray ?? []).Select(item => new ProcessInstanceSummary(
                    FluxnovaJson.Text(item, "id") ?? string.Empty,
                    FluxnovaJson.Text(item, "processDefinitionKey") ?? string.Empty,
                    FluxnovaJson.Text(item, "businessKey"),
                    FluxnovaJson.Text(item, "tenantId"),
                    FluxnovaJson.Text(item, "state") ?? string.Empty,
                    FluxnovaJson.Date(item, "startTime"),
                    FluxnovaJson.Date(item, "endTime"),
                    FluxnovaJson.Long(item, "durationInMillis")))
            ];
        }

        public async Task<string?> FindInstanceIdByVariableAsync(
            string tenantId, string? definitionKey, string variableName, string variableValue,
            CancellationToken token = default)
        {
            var query = FluxnovaJson.Query([
                new KeyValuePair<string, string?>("tenantIdIn", tenantId),
                new KeyValuePair<string, string?>("processDefinitionKey", definitionKey),
                new KeyValuePair<string, string?>("variables", $"{variableName}_eq_{variableValue}"),
                new KeyValuePair<string, string?>("maxResults", "1")
            ]);

            var response = await client.GetAsync("history/process-instance" + query, token).ConfigureAwait(false);

            return (response as JArray ?? []).Select(item => FluxnovaJson.Text(item, "id"))
                .FirstOrDefault(id => !string.IsNullOrEmpty(id));
        }

        public async Task<int> CountUnfinishedInstancesAsync(
            string tenantId, string definitionKey, CancellationToken token = default)
        {
            var query = FluxnovaJson.Query([
                new KeyValuePair<string, string?>("tenantIdIn", tenantId),
                new KeyValuePair<string, string?>("processDefinitionKey", definitionKey),
                new KeyValuePair<string, string?>("unfinished", "true")
            ]);

            var response = await client.GetAsync("history/process-instance/count" + query, token)
                .ConfigureAwait(false);

            return (int)(FluxnovaJson.Long(response, "count") ?? 0);
        }

        public async Task<IReadOnlyList<ActivityHistoryItem>> GetActivityHistoryAsync(
            string processInstanceId, CancellationToken token = default)
        {
            var query = FluxnovaJson.Query([
                new KeyValuePair<string, string?>("processInstanceId", processInstanceId),
                new KeyValuePair<string, string?>("sortBy", "startTime"),
                new KeyValuePair<string, string?>("sortOrder", "asc")
            ]);

            var response = await client.GetAsync("history/activity-instance" + query, token).ConfigureAwait(false);

            return
            [
                .. (response as JArray ?? []).Select(item => new ActivityHistoryItem(
                    FluxnovaJson.Text(item, "activityId") ?? string.Empty,
                    FluxnovaJson.Text(item, "activityName"),
                    FluxnovaJson.Text(item, "activityType") ?? string.Empty,
                    FluxnovaJson.Flag(item, "canceled"),
                    FluxnovaJson.Date(item, "startTime"),
                    FluxnovaJson.Date(item, "endTime"),
                    FluxnovaJson.Text(item, "assignee"),
                    FluxnovaJson.Text(item, "taskId")))
            ];
        }

        public async Task<IReadOnlyList<ProcessIncident>> GetIncidentsAsync(
            string processInstanceId, CancellationToken token = default)
        {
            var query = FluxnovaJson.Query([new KeyValuePair<string, string?>("processInstanceId", processInstanceId)]);
            var response = await client.GetAsync("history/incident" + query, token).ConfigureAwait(false);

            return
            [
                .. (response as JArray ?? []).Select(item => new ProcessIncident(
                    FluxnovaJson.Text(item, "id") ?? string.Empty,
                    FluxnovaJson.Text(item, "incidentType") ?? string.Empty,
                    FluxnovaJson.Text(item, "incidentMessage"),
                    FluxnovaJson.Text(item, "activityId"),
                    FluxnovaJson.Text(item, "configuration"),
                    FluxnovaJson.Date(item, "createTime") ?? FluxnovaJson.Date(item, "incidentTimestamp"),
                    FluxnovaJson.Flag(item, "open")))
            ];
        }

        public async Task<IReadOnlyDictionary<string, ProcessVariable>> GetVariablesAsync(
            string processInstanceId, int maxResults, CancellationToken token = default)
        {
            var query = FluxnovaJson.Query([
                new KeyValuePair<string, string?>("processInstanceId", processInstanceId),
                new KeyValuePair<string, string?>("deserializeValues", "false"),
                new KeyValuePair<string, string?>("maxResults", maxResults.ToString())
            ]);

            var response = await client.GetAsync("history/variable-instance" + query, token).ConfigureAwait(false);
            var result = new Dictionary<string, ProcessVariable>(StringComparer.Ordinal);

            foreach (var item in response as JArray ?? [])
            {
                var name = FluxnovaJson.Text(item, "name");

                if (name is not null)
                {
                    result[name] = FluxnovaVariables.One(item);
                }
            }

            return result;
        }

        public async Task<EngineLoad> GetLoadAsync(
            string tenantId, IReadOnlyCollection<string> topics, CancellationToken token = default)
        {
            var since = DateTimeOffset.UtcNow.AddDays(-1).ToString("yyyy-MM-dd'T'HH:mm:ss.fff'+0000'",
                CultureInfo.InvariantCulture);

            var active = await CountAsync("history/process-instance", ("unfinished", "true")).ConfigureAwait(false);
            var completed = await CountAsync("history/process-instance", ("finished", "true"),
                ("finishedAfter", since)).ConfigureAwait(false);
            var incidents = await CountAsync("history/incident", ("open", "true")).ConfigureAwait(false);
            var backlog = new List<TopicBacklog>();

            foreach (var topic in topics)
            {
                var waiting = await CountAsync("external-task", ("topicName", topic), ("notLocked", "true"),
                    ("withRetriesLeft", "true")).ConfigureAwait(false);

                var locked = await CountAsync("external-task", ("topicName", topic), ("locked", "true"))
                    .ConfigureAwait(false);

                DateTimeOffset? oldest = null;

                if (waiting > 0)
                {
                    var query = FluxnovaJson.Query([
                        new KeyValuePair<string, string?>("topicName", topic),
                        new KeyValuePair<string, string?>("tenantIdIn", tenantId),
                        new KeyValuePair<string, string?>("notLocked", "true"),
                        new KeyValuePair<string, string?>("withRetriesLeft", "true"),
                        new KeyValuePair<string, string?>("sortBy", "createTime"),
                        new KeyValuePair<string, string?>("sortOrder", "asc"),
                        new KeyValuePair<string, string?>("maxResults", "1")
                    ]);

                    var first = (await client.GetAsync("external-task" + query, token).ConfigureAwait(false)
                        as JArray)?.FirstOrDefault();

                    oldest = FluxnovaJson.Date(first, "createTime");
                }

                backlog.Add(new TopicBacklog(topic, waiting, locked, oldest));
            }

            return new EngineLoad(active, completed, incidents, backlog);

            async Task<int> CountAsync(string path, params (string Name, string? Value)[] parameters)
            {
                var query = FluxnovaJson.Query(parameters
                    .Select(p => new KeyValuePair<string, string?>(p.Name, p.Value)).Append(
                        new KeyValuePair<string, string?>("tenantIdIn", tenantId)));

                var response = await client.GetAsync(path + "/count" + query, token).ConfigureAwait(false);

                return (int)(FluxnovaJson.Long(response, "count") ?? 0);
            }
        }

        public Task SetExternalTaskRetriesAsync(string externalTaskId, int retries, CancellationToken token = default)
        {
            return client.SendAsync(HttpMethod.Put, $"external-task/{Uri.EscapeDataString(externalTaskId)}/retries",
                new JObject { ["retries"] = retries }, token);
        }

        public async Task<IReadOnlyList<ProcessTask>> ListTasksAsync(
            string tenantId, IReadOnlyCollection<string> candidateGroups, string? businessKey, int maxResults,
            CancellationToken token = default)
        {
            if (candidateGroups.Count == 0)
            {
                return [];
            }

            var query = FluxnovaJson.Query([
                new KeyValuePair<string, string?>("tenantIdIn", tenantId),
                new KeyValuePair<string, string?>("candidateGroups", string.Join(",", candidateGroups)),
                new KeyValuePair<string, string?>("includeAssignedTasks", "true"),
                new KeyValuePair<string, string?>("processInstanceBusinessKey", businessKey),
                new KeyValuePair<string, string?>("maxResults", maxResults.ToString())
            ]);

            var response = await client.GetAsync("task" + query, token).ConfigureAwait(false);

            return
            [
                .. (response as JArray ?? []).Select(item => new ProcessTask(
                    FluxnovaJson.Text(item, "id") ?? string.Empty,
                    FluxnovaJson.Text(item, "name") ?? string.Empty,
                    FluxnovaJson.Text(item, "assignee"),
                    FluxnovaJson.Text(item, "taskDefinitionKey") ?? string.Empty,
                    FluxnovaJson.Text(item, "processInstanceId") ?? string.Empty,
                    FluxnovaJson.Text(item, "tenantId"),
                    FluxnovaJson.Text(item, "formKey"),
                    FluxnovaJson.Date(item, "created")))
            ];
        }

        public async Task<IReadOnlyList<ProcessTask>> ListOpenTasksAsync(
            string tenantId, string businessKey, int maxResults, CancellationToken token = default)
        {
            var query = FluxnovaJson.Query([
                new KeyValuePair<string, string?>("tenantIdIn", tenantId),
                new KeyValuePair<string, string?>("processInstanceBusinessKey", businessKey),
                new KeyValuePair<string, string?>("active", "true"),
                new KeyValuePair<string, string?>("maxResults", maxResults.ToString())
            ]);

            var response = await client.GetAsync("task" + query, token).ConfigureAwait(false);

            return
            [
                .. (response as JArray ?? []).Select(item => new ProcessTask(
                    FluxnovaJson.Text(item, "id") ?? string.Empty,
                    FluxnovaJson.Text(item, "name") ?? string.Empty,
                    FluxnovaJson.Text(item, "assignee"),
                    FluxnovaJson.Text(item, "taskDefinitionKey") ?? string.Empty,
                    FluxnovaJson.Text(item, "processInstanceId") ?? string.Empty,
                    FluxnovaJson.Text(item, "tenantId"),
                    FluxnovaJson.Text(item, "formKey"),
                    FluxnovaJson.Date(item, "created")))
            ];
        }

        public async Task<IReadOnlyList<ProcessTask>> ListAssignedTasksAsync(
            string tenantId, IReadOnlyCollection<string> assignees, int maxResults, CancellationToken token = default)
        {
            if (assignees.Count == 0)
            {
                return [];
            }

            var query = FluxnovaJson.Query([
                new KeyValuePair<string, string?>("tenantIdIn", tenantId),
                new KeyValuePair<string, string?>("assigneeIn", string.Join(",", assignees)),
                new KeyValuePair<string, string?>("maxResults", maxResults.ToString())
            ]);

            var response = await client.GetAsync("task" + query, token).ConfigureAwait(false);

            return
            [
                .. (response as JArray ?? []).Select(item => new ProcessTask(
                    FluxnovaJson.Text(item, "id") ?? string.Empty,
                    FluxnovaJson.Text(item, "name") ?? string.Empty,
                    FluxnovaJson.Text(item, "assignee"),
                    FluxnovaJson.Text(item, "taskDefinitionKey") ?? string.Empty,
                    FluxnovaJson.Text(item, "processInstanceId") ?? string.Empty,
                    FluxnovaJson.Text(item, "tenantId"),
                    FluxnovaJson.Text(item, "formKey"),
                    FluxnovaJson.Date(item, "created")))
            ];
        }

        public Task ClaimTaskAsync(string taskId, string userId, CancellationToken token = default)
        {
            return client.SendAsync(HttpMethod.Post, $"task/{Uri.EscapeDataString(taskId)}/claim",
                new JObject { ["userId"] = userId }, token);
        }

        public Task UnclaimTaskAsync(string taskId, CancellationToken token = default)
        {
            return client.SendAsync(HttpMethod.Post, $"task/{Uri.EscapeDataString(taskId)}/unclaim", null, token);
        }

        public async Task CancelInstanceAsync(
            string processInstanceId, string reason, CancellationToken token = default)
        {
            try
            {
                await client.SendAsync(HttpMethod.Delete,
                    $"process-instance/{Uri.EscapeDataString(processInstanceId)}?skipCustomListeners=true&skipIoMappings=true",
                    null, token).ConfigureAwait(false);
            }
            // codeql[cs/empty-catch-block]
            catch (ProcessEngineNotFoundException)
            {
            }
        }

        public async Task<int> EraseInstancesAsync(
            string tenantId, IReadOnlyCollection<string> processInstanceIds, CancellationToken token = default)
        {
            var erased = 0;
            var pending = new Queue<(string Id, int Depth)>(processInstanceIds.Select(id => (id, 0)));
            var seen = new HashSet<string>(processInstanceIds, StringComparer.Ordinal);

            while (pending.Count > 0)
            {
                var (id, depth) = pending.Dequeue();
                var encoded = Uri.EscapeDataString(id);

                JToken? history;

                try
                {
                    history = await client.GetAsync("history/process-instance/" + encoded, token).ConfigureAwait(false);
                }
                catch (ProcessEngineNotFoundException)
                {
                    continue;
                }

                if (!string.Equals(FluxnovaJson.Text(history, "tenantId"), tenantId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (depth < MaximumEraseDepth)
                {
                    var children = await client.GetAsync("history/process-instance" + FluxnovaJson.Query([
                        new KeyValuePair<string, string?>("superProcessInstanceId", id),
                        new KeyValuePair<string, string?>("tenantIdIn", tenantId)
                    ]), token).ConfigureAwait(false);

                    foreach (var childId in (children as JArray ?? []).Select(child => FluxnovaJson.Text(child, "id")))
                    {
                        if (childId is not null && seen.Add(childId))
                        {
                            pending.Enqueue((childId, depth + 1));
                        }
                    }
                }

                await CancelInstanceAsync(id, "Erased at the request of the data subject.", token)
                    .ConfigureAwait(false);

                try
                {
                    await client.SendAsync(HttpMethod.Delete, "history/process-instance/" + encoded, null, token)
                        .ConfigureAwait(false);
                    erased++;
                }
                // codeql[cs/empty-catch-block]
                catch (ProcessEngineNotFoundException)
                {
                }
            }

            return erased;
        }

        public Task CompleteTaskAsync(
            string taskId, IReadOnlyDictionary<string, ProcessVariable>? variables, CancellationToken token = default)
        {
            return client.SendAsync(HttpMethod.Post, $"task/{Uri.EscapeDataString(taskId)}/complete",
                new JObject { ["variables"] = FluxnovaVariables.ToWire(variables) }, token);
        }

        public async Task<IReadOnlyList<IReadOnlyDictionary<string, ProcessVariable>>> EvaluateDecisionAsync(
            string tenantId, string decisionKey, IReadOnlyDictionary<string, ProcessVariable> variables,
            CancellationToken token = default)
        {
            var response = await client.SendAsync(HttpMethod.Post,
                $"decision-definition/key/{Uri.EscapeDataString(decisionKey)}/tenant-id/" +
                $"{Uri.EscapeDataString(tenantId)}/evaluate",
                new JObject { ["variables"] = FluxnovaVariables.ToWire(variables) }, token).ConfigureAwait(false);

            return [.. (response as JArray ?? []).Select(FluxnovaVariables.FromWire)];
        }

        public async Task<IReadOnlyList<DecisionEvaluation>> ListDecisionHistoryAsync(
            string? tenantId, string? decisionKey, DateTimeOffset? evaluatedAfter, int maxResults,
            CancellationToken token = default)
        {
            var query = FluxnovaJson.Query([
                new KeyValuePair<string, string?>("includeInputs", "true"),
                new KeyValuePair<string, string?>("includeOutputs", "true"),
                new KeyValuePair<string, string?>("decisionDefinitionKey", decisionKey),
                new KeyValuePair<string, string?>("tenantIdIn", tenantId),
                new KeyValuePair<string, string?>("evaluatedAfter", evaluatedAfter?.UtcDateTime.ToString(
                    "yyyy-MM-dd'T'HH:mm:ss.fff'+0000'", CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string?>("sortBy", "evaluationTime"),
                new KeyValuePair<string, string?>("sortOrder", "asc"),
                new KeyValuePair<string, string?>("maxResults",
                    Math.Clamp(maxResults, 1, 1000).ToString(CultureInfo.InvariantCulture))
            ]);

            var response = await client.GetAsync("history/decision-instance" + query, token).ConfigureAwait(false);

            return
            [
                .. (response as JArray ?? []).Select(item => new DecisionEvaluation(
                    FluxnovaJson.Text(item, "id") ?? string.Empty,
                    FluxnovaJson.Text(item, "decisionDefinitionKey") ?? string.Empty,
                    VersionOf(FluxnovaJson.Text(item, "decisionDefinitionId")),
                    FluxnovaJson.Text(item, "tenantId"),
                    FluxnovaJson.Text(item, "processInstanceId"),
                    FluxnovaJson.Text(item, "activityId"),
                    FluxnovaJson.Date(item, "evaluationTime"),
                    FluxnovaJson.Text(item, "userId"),
                    [
                        .. (item["inputs"] as JArray ?? []).Select(input => new DecisionInput(
                            FluxnovaJson.Text(input, "clauseName") ??
                            FluxnovaJson.Text(input, "clauseId") ?? string.Empty,
                            FluxnovaJson.Text(input, "type"), ValueOf(input)))
                    ],
                    [
                        .. (item["outputs"] as JArray ?? []).Select(output => new DecisionOutput(
                            FluxnovaJson.Text(output, "ruleId") ?? string.Empty,
                            FluxnovaJson.Text(output, "variableName") ??
                            FluxnovaJson.Text(output, "clauseName") ?? string.Empty,
                            FluxnovaJson.Text(output, "type"), ValueOf(output)))
                    ]))
            ];
        }

        public async Task DeleteDecisionHistoryAsync(string decisionInstanceId, CancellationToken token = default)
        {
            try
            {
                await client.SendAsync(HttpMethod.Post, "history/decision-instance/delete",
                        new JObject { ["historicDecisionInstanceIds"] = new JArray(decisionInstanceId) }, token)
                    .ConfigureAwait(false);
            }
            // codeql[cs/empty-catch-block]
            catch (ProcessEngineNotFoundException)
            {
            }
        }

        private static int VersionOf(string? decisionDefinitionId)
        {
            var parts = (decisionDefinitionId ?? string.Empty).Split(':');

            return parts.Length >= 2 && int.TryParse(parts[^2], NumberStyles.None, CultureInfo.InvariantCulture,
                out var version)
                ? version
                : 0;
        }

        private static string? ValueOf(JToken item)
        {
            var value = item["value"];

            return value is null || value.Type == JTokenType.Null
                ? null
                : value.Type == JTokenType.String
                    ? value.Value<string>()
                    : value.ToString(Formatting.None);
        }

        private static void AddDeployed(List<DeployedDefinition> into, JToken? map, ProcessDefinitionKind kind)
        {
            if (map is not JObject definitions)
            {
                return;
            }

            into.AddRange(definitions.Properties().Select(property => ToDefinition(property.Value, kind)));
        }

        private static DeployedDefinition ToDefinition(JToken item, ProcessDefinitionKind kind)
        {
            return new DeployedDefinition(
                FluxnovaJson.Text(item, "id") ?? string.Empty,
                FluxnovaJson.Text(item, "key") ?? string.Empty,
                FluxnovaJson.Number(item, "version"),
                FluxnovaJson.Text(item, "tenantId"),
                FluxnovaJson.Flag(item, "suspended"),
                kind);
        }
    }
}