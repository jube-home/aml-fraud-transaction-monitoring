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
    public static partial class ProcessRoutingRules
    {
        public static readonly IReadOnlyList<RoutingDirectRule> All =
        [
            new("process-map", ProcessMap()),
            new("process-observer", ProcessObserver()),
            new("process-operations", ProcessOperations())
        ];

        [GeneratedRegex(
            @"\bprocess map\b|\bwhat (starts|triggers) (a|the) process\b|\bwhich cases? (have|has) (a )?process(es)? (running|waiting)\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex ProcessMap();

        [GeneratedRegex(
            @"\bprocess engine\b|\bexternal task backlog\b|\b(stuck|stalled)\s+process|\bprocess(es)?\s+(is|are|was|got)?\s*(stuck|stalled)\b|\bdead letters?\b|\bprocess outbox\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex ProcessObserver();

        [GeneratedRegex(
            @"\bprocess(es)?\s+(catalogue|definitions?|versions?|hooks?|bindings?|instances?|tasks?)\b|\bwhich processes\b|\b(bpmn|dmn)\b|\bhealth review\b|\bmy next steps?\b|\bnext step across\b|\b(create|build|design|author)\s+(a|an|the)\s+process\b|\b(decision requests?|pending close|pending decision|not taken effect|taken effect)\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex ProcessOperations();
    }
}