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

using Jube.Process.Abstractions;

namespace Jube.Process.Guard
{
    internal static class ProcessVariableDeclarations
    {
        private static readonly string[] userTaskSuffixes = ["outcome", "reason", "completedBy", "formEntryId"];

        private static readonly string[] serviceTaskSuffixes =
        [
            "ok", "result", "resultOmitted", "received", "sent", "status", "correlationId", "verdict",
            "agentVerdictFallback", "agentStatus", "answer", "llmStatus", "requestState", "approvalState"
        ];

        public static IEnumerable<string> ForUserTask(string id)
        {
            return userTaskSuffixes.Select(suffix => Prefixed(id, suffix));
        }

        public static IEnumerable<string> ForServiceTask(string id)
        {
            return serviceTaskSuffixes.Select(suffix => Prefixed(id, suffix));
        }

        public static IEnumerable<string> ForResponseFields(string id, string fields)
        {
            return fields.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(field => Prefixed(id, "result_" + field));
        }

        public static IEnumerable<string> ForFormMappings(string mappings)
        {
            return mappings.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(part => part.Split('=', 2)[0].Trim());
        }

        private static string Prefixed(string id, string suffix)
        {
            return ProcessVariableNames.Prefix(id, suffix);
        }
    }
}
