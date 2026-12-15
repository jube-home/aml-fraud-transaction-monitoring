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

using System.Globalization;
using System.Text;
using Jube.AskJooby.Planning.Models;
using Jube.AskJooby.Validation.Models;

namespace Jube.AskJooby.Validation
{
    public static class OnTaskNote
    {
        public static string PlanForValidator(PlanSnapshot? plan)
        {
            if (plan is null)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();

            foreach (var step in plan.Steps)
            {
                builder.AppendLine($"{step.Number.ToString(CultureInfo.InvariantCulture)}. {step.Step}");
            }

            return builder.ToString().TrimEnd();
        }

        public static IReadOnlyList<string> UnaddressedStepTexts(PlanSnapshot? plan, IReadOnlyList<int>? numbers)
        {
            if (plan is null || numbers is null)
            {
                return [];
            }

            return
            [
                .. numbers
                    .Select(number => plan.Steps.FirstOrDefault(step => step.Number == number))
                    .Where(step => step is not null)
                    .Select(step => $"{step!.Number.ToString(CultureInfo.InvariantCulture)}. {step.Step}")
            ];
        }

        public static string Build(AskAddressed addresses, IReadOnlyList<string> unaddressedSteps)
        {
            var builder = new StringBuilder();

            builder.Append(addresses == AskAddressed.No
                ? "A note on the above -- a check of the reply against the question found that it does not "
                  + "address what was asked."
                : "A note on the above -- a check of the reply against the question found that it addresses "
                  + "only part of what was asked.");

            if (unaddressedSteps.Count > 0)
            {
                builder.Append(" Steps of the plan that the reply does not address: ");
                builder.Append(string.Join("; ", unaddressedSteps));
                builder.Append('.');
            }

            builder.Append(" This is a judgement about relevance, not a finding that anything stated is wrong. "
                           + "Say so if the answer is not what you needed, and ask for the missing part.");

            return builder.ToString();
        }
    }
}