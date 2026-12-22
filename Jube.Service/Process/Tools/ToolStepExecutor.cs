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

using Jube.AskJooby.Agents.Basic;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Data.Repository;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Agent.PageAgentToolBinder.Models;
using Jube.Service.Exceptions;
using Jube.Service.Process.Tools.Models;
using log4net;
using Microsoft.Extensions.AI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text.Json;

namespace Jube.Service.Process.Tools
{
    public sealed class ToolStepExecutor(
        Func<DbContext> contextFactory,
        IServiceProvider services,
        ConnectionStringSource? connectionString,
        ILog log,
        IReadOnlyCollection<IStepExecutor>? natives = null,
        ProcessToolRegistry? registry = null) : IStepExecutor
    {
        public const int MaximumResultCharacters = 100_000;

        private readonly IReadOnlyCollection<IStepExecutor> delegates = natives ?? [];
        private readonly ProcessToolRegistry tools = registry ?? ProcessToolRegistry.Default;

        public StepIdentityMode IdentityMode => StepIdentityMode.RunAs;

        public static string DefaultResultVariable(string activityId)
        {
            return ProcessVariableNames.Prefix(activityId, "result");
        }

        public bool Handles(string topic)
        {
            return ToolName(topic) is { } name && tools.Entry(name) is not null;
        }

        public StepIdentityMode IdentityModeFor(string topic)
        {
            var entry = ToolName(topic) is { } name ? tools.Entry(name) : null;

            return entry?.NativeTopic is { } native && delegates.FirstOrDefault(e => e.Handles(native)) is { } inner
                ? inner.IdentityModeFor(native)
                : StepIdentityMode.RunAs;
        }

        public async Task<StepOutcome> ExecuteAsync(StepContext context, CancellationToken token)
        {
            var name = ToolName(context.Task.TopicName);
            var entry = name is null ? null : tools.Entry(name);

            if (entry is null)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                    $"{context.Task.TopicName} is not a tool a process may call.");
            }

            if (entry.NativeTopic is null
                || entry.NativeTopic.StartsWith(ProcessTopicCatalogue.NotifyPrefix, StringComparison.Ordinal)
                || entry.NativeTopic.StartsWith(ProcessTopicCatalogue.LlmPrefix, StringComparison.Ordinal))
            {
                context = context with
                {
                    Task = context.Task with
                    {
                        Variables = ProcessStepInputs.Restrict(context.Task.Variables,
                            await DeclaredInputsAsync(context, token).ConfigureAwait(false))
                    }
                };
            }

            if (entry.NativeTopic is { } native)
            {
                var inner = delegates.FirstOrDefault(e => e.Handles(native));

                return inner is null
                    ? StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                        $"{entry.Title} is not available on this deployment.")
                    : await inner.ExecuteAsync(context with { Task = context.Task with { TopicName = native } }, token)
                        .ConfigureAwait(false);
            }

            if (entry.Name == ProcessNativeTools.MessageCorrelateName)
            {
                return await CorrelateAsync(context, token).ConfigureAwait(false);
            }

            return await InvokeAsync(entry, context, token).ConfigureAwait(false);
        }

        private async Task<IReadOnlySet<string>> DeclaredInputsAsync(StepContext context, CancellationToken token)
        {
            await using var dbContext = contextFactory();

            var row = await new ProcessInstanceRepository(dbContext, context.TenantRegistryId)
                .GetByEngineInstanceIdAsync(context.Task.ProcessInstanceId, token).ConfigureAwait(false);

            var version = row is null
                ? null
                : await new ProcessDefinitionVersionRepository(dbContext, "process-tool")
                    .GetByIdAsync(row.DefinitionVersionId, token).ConfigureAwait(false);

            return version is null
                ? new HashSet<string>()
                : ProcessStepInputs.Declared($"version:{version.Id}", version.Content, context.Task.ActivityId);
        }

        private static string? ToolName(string topic)
        {
            return topic.StartsWith(ProcessTopicCatalogue.ToolPrefix, StringComparison.Ordinal)
                   && topic.Length > ProcessTopicCatalogue.ToolPrefix.Length
                ? topic[ProcessTopicCatalogue.ToolPrefix.Length..]
                : null;
        }

        private async Task<StepOutcome> InvokeAsync(ProcessToolEntry entry, StepContext context,
            CancellationToken token)
        {
            await using var dbContext = contextFactory();

            var binding = new ServiceAgentBindingContext(dbContext, context.Identity.UserName, services,
                false, token, connectionString, 4, null, MaximumResultCharacters, context.TenantRegistryId);

            var bound = PageAgentToolBinder.Bind(binding, [entry.Name], log);

            if (bound.Count == 0)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                    $"{entry.Title} is not available on this deployment.");
            }

            var tool = bound[0];

            if (!AgentDefinitions.IsPermitted(tool.RequiredPermissions,
                    permissions => permissions.Any(context.Identity.Holds), tool.RequiresLandlord))
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.NotPermitted,
                    "The run-as user does not hold the permission this tool needs.");
            }

            Dictionary<string, object?> arguments;

            try
            {
                arguments = ProcessToolArguments.Build(entry.Parameters, context.Task.Variables);
            }
            catch (ArgumentException ex)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused, ex.Message);
            }

            using var origin = ProcessEventOrigin.Begin(context.Task.ProcessInstanceId);

            try
            {
                var result = await tool.Function.InvokeAsync(new AIFunctionArguments(arguments), token)
                    .ConfigureAwait(false);

                var json = result is JsonElement element
                    ? element.GetRawText()
                    : JsonConvert.SerializeObject(result);

                var variables = new Dictionary<string, object?> { ["ok"] = true };

                if (json.Length <= MaximumResultCharacters)
                {
                    variables["result"] = JToken.Parse(json);
                }
                else
                {
                    variables["resultOmitted"] = true;
                }

                return StepOutcome.Completed(variables);
            }
            catch (ServiceException ex)
            {
                return ServiceOperationStepExecutor.Classify(ex);
            }
            catch (ArgumentException)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                    "The values given to the tool were not accepted.");
            }
        }

        private static async Task<StepOutcome> CorrelateAsync(StepContext context, CancellationToken token)
        {
            if (!context.Identity.Holds(ProcessNativeTools.MessagePermission))
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.NotPermitted,
                    "The run-as user does not hold the permission to start processes, which messaging one needs.");
            }

            var engine = ProcessServiceRegistry.Engine;
            var tenants = ProcessServiceRegistry.TenantMapper;

            if (engine is null || tenants is null)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                    "The process engine is not available on this deployment.");
            }

            var variables = context.Task.Variables;

            var messageName = variables.TryGetValue("messageName", out var message) ? message.Raw?.Trim() : null;

            var businessKey = variables.TryGetValue("businessKey", out var key) && !string.IsNullOrWhiteSpace(key.Raw)
                ? key.Raw.Trim()
                : context.Task.BusinessKey;

            if (string.IsNullOrWhiteSpace(messageName) || messageName.Length > 100 ||
                string.IsNullOrWhiteSpace(businessKey))
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                    "A message needs a name of up to 100 characters and a business key to find the waiting process.");
            }

            var received = await engine.CorrelateMessageAsync(tenants.ToEngineTenantId(context.TenantRegistryId),
                messageName, businessKey, null, token).ConfigureAwait(false);

            return StepOutcome.Completed(new Dictionary<string, object?> { ["ok"] = true, ["received"] = received });
        }
    }
}