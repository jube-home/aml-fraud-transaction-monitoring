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
using Jube.AskJooby.Delegation.Models;
using Jube.AskJooby.Planning.Models;

namespace Jube.AskJooby.Delegation
{
    public sealed class DelegationPolicy(DelegationOptions options)
    {
        private const int ReportLines = 3;
        private const int ReportCharacters = 500;
        private const string AccountMarker = "\n\n[Turn so far:";

        private readonly Lock gate = new();
        private readonly List<SpawnRecord> spawns = [];
        private readonly Dictionary<string, int> sentBy = new(StringComparer.Ordinal);
        private readonly HashSet<string> offPlanRefused = new(StringComparer.OrdinalIgnoreCase);
        private int repeats;
        private int offPlan;

        public DelegationOptions Options => options;

        public int Repeats
        {
            get
            {
                lock (gate)
                {
                    return repeats;
                }
            }
        }

        public int OffPlanSpawns
        {
            get
            {
                lock (gate)
                {
                    return offPlan;
                }
            }
        }

        public SpawnDecision Admit(string spawnerRunId, int depth, string agentType, string task,
            PlanSnapshot? plan)
        {
            var tokens = TaskTokens.Of(task);

            lock (gate)
            {
                var earlier = spawns.FirstOrDefault(f =>
                    string.Equals(f.AgentType, agentType, StringComparison.OrdinalIgnoreCase)
                    && TaskTokens.Overlap(f.Tokens, tokens) >= options.DuplicateOverlap);

                if (earlier is not null)
                {
                    repeats++;

                    return new SpawnDecision(SpawnVerdict.Duplicate, SpawnAlignment.Repeat, null,
                        DelegationMessages.Duplicate(agentType, earlier.Report), -1);
                }

                var sent = sentBy.GetValueOrDefault(spawnerRunId);

                if (sent >= options.MaxSpawnsPerAgent)
                {
                    return new SpawnDecision(SpawnVerdict.CapReached, SpawnAlignment.None, null,
                        DelegationMessages.Cap(sent, options.MaxSpawnsPerAgent), -1);
                }

                var alignment = SpawnAlignment.None;
                int? step = null;

                if (depth == 0 && plan is not null)
                {
                    step = OpenStepFor(plan, agentType);

                    if (step is null)
                    {
                        if (offPlanRefused.Add(agentType))
                        {
                            return new SpawnDecision(SpawnVerdict.OffPlanRefused, SpawnAlignment.OffPlan, null,
                                DelegationMessages.OffPlan(agentType), -1);
                        }

                        alignment = SpawnAlignment.OffPlan;
                        offPlan++;
                    }
                    else
                    {
                        alignment = SpawnAlignment.OnPlan;
                    }
                }

                sentBy[spawnerRunId] = sent + 1;
                spawns.Add(new SpawnRecord(agentType, tokens));

                return new SpawnDecision(SpawnVerdict.Admit, alignment, step, null, spawns.Count - 1);
            }
        }

        public void RecordReport(int ticket, string report)
        {
            lock (gate)
            {
                if (ticket >= 0 && ticket < spawns.Count)
                {
                    spawns[ticket].Report = Excerpt(report);
                }
            }
        }

        public static string Excerpt(string report)
        {
            var cut = report.IndexOf(AccountMarker, StringComparison.Ordinal);
            var text = cut >= 0 ? report[..cut] : report;

            var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Take(ReportLines);

            var joined = string.Join("\n", lines);

            return joined.Length > ReportCharacters ? joined[..ReportCharacters].TrimEnd() + "..." : joined;
        }

        private static int? OpenStepFor(PlanSnapshot plan, string agentType)
        {
            var open = plan.Steps
                .Where(step => step.Status is PlanStepStatus.Pending or PlanStepStatus.InProgress
                    or PlanStepStatus.Returned)
                .OrderBy(step => step.Status == PlanStepStatus.InProgress ? 0 : 1)
                .ToList();

            var exact = open.FirstOrDefault(step =>
                string.Equals(step.Specialist, agentType, StringComparison.OrdinalIgnoreCase));

            if (exact is not null)
            {
                return exact.Number;
            }

            var stable = AgentDefinitions.HierarchyDomainOf.GetValueOrDefault(agentType)
                         ?? (AgentDefinitions.HierarchyDomainOf.Values.Contains(agentType,
                             StringComparer.OrdinalIgnoreCase)
                             ? agentType
                             : null);

            return stable is null
                ? null
                : open.FirstOrDefault(step => string.Equals(step.Stable, stable, StringComparison.OrdinalIgnoreCase))
                    ?.Number;
        }
    }
}
