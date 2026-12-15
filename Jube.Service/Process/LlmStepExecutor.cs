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

using Jube.AskJooby.Security;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Process
{
    public sealed class LlmStepExecutor(ILlmPromptRunner runner) : IStepExecutor
    {
        public const string TextFormat = "text";
        public const string JsonFormat = "json";
        public const string AnswerVariable = "answer";
        public const string StatusVariable = "llmStatus";
        public const string ResultVariable = "result";

        public StepIdentityMode IdentityMode => StepIdentityMode.RunAs;

        public bool Handles(string topic)
        {
            return topic == ProcessTopicCatalogue.LlmPrompt;
        }

        public async Task<StepOutcome> ExecuteAsync(StepContext context, CancellationToken token)
        {
            if (!context.Identity.Holds(AskJoobyPermissions.Access))
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.NotPermitted,
                    "The run-as user does not hold the permission to use Ask Jooby, which asking the language model needs.");
            }

            var variables = context.Task.Variables;

            if (!variables.TryGetValue(LlmPromptTemplate.PromptVariable, out var prompt)
                || prompt.Type != ProcessVariableType.Text
                || string.IsNullOrWhiteSpace(prompt.Raw))
            {
                return Refused($"A language model step needs a text '{LlmPromptTemplate.PromptVariable}'.");
            }

            var format = variables.TryGetValue(LlmPromptTemplate.ResponseFormatVariable, out var supplied)
                         && !string.IsNullOrWhiteSpace(supplied.Raw)
                ? supplied.Raw.Trim()
                : TextFormat;

            if (format is not TextFormat and not JsonFormat)
            {
                return Refused($"'{LlmPromptTemplate.ResponseFormatVariable}' is {TextFormat} or {JsonFormat}.");
            }

            var fields = LlmPromptOutputs.Fields(
                variables.GetValueOrDefault(LlmPromptTemplate.ResponseFieldsVariable)?.Raw);

            if (fields is null)
            {
                return Refused(
                    $"'{LlmPromptTemplate.ResponseFieldsVariable}' is up to {LlmPromptOutputs.MaximumFields} names separated by commas.");
            }

            var resolved = LlmPromptTemplate.Resolve(prompt.Raw, variables);

            if (resolved.Refusal is not null)
            {
                return Refused(resolved.Refusal);
            }

            var result = await runner.RunAsync(new LlmPromptRequest(context.TenantRegistryId,
                context.Identity.UserName, resolved.Prompt, resolved.Values, format,
                $"process:{context.Task.ProcessInstanceId}:{context.Task.Id}"), token).ConfigureAwait(false);

            var outputs = new Dictionary<string, object?>(result.Outputs, StringComparer.Ordinal)
            {
                [AnswerVariable] = result.Text,
                [StatusVariable] = result.Status.ToString()
            };

            return result.Status switch
            {
                LlmPromptStatus.Completed => format == JsonFormat
                    ? Parsed(result.Text, fields, outputs)
                    : StepOutcome.Completed(outputs),
                LlmPromptStatus.BudgetExhausted => StepOutcome.BpmnError(ProcessErrorCodes.BudgetExhausted,
                    "The budget for automated Ask Jooby work did not allow the answer.", outputs),
                LlmPromptStatus.GuardBlocked => StepOutcome.BpmnError(ProcessErrorCodes.GuardBlocked,
                    "The prompt or the reply was blocked by the safety guard.", outputs),
                LlmPromptStatus.Unavailable => StepOutcome.BpmnError(ProcessErrorCodes.AgentUnavailable,
                    "Ask Jooby is not switched on, so the language model could not be asked.", outputs),
                _ => StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                    "The language model could not be asked.", outputs)
            };
        }

        private static StepOutcome Parsed(string answer, IReadOnlyList<string> fields,
            Dictionary<string, object?> outputs)
        {
            JObject parsed;

            try
            {
                parsed = JObject.Parse(answer);
            }
            catch (JsonException)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                    "The answer was not a JSON object.", outputs);
            }

            outputs[ResultVariable] = parsed;

            foreach (var field in fields)
            {
                outputs[LlmPromptOutputs.VariableName(field)] = LlmPromptOutputs.FieldValue(parsed, field);
            }

            return StepOutcome.Completed(outputs);
        }

        private static StepOutcome Refused(string reason)
        {
            return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused, reason);
        }
    }
}