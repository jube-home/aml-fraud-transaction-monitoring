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
using Jube.Dto.Repository.ProcessDefinition;
using Jube.Dto.Repository.ProcessDryRun;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Process.DryRun.Models;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Process.DryRun
{
    public static class ProcessDryRunRequests
    {
        public const int MaximumVariables = 50;
        public const int MaximumValueCharacters = 1_000;
        public const int MaximumChoices = 200;
        public const int MaximumResults = 100;
        public const int MaximumResultCharacters = 20_000;
        public const int MaximumKeyCharacters = 200;
        public const string DraftName = "dry-run";

        private static readonly Regex variableName = new("^[A-Za-z_][A-Za-z0-9_]{0,63}$", RegexOptions.Compiled);

        public static GuardResult Inspect(IProcessDefinitionGuard guard, int tenantRegistryId, string? content)
        {
            return guard.Inspect(new ProcessDefinitionSubmission(tenantRegistryId, ProcessDefinitionKind.Bpmn,
                DraftName, Encoding.UTF8.GetBytes(content ?? string.Empty)));
        }

        public static List<ProcessGuardFindingDto> Findings(GuardResult result)
        {
            return [.. result.Findings.Select(f => new ProcessGuardFindingDto
            {
                Code = f.Code, Message = f.Message, Line = f.Line, Column = f.Column, IsWarning = f.IsWarning
            })];
        }

        public static Dictionary<string, object?> Variables(IReadOnlyList<ProcessDryRunPairDto>? pairs)
        {
            var result = new Dictionary<string, object?>(StringComparer.Ordinal);

            if (pairs is null)
            {
                return result;
            }

            if (pairs.Count > MaximumVariables)
            {
                throw new ValidationException($"No more than {MaximumVariables} start variables are allowed.");
            }

            foreach (var pair in pairs)
            {
                var name = pair.Name?.Trim() ?? string.Empty;

                if (!variableName.IsMatch(name))
                {
                    throw new ValidationException(
                        "A variable name starts with a letter or underscore and uses only letters, digits and underscores, up to 64 characters.");
                }

                var value = pair.Value ?? string.Empty;

                if (value.Length > MaximumValueCharacters)
                {
                    throw new ValidationException($"A variable value is limited to {MaximumValueCharacters} characters.");
                }

                result[name] = ProcessDryRunValues.ParseText(value);
            }

            return result;
        }

        public static Dictionary<string, string> Choices(IReadOnlyList<ProcessDryRunPairDto>? pairs)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);

            if (pairs is null)
            {
                return result;
            }

            if (pairs.Count > MaximumChoices)
            {
                throw new ValidationException($"No more than {MaximumChoices} choices are allowed.");
            }

            foreach (var pair in pairs)
            {
                if (string.IsNullOrWhiteSpace(pair.Name) || pair.Name.Length > MaximumKeyCharacters
                                                          || (pair.Value?.Length ?? 0) > MaximumKeyCharacters)
                {
                    throw new ValidationException($"A choice names an element and a value of up to {MaximumKeyCharacters} characters.");
                }

                result[pair.Name] = pair.Value ?? string.Empty;
            }

            return result;
        }

        public static Dictionary<string, string> Results(IReadOnlyList<ProcessDryRunPairDto>? pairs)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);

            if (pairs is null)
            {
                return result;
            }

            if (pairs.Count > MaximumResults)
            {
                throw new ValidationException($"No more than {MaximumResults} simulated results are allowed.");
            }

            foreach (var pair in pairs)
            {
                var value = pair.Value ?? string.Empty;

                if (string.IsNullOrWhiteSpace(pair.Name) || pair.Name.Length > MaximumKeyCharacters
                                                          || value.Length > MaximumResultCharacters)
                {
                    throw new ValidationException(
                        $"A simulated result names a step and holds up to {MaximumResultCharacters} characters of JSON.");
                }

                if (value.Trim().Length > 0)
                {
                    try
                    {
                        JToken.Parse(value);
                    }
                    catch (Exception e) when (e is Newtonsoft.Json.JsonException)
                    {
                        throw new ValidationException($"The simulated result for '{pair.Name}' is not valid JSON.");
                    }
                }

                result[pair.Name] = value;
            }

            return result;
        }

        public static IReadOnlySet<string> Failing(IReadOnlyList<string>? ids)
        {
            if ((ids?.Count ?? 0) > MaximumChoices || ids?.Any(i => i is null || i.Length > MaximumKeyCharacters) == true)
            {
                throw new ValidationException("Too many failing steps, or a step name is too long.");
            }

            return ids is null ? new HashSet<string>() : ids.ToHashSet(StringComparer.Ordinal);
        }

        public static ProcessDryRunResultDto ToDto(ProcessDryRunResult result, IReadOnlyList<ProcessGuardFindingDto> findings)
        {
            return new ProcessDryRunResultDto(true, findings, result.Completed, result.Outcome, result.OutcomeElementId,
                result.Problem is null
                    ? null
                    : new ProcessDryRunProblemDto(result.Problem.ElementId, result.Problem.Code, result.Problem.Message),
                [.. result.Steps.Select(s => new ProcessDryRunStepDto(s.Sequence, s.ElementId, s.Name, s.Kind, s.Sentence,
                    s.FlowId))],
                result.FlowsTaken,
                [.. result.Variables.Select(v => new ProcessDryRunPairDto(v.Name, v.Value))],
                [.. result.Decisions.Select(d => new ProcessDryRunDecisionDto(d.ElementId, d.Name, d.Kind,
                    [.. d.Options.Select(o => new ProcessDryRunOptionDto(o.Key, o.Label))], d.Used))],
                [.. result.Simulated.Select(s => new ProcessDryRunSimulatedDto(s.ElementId, s.Name, s.Kind, s.Target,
                    s.Access, [.. s.Arguments.Select(a => new ProcessDryRunPairDto(a.Name, a.Value))], s.Result))],
                [.. result.Unreached.Select(u => new ProcessDryRunUnreachedDto(u.ElementId, u.Name))]);
        }
    }
}
