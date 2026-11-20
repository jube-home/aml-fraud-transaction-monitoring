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

namespace Jube.AskJooby.Delegation
{
    public static class DelegationMessages
    {
        public const string DuplicateReason = "DuplicateSpawn";
        public const string CapReason = "SpawnCap";
        public const string OffPlanReason = "OffPlanSpawn";

        public static string Duplicate(string agentType, string? earlierReport)
        {
            var lead = $"{agentType} already reported this turn on the same task, so it has not been sent out again.";

            return string.IsNullOrWhiteSpace(earlierReport)
                ? lead + " Its report is still on the way: wait for it rather than send another."
                : lead + " The start of its report was:\n" + earlierReport
                  + "\n\nUse that report. Send another specialist only if the caller asked for a check, and then give it a different task.";
        }

        public static string Cap(int sent, int limit)
        {
            return $"You have already sent out {sent.ToString(CultureInfo.InvariantCulture)} Joobriks from here, "
                   + $"which is as many as one agent may send in a turn ({limit.ToString(CultureInfo.InvariantCulture)}), "
                   + "so no more go out. Answer the caller from what they reported, and say plainly what is still outstanding.";
        }

        public static string OffPlan(string agentType)
        {
            return $"The plan has no open step for {agentType}, so it is not sent out yet. Add a step for it with "
                   + "WritePlan, or answer that part directly. If you do need it exactly as it is, send it again and "
                   + "it will go, marked as off the plan.";
        }
    }
}
