/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Text;
using System.Text.Json;
using Jube.AskJooby.Agents.Basic;
using Jube.Data.Query.AskJoobyRunMonitorTurnFactsQuery;
using Jube.Data.Repository.Models;
using Jube.Dto.AskJoobyRunMonitor;
using Jube.Service.AskJoobyRunMonitor.Models;

namespace Jube.Service.AskJoobyRunMonitor
{
    public static class AskJoobyRunPathBuilder
    {
        public const string PlanTool = "WritePlan";
        public const string AlignmentNone = "None";
        public const string AlignmentOnPlan = "OnPlan";
        public const string AlignmentOffPlan = "OffPlan";
        public const string AlignmentRepeat = "Repeat";
        public const string StepDelegated = "Delegated";
        public const string StepNoEvidence = "NoEvidence";

        private static readonly string[] spawnTools = ["SpawnAgent", "SpawnAgents"];

        private sealed record Delegation(
            AskJoobyRunMonitorTurnRunDto Run,
            AskJoobyRunMonitorPathRevisionDto? Plan,
            string Alignment,
            int? Step);

        public static AskJoobyRunPathResult Build(AskJoobyRunMonitorTurnRunDto root,
            IReadOnlyList<AskJoobyRunMonitorTurnRunDto> runs, IReadOnlyList<AskJoobyRunMonitorTurnToolCallDto> toolCalls,
            string outcome)
        {
            var rootCalls = toolCalls.Where(w => w.RunId == root.Id).OrderBy(o => o.CreatedDate ?? DateTime.MinValue)
                .ThenBy(o => o.Id).ToList();

            var revisions = Revisions(rootCalls);
            var accepted = revisions.Where(w => w.Accepted).ToList();
            var finalPlan = accepted.Count == 0 ? null : accepted[^1];

            var children = runs.Where(w => w.ParentRunId == root.Id)
                .OrderBy(o => o.CreatedDate ?? DateTime.MinValue).ThenBy(o => o.Id).ToList();

            var delegations = new List<Delegation>();

            foreach (var child in children)
            {
                var plan = accepted.LastOrDefault(w => (w.CreatedDate ?? DateTime.MinValue)
                                                       <= (child.CreatedDate ?? DateTime.MinValue));

                delegations.Add(Align(child, plan, delegations));
            }

            var alignments = delegations.ToDictionary(k => k.Run.Id,
                v => new AskJoobyRunPathAlignment(v.Alignment, v.Step));

            var steps = StepsWithStatus(finalPlan, delegations, runs, root.Id);

            var items = Items(rootCalls, revisions, delegations, runs);

            var first = items.FirstOrDefault(f => f.Alignment is AlignmentOffPlan or AlignmentRepeat);

            var path = new AskJoobyRunMonitorPathDto
            {
                HasPlan = accepted.Count > 0,
                Revisions = revisions,
                Steps = steps,
                Items = items,
                Marker = first is null
                    ? null
                    : new AskJoobyRunMonitorPathMarkerDto
                    {
                        Sequence = first.Sequence,
                        Reason = first.Alignment == AlignmentRepeat ? "DuplicateDelegation" : "UnplannedSpecialist",
                        Subject = first.Name,
                        Outcome = outcome
                    }
            };

            return new AskJoobyRunPathResult(path, alignments,
                delegations.Count(c => c.Alignment is AlignmentOffPlan or AlignmentRepeat), steps.Count,
                steps.Count(c => c.Status == StepDelegated));
        }

        private static List<AskJoobyRunMonitorPathRevisionDto> Revisions(
            IReadOnlyList<AskJoobyRunMonitorTurnToolCallDto> rootCalls)
        {
            var revisions = new List<AskJoobyRunMonitorPathRevisionDto>();

            foreach (var call in rootCalls.Where(w => w.ToolName == PlanTool))
            {
                var steps = ParseSteps(call.Arguments);

                revisions.Add(new AskJoobyRunMonitorPathRevisionDto
                {
                    Number = revisions.Count + 1,
                    CreatedDate = call.CreatedDate,
                    Accepted = call.StatusId != (byte)AskJoobyToolCallStatus.Failed && steps.Count > 0,
                    Steps = steps
                });
            }

            return revisions;
        }

        private static List<AskJoobyRunMonitorPathStepDto> ParseSteps(string? arguments)
        {
            var steps = new List<AskJoobyRunMonitorPathStepDto>();

            if (string.IsNullOrWhiteSpace(arguments))
            {
                return steps;
            }

            try
            {
                using var document = JsonDocument.Parse(arguments);

                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    return steps;
                }

                foreach (var property in document.RootElement.EnumerateObject())
                {
                    if (!string.Equals(property.Name, "steps", StringComparison.OrdinalIgnoreCase)
                        || property.Value.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    foreach (var element in property.Value.EnumerateArray())
                    {
                        if (element.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }

                        var specialist = Text(element, "specialist");
                        var stable = Text(element, "stable");

                        steps.Add(new AskJoobyRunMonitorPathStepDto
                        {
                            Number = steps.Count + 1,
                            Step = Text(element, "step") ?? string.Empty,
                            Specialist = specialist,
                            Stable = stable ?? (specialist is null ? null : StableOf(specialist)),
                            Check = Text(element, "check"),
                            Status = StepNoEvidence
                        });
                    }
                }
            }
            catch (JsonException)
            {
                return [];
            }

            return steps;
        }

        private static string? Text(JsonElement element, string name)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)
                    && property.Value.ValueKind == JsonValueKind.String)
                {
                    var value = property.Value.GetString();

                    return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
                }
            }

            return null;
        }

        private static string? StableOf(string? agent)
        {
            if (string.IsNullOrWhiteSpace(agent))
            {
                return null;
            }

            if (AgentDefinitions.HierarchyDomainOf.TryGetValue(agent, out var owner))
            {
                return owner;
            }

            return AgentDefinitions.HierarchyDomainOf.Values.Contains(agent, StringComparer.OrdinalIgnoreCase)
                ? agent
                : null;
        }

        private static string Normalise(string? task)
        {
            if (string.IsNullOrWhiteSpace(task))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(task.Length);
            var space = false;

            foreach (var character in task.Trim())
            {
                if (char.IsWhiteSpace(character))
                {
                    space = true;

                    continue;
                }

                if (space && builder.Length > 0)
                {
                    builder.Append(' ');
                }

                space = false;
                builder.Append(char.ToLowerInvariant(character));
            }

            return builder.ToString();
        }

        private static Delegation Align(AskJoobyRunMonitorTurnRunDto child, AskJoobyRunMonitorPathRevisionDto? plan,
            IReadOnlyList<Delegation> earlier)
        {
            if (plan is null)
            {
                return new Delegation(child, null, AlignmentNone, null);
            }

            var task = Normalise(child.Task);

            var repeated = earlier.FirstOrDefault(f =>
                string.Equals(f.Run.AgentType, child.AgentType, StringComparison.OrdinalIgnoreCase)
                && task.Length > 0 && Normalise(f.Run.Task) == task);

            if (repeated is not null)
            {
                return new Delegation(child, plan, AlignmentRepeat, repeated.Step);
            }

            var exact = plan.Steps.FirstOrDefault(f =>
                string.Equals(f.Specialist, child.AgentType, StringComparison.OrdinalIgnoreCase));

            if (exact is not null)
            {
                return new Delegation(child, plan, AlignmentOnPlan, exact.Number);
            }

            var stable = StableOf(child.AgentType);

            var byStable = stable is null
                ? null
                : plan.Steps.FirstOrDefault(f => string.Equals(f.Stable, stable, StringComparison.OrdinalIgnoreCase));

            return byStable is null
                ? new Delegation(child, plan, AlignmentOffPlan, null)
                : new Delegation(child, plan, AlignmentOnPlan, byStable.Number);
        }

        private static List<AskJoobyRunMonitorPathStepDto> StepsWithStatus(AskJoobyRunMonitorPathRevisionDto? plan,
            IReadOnlyList<Delegation> delegations, IReadOnlyList<AskJoobyRunMonitorTurnRunDto> runs, int rootId)
        {
            if (plan is null)
            {
                return [];
            }

            return [.. plan.Steps.Select(s =>
            {
                var count = delegations.Count(c => c.Step == s.Number && c.Alignment is AlignmentOnPlan
                                or AlignmentRepeat)
                            + (s.Specialist is null
                                ? 0
                                : runs.Count(c => c.ParentRunId != rootId && c.ParentRunId != null
                                                  && string.Equals(c.AgentType, s.Specialist,
                                                      StringComparison.OrdinalIgnoreCase)));

                return new AskJoobyRunMonitorPathStepDto
                {
                    Number = s.Number,
                    Step = s.Step,
                    Specialist = s.Specialist,
                    Stable = s.Stable,
                    Check = s.Check,
                    Delegations = count,
                    Status = count > 0 ? StepDelegated : StepNoEvidence
                };
            })];
        }

        private static List<AskJoobyRunMonitorPathItemDto> Items(
            IReadOnlyList<AskJoobyRunMonitorTurnToolCallDto> rootCalls,
            IReadOnlyList<AskJoobyRunMonitorPathRevisionDto> revisions, IReadOnlyList<Delegation> delegations,
            IReadOnlyList<AskJoobyRunMonitorTurnRunDto> runs)
        {
            var items = new List<(DateTime When, int Order, int Id, AskJoobyRunMonitorPathItemDto Item)>();

            foreach (var revision in revisions)
            {
                items.Add((revision.CreatedDate ?? DateTime.MinValue, 0, revision.Number,
                    new AskJoobyRunMonitorPathItemDto
                    {
                        Kind = "Plan",
                        Name = revision.Number.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        Status = revision.Accepted ? "Completed" : "Refused",
                        StartedDate = revision.CreatedDate,
                        Alignment = AlignmentNone
                    }));
            }

            foreach (var call in rootCalls.Where(w => w.ToolName != PlanTool && !spawnTools.Contains(w.ToolName)))
            {
                items.Add((call.CreatedDate ?? DateTime.MinValue, 1, call.Id, new AskJoobyRunMonitorPathItemDto
                {
                    Kind = "ToolCall",
                    Name = call.ToolName,
                    ToolCallId = call.Id,
                    Status = ToolStatus(call.StatusId),
                    DurationMs = call.DurationMs,
                    StartedDate = call.CreatedDate,
                    Alignment = AlignmentNone
                }));
            }

            foreach (var delegation in delegations)
            {
                items.Add((delegation.Run.CreatedDate ?? DateTime.MinValue, 2, delegation.Run.Id,
                    new AskJoobyRunMonitorPathItemDto
                    {
                        Kind = "Delegation",
                        Name = delegation.Run.AgentType,
                        RunId = delegation.Run.Id,
                        Status = RunStatus(delegation.Run.StatusId),
                        DurationMs = delegation.Run.DurationMs,
                        StartedDate = delegation.Run.CreatedDate,
                        Alignment = delegation.Alignment,
                        PlanStepNumber = delegation.Step,
                        Descendants = Descendants(delegation.Run.Id, runs)
                    }));
            }

            var ordered = items.OrderBy(o => o.When).ThenBy(o => o.Order).ThenBy(o => o.Id).Select(s => s.Item)
                .ToList();

            for (var i = 0; i < ordered.Count; i++)
            {
                ordered[i].Sequence = i + 1;
            }

            return ordered;
        }

        private static int Descendants(int runId, IReadOnlyList<AskJoobyRunMonitorTurnRunDto> runs)
        {
            var total = 0;
            var frontier = new List<int> { runId };

            while (frontier.Count > 0)
            {
                var next = runs.Where(w => w.ParentRunId is { } p && frontier.Contains(p)).Select(s => s.Id).ToList();
                total += next.Count;
                frontier = next;
            }

            return total;
        }

        public static string ToolStatus(byte? statusId)
        {
            return statusId switch
            {
                (byte)AskJoobyToolCallStatus.Failed => "Failed",
                (byte)AskJoobyToolCallStatus.Running => "Running",
                _ => "Completed"
            };
        }

        public static string RunStatus(byte? statusId)
        {
            return statusId switch
            {
                (byte)AskJoobyRunStatus.Failed => "Failed",
                (byte)AskJoobyRunStatus.Cancelled => "Cancelled",
                (byte)AskJoobyRunStatus.Completed => "Completed",
                _ => "Running"
            };
        }
    }
}
