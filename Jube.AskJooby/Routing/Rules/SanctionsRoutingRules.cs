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
    public static partial class SanctionsRoutingRules
    {
        public static readonly IReadOnlyList<RoutingDirectRule> All =
        [
            new("entity-analysis-model-sanction-author", EntityAnalysisModelSanctionAuthor()),
            new("sanctions-entry-source", SanctionsEntrySource()),
            new("case-analyst", CaseAnalyst())
        ];

        [GeneratedRegex(
            @"\b(add|create|set up)\s+(a\s+|an\s+|the\s+)?sanctions?\s+checks?\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex EntityAnalysisModelSanctionAuthor();

        [GeneratedRegex(
            @"\bsanctions? (lists?|sources?|entries)\b.*\b(screen|how many|count|entries|do we)\b|\bwhich sanctions lists\b|\bhow many entries\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex SanctionsEntrySource();

        [GeneratedRegex(
            @"\bscreen\s+(the\s+)?(name|customer|account holder|[a-z]+\s+[a-z]+)\b.*\bsanctions?\b|\b(false|true) match\b|\bsanctions? hits?\b|\bexempt (him|her|them)\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex CaseAnalyst();
    }
}