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

using System.Text.RegularExpressions;
using Jube.AskJooby.Routing.Models;

namespace Jube.AskJooby.Routing.Rules
{
    public static partial class CaseWorkflowRoutingRules
    {
        public static readonly IReadOnlyList<RoutingDirectRule> All =
        [
            new("case-workflow-action-author", CaseWorkflowActionAuthor()),
            new("case-workflow-inspector", CaseWorkflowInspector())
        ];

        [GeneratedRegex(
            @"\b(add|create|define)\s+(a\s+|an\s+)?(new\s+)?(case\s+)?(workflow\s+)?actions?\s+(called|named)\b|\b(add|create|define)\s+(a\s+|an\s+)?(new\s+)?workflow\s+actions?\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex CaseWorkflowActionAuthor();

        [GeneratedRegex(
            @"\b(describe|show|explain|list)\s+(me\s+)?the\s+case\s+workflow\b|\bcase workflow\b.{0,80}\b(statuses|actions|forms|macros|filters)\b|\bversions?\s+of\s+(the\s+)?case\s+workflow\b|\bcase workflow\b.{0,60}\bversions?\b|\bwho\s+(changed|saved|edited)\s+(the\s+)?case\s+workflow\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex CaseWorkflowInspector();
    }
}