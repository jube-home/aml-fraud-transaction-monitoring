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
using Jube.AskJooby.Planning.Models;

namespace Jube.AskJooby.Drift
{
    public static class DriftSteerMessage
    {
        private const int AskCharacters = 600;

        public static string Build(string ask, PlanSnapshot? plan)
        {
            var quoted = ask.Length > AskCharacters ? ask[..AskCharacters].TrimEnd() + "..." : ask;

            if (plan?.Current is { } current)
            {
                return $"You have moved away from the request: {quoted}. You are on step "
                       + $"{current.Number.ToString(CultureInfo.InvariantCulture)}: {current.Step}. Either finish "
                       + "that step, or update the plan with a reason, or answer now with what you have.";
            }

            return $"You have moved away from the request: {quoted}. You have no plan that says what comes next. "
                   + "Either write the plan with WritePlan and follow it, or answer now with what you have.";
        }
    }
}
