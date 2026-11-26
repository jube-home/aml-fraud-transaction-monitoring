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

namespace Jube.AskJooby.Security
{
    public static class ToolApprovalMessages
    {
        public const string AwaitingPrefix = "Not done yet: this change needs the user's approval";

        public const string RememberAwaitingPrefix = "Not remembered yet:";

        public const string Awaiting =
            AwaitingPrefix + " and nothing has been changed. The user " +
            "has been shown exactly what you asked for with an Approve and a Decline button. Tell them " +
            "in one sentence what you intend to change and why, then stop. A typed yes is not an approval: " +
            "only the Approve button records one, so tell the user to press it. Only repeat this " +
            "identical call, with exactly the same arguments, after the user's message says they " +
            "pressed Approve.";

        public static bool IsAwaitingApproval(string? resultStart)
        {
            return resultStart is not null
                   && (resultStart.StartsWith(AwaitingPrefix, StringComparison.Ordinal)
                       || resultStart.StartsWith(RememberAwaitingPrefix, StringComparison.Ordinal));
        }
    }
}
