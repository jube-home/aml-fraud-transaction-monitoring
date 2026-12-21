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

using System.Text;
using System.Text.RegularExpressions;
using FluentValidation.Results;
using Jube.Dto.Options;
using Jube.Dto.Repository.ProcessDefinition;
using Jube.Dto.Repository.ProcessDryRun;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Process.DryRun.Models;
using Microsoft.Extensions.Localization;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Process.DryRun
{
    public static partial class ProcessDryRunRequests
    {
        public const int MaximumVariables = 50;
        public const int MaximumValueCharacters = 1_000;
        public const int MaximumChoices = 200;
        public const int MaximumResults = 100;
        public const int MaximumResultCharacters = 20_000;
        public const int MaximumKeyCharacters = 200;
        public const string DraftName = "dry-run";

        [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]{0,63}$")]
        private static partial Regex VariableName();

        public static GuardResult Inspect(IProcessDefinitionGuard guard, int tenantRegistryId, string? content)
        {
            return guard.Inspect(new ProcessDefinitionSubmission(tenantRegistryId, ProcessDefinitionKind.Bpmn,
                DraftName, Encoding.UTF8.GetBytes(content ?? string.Empty)));
        }

        public static List<ProcessDefinitionGuardFindingDto> Findings(GuardResult result)
        {
            return
            [
                .. result.Findings.Select(f => new ProcessDefinitionGuardFindingDto
                {
                    Code = f.Code, Message = f.Message, Line = f.Line, Column = f.Column, IsWarning = f.IsWarning
                })
            ];
        }

        public static Dictionary<string, object?> Variables(IStringLocalizer strings,
            IReadOnlyList<ProcessDryRunPairDto>? pairs)
        {
            var result = new Dictionary<string, object?>(StringComparer.Ordinal);

            if (pairs is null)
            {
                return result;
            }

            if (pairs.Count > MaximumVariables)
            {
                throw Invalid(strings, "Variables", ProcessDryRunResources.VariablesMaxCount, "VariablesMaximumCount",
                    MaximumVariables);
            }

            foreach (var pair in pairs)
            {
                var name = pair.Name?.Trim() ?? string.Empty;

                if (!VariableName().IsMatch(name))
                {
                    throw Invalid(strings, "Variables", ProcessDryRunResources.VariableNameInvalid,
                        "VariableNameInvalid");
                }

                var value = pair.Value ?? string.Empty;

                if (value.Length > MaximumValueCharacters)
                {
                    throw Invalid(strings, "Variables", ProcessDryRunResources.VariableValueMaxLength,
                        "VariableValueMaximumLength", MaximumValueCharacters);
                }

                result[name] = ProcessDryRunValues.ParseText(value);
            }

            return result;
        }

        public static Dictionary<string, string> Choices(IStringLocalizer strings,
            IReadOnlyList<ProcessDryRunPairDto>? pairs)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);

            if (pairs is null)
            {
                return result;
            }

            if (pairs.Count > MaximumChoices)
            {
                throw Invalid(strings, "Choices", ProcessDryRunResources.ChoicesMaxCount, "ChoicesMaximumCount",
                    MaximumChoices);
            }

            foreach (var pair in pairs)
            {
                if (string.IsNullOrWhiteSpace(pair.Name) || pair.Name.Length > MaximumKeyCharacters
                                                         || (pair.Value?.Length ?? 0) > MaximumKeyCharacters)
                {
                    throw Invalid(strings, "Choices", ProcessDryRunResources.ChoiceInvalid, "ChoiceInvalid",
                        MaximumKeyCharacters);
                }

                result[pair.Name] = pair.Value ?? string.Empty;
            }

            return result;
        }

        public static Dictionary<string, string> Results(IStringLocalizer strings,
            IReadOnlyList<ProcessDryRunPairDto>? pairs)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);

            if (pairs is null)
            {
                return result;
            }

            if (pairs.Count > MaximumResults)
            {
                throw Invalid(strings, "Results", ProcessDryRunResources.ResultsMaxCount, "ResultsMaximumCount",
                    MaximumResults);
            }

            foreach (var pair in pairs)
            {
                var value = pair.Value ?? string.Empty;

                if (string.IsNullOrWhiteSpace(pair.Name) || pair.Name.Length > MaximumKeyCharacters
                                                         || value.Length > MaximumResultCharacters)
                {
                    throw Invalid(strings, "Results", ProcessDryRunResources.ResultInvalid, "ResultInvalid",
                        MaximumResultCharacters);
                }

                if (value.Trim().Length > 0)
                {
                    try
                    {
                        JToken.Parse(value);
                    }
                    catch (Exception e) when (e is Newtonsoft.Json.JsonException)
                    {
                        throw Invalid(strings, "Results", ProcessDryRunResources.ResultJsonInvalid, "ResultJsonInvalid",
                            pair.Name);
                    }
                }

                result[pair.Name] = value;
            }

            return result;
        }

        public static IReadOnlySet<string> Failing(IStringLocalizer strings, IReadOnlyList<string?>? ids)
        {
            if ((ids?.Count ?? 0) > MaximumChoices ||
                ids?.Any(i => i is null || i.Length > MaximumKeyCharacters) == true)
            {
                throw Invalid(strings, "FailingSteps", ProcessDryRunResources.FailingStepsInvalid,
                    "FailingStepsInvalid");
            }

            return ids is null ? new HashSet<string>() : ids.OfType<string>().ToHashSet(StringComparer.Ordinal);
        }

        public static ProcessDryRunResultDto ToDto(ProcessDryRunResult result,
            IReadOnlyList<ProcessDefinitionGuardFindingDto> findings)
        {
            return new ProcessDryRunResultDto(true, findings, result.Completed, result.Outcome, result.OutcomeElementId,
                result.Problem is null
                    ? null
                    : new ProcessDryRunProblemDto(result.Problem.ElementId, result.Problem.Code,
                        result.Problem.Message),
                [
                    .. result.Steps.Select(s => new ProcessDryRunStepDto(s.Sequence, s.ElementId, s.Name, s.Kind,
                        s.Sentence,
                        s.FlowId))
                ],
                result.FlowsTaken,
                [.. result.Variables.Select(v => new ProcessDryRunPairDto(v.Name, v.Value))],
                [
                    .. result.Decisions.Select(d => new ProcessDryRunDecisionDto(d.ElementId, d.Name,
                        DecisionKindId(d.Kind),
                        [.. d.Options.Select(o => new ProcessDryRunOptionDto(o.Key, o.Label))], d.Used))
                ],
                [
                    .. result.Simulated.Select(s => new ProcessDryRunSimulatedDto(s.ElementId, s.Name,
                        SimulatedKindId(s.Kind), s.Target,
                        AccessId(s.Access), [.. s.Arguments.Select(a => new ProcessDryRunPairDto(a.Name, a.Value))],
                        s.Result))
                ],
                [.. result.Unreached.Select(u => new ProcessDryRunUnreachedDto(u.ElementId, u.Name))]);
        }

        private static int DecisionKindId(string kind)
        {
            return (int)(kind == "wait" ? ProcessDryRunDecisionKind.Wait : ProcessDryRunDecisionKind.Task);
        }

        private static int SimulatedKindId(string kind)
        {
            return (int)(kind switch
            {
                "notify" => ProcessDryRunSimulatedKind.Notify,
                "agent" => ProcessDryRunSimulatedKind.Agent,
                "step" => ProcessDryRunSimulatedKind.Step,
                "decision-table" => ProcessDryRunSimulatedKind.DecisionTable,
                _ => ProcessDryRunSimulatedKind.Tool
            });
        }

        private static int AccessId(string access)
        {
            return (int)(access switch
            {
                "Read" => ProcessToolAccess.Read,
                "Write" => ProcessToolAccess.Write,
                _ => ProcessToolAccess.Unknown
            });
        }

        private static DtoValidationException Invalid(IStringLocalizer strings, string propertyName,
            string resourceKey, string errorCode, params object[] arguments)
        {
            return new DtoValidationException(new ValidationResult(
            [
                new ValidationFailure(propertyName, string.Format(strings[resourceKey], arguments))
                {
                    ErrorCode = errorCode
                }
            ]));
        }
    }
}