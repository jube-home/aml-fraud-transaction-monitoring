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

using System.Text.Json;
using Jube.AskJooby.Planning;
using Jube.AskJooby.Planning.Models;

namespace Jube.AskJooby.Resume
{
    public static class ResumePlanJson
    {
        public static string Serialize(PlanSnapshot plan)
        {
            return JsonSerializer.Serialize(new
            {
                revision = plan.Revision,
                reason = plan.Reason,
                steps = plan.Steps.Select(step => new
                {
                    number = step.Number,
                    step = step.Step,
                    specialist = step.Specialist,
                    stable = step.Stable,
                    check = step.Check,
                    status = PlanText.StatusName(step.Status)
                })
            });
        }

        public static PlanSnapshot? Deserialize(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;

                if (!root.TryGetProperty("steps", out var stepsElement) ||
                    stepsElement.ValueKind != JsonValueKind.Array)
                {
                    return null;
                }

                var steps = new List<PlanStepState>();

                foreach (var element in stepsElement.EnumerateArray())
                {
                    if (!PlanText.TryParseStatus(Text(element, "status"), out var status))
                    {
                        status = PlanStepStatus.Pending;
                    }

                    steps.Add(new PlanStepState(
                        element.TryGetProperty("number", out var number) && number.TryGetInt32(out var parsed)
                            ? parsed
                            : steps.Count + 1,
                        Text(element, "step") ?? string.Empty,
                        Text(element, "specialist"),
                        Text(element, "stable"),
                        Text(element, "check") ?? string.Empty,
                        status));
                }

                if (steps.Count == 0)
                {
                    return null;
                }

                var revision = root.TryGetProperty("revision", out var revisionElement)
                               && revisionElement.TryGetInt32(out var parsedRevision)
                    ? parsedRevision
                    : 1;

                return new PlanSnapshot(revision, steps, Text(root, "reason"));
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static string? Text(JsonElement element, string name)
        {
            return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }
    }
}