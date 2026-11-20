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

using Jube.AskJooby.Planning.Models;

namespace Jube.AskJooby.Planning
{
    public sealed class TurnPlan
    {
        private readonly Lock gate = new();
        private PlanSnapshot? snapshot;
        private int replans;

        public PlanSnapshot? Current
        {
            get
            {
                lock (gate)
                {
                    return snapshot;
                }
            }
        }

        public int Replans
        {
            get
            {
                lock (gate)
                {
                    return replans;
                }
            }
        }

        public PlanApplyResult Apply(IReadOnlyList<PlanStepState> steps, string? reason, int maxReplans)
        {
            lock (gate)
            {
                if (snapshot is null)
                {
                    snapshot = new PlanSnapshot(1, steps, reason);

                    return new PlanApplyResult(PlanApplyOutcome.Created, snapshot, [], replans);
                }

                if (!SameStructure(snapshot.Steps, steps))
                {
                    if (replans >= maxReplans)
                    {
                        return new PlanApplyResult(PlanApplyOutcome.Refused, snapshot, [], replans);
                    }

                    replans++;
                    snapshot = new PlanSnapshot(snapshot.Revision + 1, steps, reason);

                    return new PlanApplyResult(PlanApplyOutcome.Replanned, snapshot, [], replans);
                }

                var changes = steps
                    .Where((step, index) => step.Status != snapshot.Steps[index].Status)
                    .Select(step => new PlanChange(step.Number, snapshot.Steps[step.Number - 1].Status, step.Status))
                    .ToList();

                snapshot = new PlanSnapshot(snapshot.Revision + 1, steps, reason ?? snapshot.Reason);

                return new PlanApplyResult(PlanApplyOutcome.Updated, snapshot, changes, replans);
            }
        }

        public PlanApplyResult? Move(int number, PlanStepStatus to, params PlanStepStatus[] onlyFrom)
        {
            lock (gate)
            {
                if (snapshot is null || number < 1 || number > snapshot.Steps.Count)
                {
                    return null;
                }

                var existing = snapshot.Steps[number - 1];

                if (existing.Status == to || !onlyFrom.Contains(existing.Status))
                {
                    return null;
                }

                var steps = snapshot.Steps
                    .Select(step => step.Number == number ? step with { Status = to } : step)
                    .ToList();

                snapshot = new PlanSnapshot(snapshot.Revision + 1, steps, snapshot.Reason);

                return new PlanApplyResult(PlanApplyOutcome.Updated, snapshot,
                    [new PlanChange(number, existing.Status, to)], replans);
            }
        }

        private static bool SameStructure(IReadOnlyList<PlanStepState> before, IReadOnlyList<PlanStepState> after)
        {
            if (before.Count != after.Count)
            {
                return false;
            }

            for (var i = 0; i < before.Count; i++)
            {
                if (!string.Equals(Normalise(before[i].Step), Normalise(after[i].Step), StringComparison.Ordinal)
                    || !string.Equals(before[i].Specialist ?? string.Empty, after[i].Specialist ?? string.Empty,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        private static string Normalise(string text)
        {
            return string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                .ToLowerInvariant();
        }
    }
}
