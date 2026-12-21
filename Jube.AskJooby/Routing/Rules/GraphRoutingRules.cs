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
    public static partial class GraphRoutingRules
    {
        public static readonly IReadOnlyList<RoutingDirectRule> All =
        [
            new("case-network", CaseNetwork()),
            new("graph-edge-author", GraphEdgeAuthor()),
            new("graph-patterns", GraphPatterns())
        ];

        [GeneratedRegex(
            @"\bnetwork around\b|\bis there a path between\b|\bfollow the money\b|\bwho else used (this|the) device\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex CaseNetwork();

        [GeneratedRegex(
            @"\b(add|create|define|set up)\s+(a\s+|an\s+|the\s+)?graph (edge|registry)\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex GraphEdgeAuthor();

        [GeneratedRegex(
            @"\bdetected patterns?\b|\bnot a hub\b|\bhub override\b|\bmoney.flow patterns?\b|\bgraph communit(y|ies)\b|\bconfirm the top\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex GraphPatterns();
    }
}