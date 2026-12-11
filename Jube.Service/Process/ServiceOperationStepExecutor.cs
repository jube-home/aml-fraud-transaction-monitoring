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
using System.Text.Json;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Agent.PageAgentToolBinder.Models;
using Jube.Service.Exceptions;
using log4net;
using Microsoft.Extensions.AI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Process
{
    public sealed class ServiceOperationStepExecutor(
        Func<DbContext> contextFactory,
        IServiceProvider services,
        ConnectionStringSource? connectionString,
        ILog log,
        IReadOnlyDictionary<string, string>? operations = null) : IStepExecutor
    {
        public const int MaximumResultCharacters = 100_000;

        private readonly IReadOnlyDictionary<string, string> table =
            operations ?? ProcessCaseOperations.ServiceOperations;

        public StepIdentityMode IdentityMode => StepIdentityMode.RunAs;

        public bool Handles(string topic)
        {
            return table.ContainsKey(topic);
        }

        public async Task<StepOutcome> ExecuteAsync(StepContext context, CancellationToken token)
        {
            var operation = table[context.Task.TopicName];

            await using var dbContext = contextFactory();

            var binding = new ServiceAgentBindingContext(dbContext, context.Identity.UserName, services,
                false, token, connectionString, 4, null, MaximumResultCharacters, context.TenantRegistryId);

            var bound = PageAgentToolBinder.Bind(binding, [operation], log);

            if (bound.Count == 0)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                    $"The operation behind {context.Task.TopicName} is not available on this deployment.");
            }

            var function = bound[0].Function;
            var arguments = Arguments(function, context.Task.Variables);

            using var origin = ProcessEventOrigin.Begin(context.Task.ProcessInstanceId);

            try
            {
                var result = await function.InvokeAsync(new AIFunctionArguments(arguments), token)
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
                return Classify(ex);
            }
        }

        internal static StepOutcome Classify(ServiceException exception)
        {
            var code = exception.Code;

            if (code.Contains("Permission", StringComparison.OrdinalIgnoreCase)
                || code.Contains("Forbidden", StringComparison.OrdinalIgnoreCase)
                || code.Contains("NotAuthenticated", StringComparison.OrdinalIgnoreCase))
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.NotPermitted,
                    "The run-as user does not hold the permission this operation needs.");
            }

            return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused, exception.Message);
        }

        private static Dictionary<string, object?> Arguments(
            AIFunction function, IReadOnlyDictionary<string, ProcessVariable> variables)
        {
            var wanted = new HashSet<string>(StringComparer.Ordinal);

            if (function.JsonSchema.TryGetProperty("properties", out var properties))
            {
                foreach (var property in properties.EnumerateObject())
                {
                    wanted.Add(property.Name);
                }
            }

            var result = new Dictionary<string, object?>(StringComparer.Ordinal);

            foreach (var (name, variable) in variables)
            {
                if (!wanted.Contains(name) || name.StartsWith("jube", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                result[name] = variable.Type switch
                {
                    ProcessVariableType.Integer => long.Parse(variable.Raw!, CultureInfo.InvariantCulture),
                    ProcessVariableType.Decimal => double.Parse(variable.Raw!, CultureInfo.InvariantCulture),
                    ProcessVariableType.Boolean => bool.Parse(variable.Raw!),
                    ProcessVariableType.Json => JsonDocument.Parse(variable.Raw!).RootElement.Clone(),
                    ProcessVariableType.Null => null,
                    _ => variable.Raw
                };
            }

            return result;
        }
    }
}
