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

using System.Text.RegularExpressions;
using Jube.AskJooby.Agents.Basic;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;

namespace Jube.Service.Process
{
    public sealed class AgentStepExecutor(IAgentTurnRunner runner) : IStepExecutor
    {
        private static readonly Regex verdictLine = new(@"^VERDICT:\s*(OK|DEGRADED|CRITICAL)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        public const string PromptVariable = "prompt";
        public const string InputsVariable = "inputs";
        public const string VerdictVariable = "verdict";
        public const string VerdictFallbackVariable = "agentVerdictFallback";
        public const string VerdictFallback = "DEGRADED";
        public const string UnavailableMessage = "Ask Jooby is not switched on, so the agent step could not run.";
        public const int MaximumPromptCharacters = ProcessVariable.MaxTextCharacters;

        public StepIdentityMode IdentityMode => StepIdentityMode.Initiator;

        public bool Handles(string topic)
        {
            return topic.StartsWith(ProcessTopicCatalogue.AgentPrefix, StringComparison.Ordinal)
                   && topic.Length > ProcessTopicCatalogue.AgentPrefix.Length;
        }

        public static string? Verdict(string? answer)
        {
            var first = (answer ?? string.Empty).Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0);

            if (first is null)
            {
                return null;
            }

            var match = verdictLine.Match(first);

            return match.Success ? match.Groups[1].Value.ToUpperInvariant() : null;
        }

        public async Task<StepOutcome> ExecuteAsync(StepContext context, CancellationToken token)
        {
            var agentType = context.Task.TopicName[ProcessTopicCatalogue.AgentPrefix.Length..];

            var available = AgentDefinitions.Available(
                specs => specs.Any(context.Identity.Holds), false);

            if (!available.TryGetValue(agentType, out var definition) || definition.IsInternal)
            {
                return StepOutcome.BpmnError(
                    available.ContainsKey(agentType) ? ProcessErrorCodes.StepRefused : ProcessErrorCodes.NotPermitted,
                    "The agent is not available to the person who started this process.");
            }

            if (!context.Task.Variables.TryGetValue(PromptVariable, out var prompt)
                || prompt.Type != ProcessVariableType.Text
                || string.IsNullOrWhiteSpace(prompt.Raw)
                || prompt.Raw.Length > MaximumPromptCharacters)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused,
                    $"An agent step needs a text '{PromptVariable}' of up to {MaximumPromptCharacters} characters.");
            }

            var inputs = context.Task.Variables.TryGetValue(InputsVariable, out var supplied)
                ? supplied.Raw
                : null;

            var result = await runner.RunAsync(new AgentTurnRequest(context.TenantRegistryId,
                context.Identity.UserName, agentType, prompt.Raw, inputs,
                $"process:{context.Task.ProcessInstanceId}:{context.Task.Id}"), token).ConfigureAwait(false);

            var variables = new Dictionary<string, object?>(result.Outputs, StringComparer.Ordinal)
            {
                ["answer"] = result.Text,
                ["agentStatus"] = result.Status.ToString()
            };

            var verdict = Verdict(result.Text);

            variables[VerdictVariable] = verdict ?? VerdictFallback;

            if (verdict is null)
            {
                variables[VerdictFallbackVariable] = true;
            }

            return result.Status switch
            {
                AgentTurnStatus.Completed => StepOutcome.Completed(variables),
                AgentTurnStatus.BudgetExhausted => StepOutcome.BpmnError(ProcessErrorCodes.BudgetExhausted,
                    "The agent used its turn budget before finishing.", variables),
                AgentTurnStatus.GuardBlocked => StepOutcome.BpmnError(ProcessErrorCodes.GuardBlocked,
                    "The agent's reply was blocked by the safety guard.", variables),
                AgentTurnStatus.Unavailable => StepOutcome.BpmnError(ProcessErrorCodes.AgentUnavailable,
                    UnavailableMessage, variables),
                _ => StepOutcome.BpmnError(ProcessErrorCodes.WrapUp,
                    "The agent ran out of room and wrapped up with what it had.", variables)
            };
        }
    }
}
