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
using Jube.Data.Query.GetAskJoobyRunMonitorTurnFactsQuery;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Dto.Query.AskJoobyRunMonitor;
using Jube.Service.Query.AskJoobyRunMonitor.Models;
using Jube.Data.Query.Models;

namespace Jube.Service.Query.AskJoobyRunMonitor
{
    public static class AskJoobyRunPathBuilder
    {
        public const string PlanTool = "WritePlan";
        public const string AlignmentNone = "None";
        public const string AlignmentOnPlan = "OnPlan";
        public const string AlignmentOffPlan = "OffPlan";
        public const string AlignmentRepeat = "Repeat";

        private static readonly string[] spawnTools = ["SpawnAgent", "SpawnAgents"];

        public static AskJoobyRunPathResult Build(GetAskJoobyRunMonitorTurnFactsQueryRunDto root,
            IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryRunDto> runs,
            IReadOnlyList<AskJoobyRunMonitorTurnToolCallDto> toolCalls,
            string outcome, IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryEventDto>? events = null)
        {
            var rootCalls = toolCalls.Where(w => w.RunId == root.Id).OrderBy(o => o.CreatedDate ?? DateTime.MinValue)
                .ThenBy(o => o.Id).ToList();

            var planEvents = (events ?? [])
                .Where(w => w.KindId is (short)AskJoobyTurnEventKind.PlanWritten
                    or (short)AskJoobyTurnEventKind.PlanUpdated)
                .OrderBy(o => o.Id).ToList();

            var fromEvents = planEvents.Count > 0;

            var revisions = fromEvents ? RevisionsFromEvents(planEvents) : Revisions(rootCalls);
            var accepted = revisions.Where(w => w.Accepted).ToList();
            var finalPlan = accepted.Count == 0 ? null : accepted[^1];

            var children = runs.Where(w => w.ParentRunId == root.Id)
                .OrderBy(o => o.CreatedDate ?? DateTime.MinValue).ThenBy(o => o.Id).ToList();

            var delegations = new List<AskJoobyRunPathDelegation>();

            foreach (var child in children)
            {
                var plan = accepted.LastOrDefault(w => (w.CreatedDate ?? DateTime.MinValue)
                                                       <= (child.CreatedDate ?? DateTime.MinValue));

                delegations.Add(child.PlanAlignmentId is { } stored
                    ? new AskJoobyRunPathDelegation(child, plan, StoredAlignment(stored), child.PlanStepNumber)
                    : Align(child, plan, delegations));
            }

            var alignments = delegations.ToDictionary(k => k.Run.Id,
                v => new AskJoobyRunPathAlignment(v.Alignment, v.Step));

            var steps = StepsWithStatus(finalPlan, delegations, runs, root.Id, fromEvents);

            var items = Items(rootCalls, revisions, delegations, runs, events ?? []);

            var first = items.FirstOrDefault(f => f.Alignment is AlignmentOffPlan or AlignmentRepeat);

            var path = new AskJoobyRunMonitorPathDto
            {
                HasPlan = accepted.Count > 0,
                StepStatusFromEvents = fromEvents,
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

            var repeatRefusals = items.Count(c =>
                c is { KindId: (int)AskJoobyRunMonitorPathItemKind.SpawnRefusal, Alignment: AlignmentRepeat });

            return new AskJoobyRunPathResult(path, alignments,
                delegations.Count(c => c.Alignment is AlignmentOffPlan or AlignmentRepeat) + repeatRefusals,
                steps.Count,
                steps.Count(c => c.Delegations > 0));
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

        private static List<AskJoobyRunMonitorPathRevisionDto> RevisionsFromEvents(
            IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryEventDto> planEvents)
        {
            var revisions = new List<AskJoobyRunMonitorPathRevisionDto>();

            foreach (var planEvent in planEvents)
            {
                try
                {
                    using var document = JsonDocument.Parse(planEvent.DetailJson ?? "{}");
                    var root = document.RootElement;

                    var steps = new List<AskJoobyRunMonitorPathStepDto>();

                    if (root.TryGetProperty("steps", out var stepArray) && stepArray.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var element in stepArray.EnumerateArray())
                        {
                            steps.Add(new AskJoobyRunMonitorPathStepDto
                            {
                                Number = steps.Count + 1,
                                Step = Text(element, "step") ?? string.Empty,
                                Specialist = Text(element, "specialist"),
                                Stable = Text(element, "stable"),
                                Check = Text(element, "check"),
                                StatusId = StatusId(Text(element, "status"))
                            });
                        }
                    }

                    revisions.Add(new AskJoobyRunMonitorPathRevisionDto
                    {
                        Number = root.TryGetProperty("revision", out var revision) && revision.TryGetInt32(out var n)
                            ? n
                            : revisions.Count + 1,
                        CreatedDate = planEvent.CreatedDate,
                        Accepted = steps.Count > 0,
                        Reason = Text(root, "reason"),
                        Replan =
                            root.TryGetProperty("replan", out var replan) && replan.ValueKind == JsonValueKind.True,
                        Steps = steps
                    });
                }
                // codeql[cs/empty-catch-block]
                catch (JsonException)
                {
                }
            }

            return revisions;
        }

        private static string StoredAlignment(byte stored)
        {
            return stored switch
            {
                1 => AlignmentOnPlan,
                2 => AlignmentOffPlan,
                3 => AlignmentRepeat,
                _ => AlignmentNone
            };
        }

        private static int StatusId(string? status)
        {
            return (int)(status switch
            {
                "in_progress" => AskJoobyRunMonitorPathStepStatus.InProgress,
                "done" => AskJoobyRunMonitorPathStepStatus.Done,
                "blocked" => AskJoobyRunMonitorPathStepStatus.Blocked,
                "skipped" => AskJoobyRunMonitorPathStepStatus.Skipped,
                "returned" => AskJoobyRunMonitorPathStepStatus.Returned,
                _ => AskJoobyRunMonitorPathStepStatus.Pending
            });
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
                            StatusId = (int)AskJoobyRunMonitorPathStepStatus.NoEvidence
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
            // ReSharper disable once ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator, LoopCanBeConvertedToQuery
            foreach (var property in element.EnumerateObject())
            {
                if (!string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)
                    || property.Value.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                var value = property.Value.GetString();

                return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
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

        private static AskJoobyRunPathDelegation Align(GetAskJoobyRunMonitorTurnFactsQueryRunDto child,
            AskJoobyRunMonitorPathRevisionDto? plan,
            IReadOnlyList<AskJoobyRunPathDelegation> earlier)
        {
            if (plan is null)
            {
                return new AskJoobyRunPathDelegation(child, null, AlignmentNone, null);
            }

            var task = Normalise(child.Task);

            var repeated = earlier.FirstOrDefault(f =>
                string.Equals(f.Run.AgentType, child.AgentType, StringComparison.OrdinalIgnoreCase)
                && task.Length > 0 && Normalise(f.Run.Task) == task);

            if (repeated is not null)
            {
                return new AskJoobyRunPathDelegation(child, plan, AlignmentRepeat, repeated.Step);
            }

            var exact = plan.Steps.FirstOrDefault(f =>
                string.Equals(f.Specialist, child.AgentType, StringComparison.OrdinalIgnoreCase));

            if (exact is not null)
            {
                return new AskJoobyRunPathDelegation(child, plan, AlignmentOnPlan, exact.Number);
            }

            var stable = StableOf(child.AgentType);

            var byStable = stable is null
                ? null
                : plan.Steps.FirstOrDefault(f => string.Equals(f.Stable, stable, StringComparison.OrdinalIgnoreCase));

            return byStable is null
                ? new AskJoobyRunPathDelegation(child, plan, AlignmentOffPlan, null)
                : new AskJoobyRunPathDelegation(child, plan, AlignmentOnPlan, byStable.Number);
        }

        private static List<AskJoobyRunMonitorPathStepDto> StepsWithStatus(AskJoobyRunMonitorPathRevisionDto? plan,
            IReadOnlyList<AskJoobyRunPathDelegation> delegations,
            IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryRunDto> runs, int rootId,
            bool fromEvents)
        {
            if (plan is null)
            {
                return [];
            }

            return
            [
                .. plan.Steps.Select(s =>
                {
                    var count = delegations.Count(c => c.Step == s.Number && c.Alignment is AlignmentOnPlan
                                    or AlignmentRepeat)
                                + (s.Specialist is null
                                    ? 0
                                    : runs.Count(c => c.ParentRunId != rootId && c.ParentRunId != null
                                                                              && string.Equals(c.AgentType,
                                                                                  s.Specialist,
                                                                                  StringComparison.OrdinalIgnoreCase)));

                    return new AskJoobyRunMonitorPathStepDto
                    {
                        Number = s.Number,
                        Step = s.Step,
                        Specialist = s.Specialist,
                        Stable = s.Stable,
                        Check = s.Check,
                        Delegations = count,
                        StatusId = fromEvents
                            ? s.StatusId
                            : (int)(count > 0
                                ? AskJoobyRunMonitorPathStepStatus.Delegated
                                : AskJoobyRunMonitorPathStepStatus.NoEvidence)
                    };
                })
            ];
        }

        private static List<AskJoobyRunMonitorPathItemDto> Items(
            IReadOnlyList<AskJoobyRunMonitorTurnToolCallDto> rootCalls,
            IReadOnlyList<AskJoobyRunMonitorPathRevisionDto> revisions,
            IReadOnlyList<AskJoobyRunPathDelegation> delegations,
            IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryRunDto> runs,
            IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryEventDto> events)
        {
            var items = new List<(DateTime When, int Order, int Id, AskJoobyRunMonitorPathItemDto Item)>();

            foreach (var refusal in events.Where(w => w.KindId == (short)AskJoobyTurnEventKind.Refusal))
            {
                var reason = RefusalReason(refusal.DetailJson);

                if (reason is "DuplicateSpawn" or "SpawnCap" or "OffPlanSpawn")
                {
                    items.Add((refusal.CreatedDate ?? DateTime.MinValue, 2, refusal.Id,
                        new AskJoobyRunMonitorPathItemDto
                        {
                            KindId = (int)AskJoobyRunMonitorPathItemKind.SpawnRefusal,
                            Name = RefusalAgent(refusal.DetailJson),
                            StatusId = (int)Enum.Parse<AskJoobyRunMonitorPathItemStatus>(reason),
                            StartedDate = refusal.CreatedDate,
                            Alignment = reason switch
                            {
                                "DuplicateSpawn" => AlignmentRepeat,
                                "OffPlanSpawn" => AlignmentOffPlan,
                                _ => AlignmentNone
                            }
                        }));

                    continue;
                }

                items.Add((refusal.CreatedDate ?? DateTime.MinValue, 0, refusal.Id, new AskJoobyRunMonitorPathItemDto
                {
                    KindId = (int)AskJoobyRunMonitorPathItemKind.Refusal,
                    Name = reason,
                    StatusId = (int)AskJoobyRunMonitorPathItemStatus.Refused,
                    StartedDate = refusal.CreatedDate,
                    Alignment = AlignmentNone
                }));
            }

            items.AddRange(revisions.Select(revision => (revision.CreatedDate ?? DateTime.MinValue, 0,
                revision.Number,
                new AskJoobyRunMonitorPathItemDto
                {
                    KindId = (int)AskJoobyRunMonitorPathItemKind.Plan,
                    Name = revision.Number.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    StatusId = (int)(revision.Accepted
                        ? AskJoobyRunMonitorPathItemStatus.Completed
                        : AskJoobyRunMonitorPathItemStatus.Refused),
                    StartedDate = revision.CreatedDate,
                    Alignment = AlignmentNone
                })));

            items.AddRange(rootCalls.Where(w => w.ToolName != PlanTool && !spawnTools.Contains(w.ToolName))
                .Select(call => (call.CreatedDate ?? DateTime.MinValue, 1, call.Id, new AskJoobyRunMonitorPathItemDto
                {
                    KindId = (int)AskJoobyRunMonitorPathItemKind.ToolCall,
                    Name = call.ToolName,
                    ToolCallId = call.Id,
                    StatusId = ItemStatusOfTool(call.StatusId),
                    DurationMs = call.DurationMs,
                    StartedDate = call.CreatedDate,
                    Alignment = AlignmentNone
                })));

            items.AddRange(delegations.Select(delegation => (delegation.Run.CreatedDate ?? DateTime.MinValue, 2,
                delegation.Run.Id,
                new AskJoobyRunMonitorPathItemDto
                {
                    KindId = (int)AskJoobyRunMonitorPathItemKind.Delegation,
                    Name = delegation.Run.AgentType,
                    RunId = delegation.Run.Id,
                    StatusId = ItemStatusOfRun(delegation.Run.StatusId),
                    DurationMs = delegation.Run.DurationMs,
                    StartedDate = delegation.Run.CreatedDate,
                    Alignment = delegation.Alignment,
                    PlanStepNumber = delegation.Step,
                    Descendants = Descendants(delegation.Run.Id, runs)
                })));

            var ordered = items.OrderBy(o => o.When).ThenBy(o => o.Order).ThenBy(o => o.Id).Select(s => s.Item)
                .ToList();

            for (var i = 0; i < ordered.Count; i++)
            {
                ordered[i].Sequence = i + 1;
            }

            return ordered;
        }

        private static string? RefusalAgent(string? detailJson)
        {
            try
            {
                using var document = JsonDocument.Parse(detailJson ?? "{}");

                return Text(document.RootElement, "agent");
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static string RefusalReason(string? detailJson)
        {
            try
            {
                using var document = JsonDocument.Parse(detailJson ?? "{}");

                return Text(document.RootElement, "reason") ?? "Refused";
            }
            catch (JsonException)
            {
                return "Refused";
            }
        }

        private static int Descendants(int runId, IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryRunDto> runs)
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

        public static bool IsSpawnTool(string? toolName)
        {
            return toolName is not null && spawnTools.Contains(toolName);
        }

        public static int ToolStatusId(byte? statusId)
        {
            return statusId switch
            {
                (byte)AskJoobyToolCallStatus.Failed => (int)AskJoobyToolCallStatus.Failed,
                (byte)AskJoobyToolCallStatus.Running => (int)AskJoobyToolCallStatus.Running,
                _ => (int)AskJoobyToolCallStatus.Completed
            };
        }

        public static int RunStatusId(byte? statusId)
        {
            return statusId switch
            {
                (byte)AskJoobyRunStatus.Failed => (int)AskJoobyRunStatus.Failed,
                (byte)AskJoobyRunStatus.Cancelled => (int)AskJoobyRunStatus.Cancelled,
                (byte)AskJoobyRunStatus.Completed => (int)AskJoobyRunStatus.Completed,
                _ => (int)AskJoobyRunStatus.Running
            };
        }

        private static int ItemStatusOfTool(byte? statusId)
        {
            return (int)(statusId switch
            {
                (byte)AskJoobyToolCallStatus.Failed => AskJoobyRunMonitorPathItemStatus.Failed,
                (byte)AskJoobyToolCallStatus.Running => AskJoobyRunMonitorPathItemStatus.Running,
                _ => AskJoobyRunMonitorPathItemStatus.Completed
            });
        }

        private static int ItemStatusOfRun(byte? statusId)
        {
            return (int)(statusId switch
            {
                (byte)AskJoobyRunStatus.Failed => AskJoobyRunMonitorPathItemStatus.Failed,
                (byte)AskJoobyRunStatus.Cancelled => AskJoobyRunMonitorPathItemStatus.Cancelled,
                (byte)AskJoobyRunStatus.Completed => AskJoobyRunMonitorPathItemStatus.Completed,
                _ => AskJoobyRunMonitorPathItemStatus.Running
            });
        }
    }
}