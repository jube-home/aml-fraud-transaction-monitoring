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
using System.Text;
using System.Text.Json;
using Jube.AskJooby.Planning.Models;

namespace Jube.AskJooby.Planning
{
    public static class PlanText
    {
        public static string StatusName(PlanStepStatus status)
        {
            return status switch
            {
                PlanStepStatus.InProgress => "in_progress",
                PlanStepStatus.Done => "done",
                PlanStepStatus.Blocked => "blocked",
                PlanStepStatus.Skipped => "skipped",
                PlanStepStatus.Returned => "returned",
                _ => "pending"
            };
        }

        public static bool TryParseStatus(string? text, out PlanStepStatus status)
        {
            var key = (text ?? string.Empty).Trim().ToLowerInvariant().Replace('-', '_').Replace(' ', '_');

            switch (key)
            {
                case "":
                case "pending":
                case "todo":
                case "not_started":
                    status = PlanStepStatus.Pending;

                    return true;
                case "in_progress":
                case "inprogress":
                case "active":
                case "current":
                    status = PlanStepStatus.InProgress;

                    return true;
                case "done":
                case "completed":
                case "complete":
                    status = PlanStepStatus.Done;

                    return true;
                case "blocked":
                    status = PlanStepStatus.Blocked;

                    return true;
                case "returned":
                case "done_pending_check":
                    status = PlanStepStatus.Returned;

                    return true;
                case "skipped":
                case "skip":
                    status = PlanStepStatus.Skipped;

                    return true;
                default:
                    status = PlanStepStatus.Pending;

                    return false;
            }
        }

        public static string Mark(PlanStepStatus status)
        {
            return status switch
            {
                PlanStepStatus.InProgress => "[>]",
                PlanStepStatus.Done => "[x]",
                PlanStepStatus.Blocked => "[!]",
                PlanStepStatus.Skipped => "[-]",
                PlanStepStatus.Returned => "[~]",
                _ => "[ ]"
            };
        }

        public static string Who(PlanStepState step)
        {
            if (string.IsNullOrWhiteSpace(step.Specialist))
            {
                return "answered by you";
            }

            return step.Stable is null ? step.Specialist : $"{step.Stable} stable, {step.Specialist}";
        }

        public static string Settled(PlanSnapshot plan)
        {
            var blocked = plan.Steps.Where(step => step.Status == PlanStepStatus.Blocked)
                .Select(step => step.Number.ToString(CultureInfo.InvariantCulture)).ToList();

            return blocked.Count == 0
                ? "Every step is settled. Answer the caller now."
                : $"No step is left to work on, and step {string.Join(", ", blocked)} is blocked. Answer the caller "
                  + "now with what you have, and say plainly what was blocked and why.";
        }

        public static string Render(PlanSnapshot plan)
        {
            var builder = new StringBuilder();

            foreach (var step in plan.Steps)
            {
                builder.AppendLine(
                    $"{step.Number.ToString(CultureInfo.InvariantCulture)}. {Mark(step.Status)} {step.Step} -> {Who(step)}. Check: {step.Check}");
            }

            return builder.ToString().TrimEnd();
        }

        public static string RenderCompact(PlanSnapshot plan, int maxStepCharacters)
        {
            var builder = new StringBuilder();

            foreach (var step in plan.Steps)
            {
                var text = step.Step.Length > maxStepCharacters
                    ? step.Step[..maxStepCharacters].TrimEnd() + "..."
                    : step.Step;

                builder.AppendLine($"{step.Number.ToString(CultureInfo.InvariantCulture)}. {Mark(step.Status)} {text}");
            }

            return builder.ToString().TrimEnd();
        }

        public static string ToJson(PlanSnapshot plan, string? reason = null, IReadOnlyList<PlanChange>? changes = null,
            bool replan = false, bool automatic = false)
        {
            return JsonSerializer.Serialize(new
            {
                revision = plan.Revision,
                replan,
                auto = automatic,
                current = plan.Current?.Number,
                reason = reason ?? plan.Reason,
                steps = plan.Steps.Select(step => new
                {
                    number = step.Number,
                    step = step.Step,
                    status = StatusName(step.Status),
                    specialist = step.Specialist,
                    stable = step.Stable,
                    check = step.Check
                }),
                changes = changes?.Select(change => new
                {
                    number = change.Number,
                    from = StatusName(change.From),
                    to = StatusName(change.To)
                })
            });
        }
    }
}
