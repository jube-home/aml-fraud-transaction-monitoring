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

using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Process.Fluxnova.Models;
using Newtonsoft.Json.Linq;

namespace Jube.Process.Fluxnova
{
    public sealed class FluxnovaExternalTaskSource(FluxnovaClient client, FluxnovaOptions options)
        : IExternalTaskSource
    {
        public async Task<IReadOnlyList<ExternalTask>> FetchAndLockAsync(
            ExternalTaskFetchRequest request, CancellationToken token = default)
        {
            if (request.Topics.Count == 0 || request.Topics.Any(topic => topic.TenantIds.Count == 0))
            {
                throw new ArgumentException(
                    "Every topic must name the tenants it serves: the engine ignores a tenant filter that is " +
                    "not inside the topic entry, which would hand a worker every tenant's work.", nameof(request));
            }

            var topics = new JArray(request.Topics.Select(topic =>
            {
                var entry = new JObject
                {
                    ["topicName"] = topic.TopicName,
                    ["lockDuration"] = FluxnovaJson.Milliseconds(topic.LockDuration),
                    ["tenantIdIn"] = new JArray(topic.TenantIds),
                    ["deserializeValues"] = false
                };

                if (topic.Variables is not null)
                {
                    entry["variables"] = new JArray(topic.Variables);
                }

                return entry;
            }));

            var body = new JObject
            {
                ["workerId"] = request.WorkerId,
                ["maxTasks"] = request.MaxTasks,
                ["usePriority"] = true,
                ["asyncResponseTimeout"] = FluxnovaJson.Milliseconds(request.LongPoll),
                ["topics"] = topics
            };

            var response = await client.SendAsync(HttpMethod.Post, "external-task/fetchAndLock", body, token,
                request.LongPoll + options.LongPollSlack).ConfigureAwait(false);

            var allowed = request.Topics.ToDictionary(
                topic => topic.TopicName, topic => topic.TenantIds.ToHashSet(StringComparer.Ordinal),
                StringComparer.Ordinal);

            var tasks = new List<ExternalTask>();
            var leaked = new List<string>();

            foreach (var item in response as JArray ?? [])
            {
                var task = ToTask(item);

                if (allowed.TryGetValue(task.TopicName, out var tenants) && tenants.Contains(task.TenantId))
                {
                    tasks.Add(task);
                }
                else
                {
                    leaked.Add(task.Id);
                }
            }

            if (leaked.Count == 0)
            {
                return tasks;
            }

            foreach (var id in leaked.Concat(tasks.Select(task => task.Id)))
            {
                await client.SendAsync(HttpMethod.Post, $"external-task/{Uri.EscapeDataString(id)}/unlock", null,
                    token).ConfigureAwait(false);
            }

            throw new ProcessEngineException(
                $"The engine returned {leaked.Count} task(s) for a tenant or topic that was not asked for. They " +
                "have been unlocked and not executed, as were the others locked in the same response.");
        }

        public Task<ExternalTaskCompletion> CompleteAsync(
            string taskId, string workerId, IReadOnlyDictionary<string, ProcessVariable>? variables,
            CancellationToken token = default)
        {
            return AcknowledgeAsync(taskId, "complete", new JObject
            {
                ["workerId"] = workerId,
                ["variables"] = FluxnovaVariables.ToWire(variables)
            }, token);
        }

        public Task<ExternalTaskCompletion> FailAsync(
            string taskId, string workerId, string message, string? details, int retries, TimeSpan retryTimeout,
            CancellationToken token = default)
        {
            return AcknowledgeAsync(taskId, "failure", new JObject
            {
                ["workerId"] = workerId,
                ["errorMessage"] = message,
                ["errorDetails"] = details,
                ["retries"] = retries,
                ["retryTimeout"] = FluxnovaJson.Milliseconds(retryTimeout)
            }, token);
        }

        public Task<ExternalTaskCompletion> RaiseErrorAsync(
            string taskId, string workerId, string errorCode, string? message,
            IReadOnlyDictionary<string, ProcessVariable>? variables, CancellationToken token = default)
        {
            return AcknowledgeAsync(taskId, "bpmnError", new JObject
            {
                ["workerId"] = workerId,
                ["errorCode"] = errorCode,
                ["errorMessage"] = message,
                ["variables"] = FluxnovaVariables.ToWire(variables)
            }, token);
        }

        public Task<ExternalTaskCompletion> ExtendLockAsync(
            string taskId, string workerId, TimeSpan newDuration, CancellationToken token = default)
        {
            return AcknowledgeAsync(taskId, "extendLock", new JObject
            {
                ["workerId"] = workerId,
                ["newDuration"] = FluxnovaJson.Milliseconds(newDuration)
            }, token);
        }

        private async Task<ExternalTaskCompletion> AcknowledgeAsync(
            string taskId, string action, JObject body, CancellationToken token)
        {
            try
            {
                await client.SendAsync(HttpMethod.Post, $"external-task/{Uri.EscapeDataString(taskId)}/{action}",
                    body, token).ConfigureAwait(false);

                return ExternalTaskCompletion.Completed;
            }
            catch (ProcessEngineNotFoundException)
            {
                return ExternalTaskCompletion.AlreadyCompleted;
            }
            catch (ProcessEngineException exception)
                when (exception.StatusCode == 400
                      && (exception.Message.Contains("locked by worker", StringComparison.Ordinal)
                          || exception.Message.Contains("is not locked", StringComparison.Ordinal)))
            {
                return ExternalTaskCompletion.LeaseLost;
            }
        }

        private static ExternalTask ToTask(JToken item)
        {
            return new ExternalTask(
                FluxnovaJson.Text(item, "id") ?? string.Empty,
                FluxnovaJson.Text(item, "topicName") ?? string.Empty,
                FluxnovaJson.Text(item, "workerId") ?? string.Empty,
                FluxnovaJson.Text(item, "activityId") ?? string.Empty,
                FluxnovaJson.Text(item, "activityInstanceId") ?? string.Empty,
                FluxnovaJson.Text(item, "executionId") ?? string.Empty,
                FluxnovaJson.Text(item, "processInstanceId") ?? string.Empty,
                FluxnovaJson.Text(item, "processDefinitionKey") ?? string.Empty,
                FluxnovaJson.Text(item, "businessKey"),
                FluxnovaJson.Text(item, "tenantId") ?? string.Empty,
                item["retries"] is { Type: not JTokenType.Null } retries ? retries.Value<int>() : null,
                FluxnovaJson.Date(item, "lockExpirationTime"),
                FluxnovaVariables.FromWire(item["variables"]));
        }
    }
}
