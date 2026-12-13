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
    public static partial class VisualisationRoutingRules
    {
        public static readonly IReadOnlyList<RoutingDirectRule> All =
        [
            new("visualisation-registry-inspector", VisualisationRegistryInspector()),
            new("data-analyst", DataAnalyst())
        ];

        [GeneratedRegex(
            @"\b(what|which) dashboards\b|\b(what|which) visuali[sz]ations\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex VisualisationRegistryInspector();

        [GeneratedRegex(
            @"\bchart (the|me|number|activations|cases|alerts|how)\b|\b(create|build|add|edit|change)\s+(a\s+|an\s+|the\s+)?(new\s+)?(visuali[sz]ation|dashboard|datasource|report)\b|\bregulatory report\b|\btest its datasource\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex DataAnalyst();
    }
}