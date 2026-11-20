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

namespace Jube.AskJooby.Routing.Models
{
    public static class RoutingDirectRules
    {
        private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.Compiled;

        public static readonly IReadOnlyList<RoutingDirectRule> All =
        [
            new("process-observer", new Regex(
                @"\bprocess engine\b|\bexternal task backlog\b|\b(stuck|stalled)\s+process|\bprocess(es)?\s+(is|are|was|got)?\s*(stuck|stalled)\b|\bdead letters?\b|\bprocess outbox\b",
                Options)),
            new("process-operations", new Regex(
                @"\bprocess(es)?\s+(catalogue|definitions?|versions?|hooks?|bindings?|instances?|tasks?)\b|\bwhich processes\b|\b(bpmn|dmn)\b|\bhealth review\b|\bmy next steps?\b|\bnext step across\b|\b(create|build|design|author)\s+(a|an|the)\s+process\b|\b(decision requests?|pending close|pending decision|not taken effect|taken effect)\b",
                Options)),
            new("case-lookup-and-notes", new Regex(
                @"\b(add|write|record|leave|log)\s+(a\s+|the\s+)?(case\s+)?notes?\b|\bnotes?\s+(on|to|against)\s+(the\s+)?case\b|\b(find|open|show|look up|pull up)\s+(me\s+)?(the\s+)?case\s+[a-z]{2,}-[a-z0-9-]*\d",
                Options)),
            new("case-checklists", new Regex(@"\bchecklist\s+(on|for|item)\b|\b(tick|untick)\b|\b(show|read|open)\s+(me\s+)?(the\s+)?checklist\b", Options)),
            new("case-journal-and-events", new Regex(
                @"\bwalk me through the evidence\b|\bevidence on (the )?case\b|\bcase journal\b",
                Options)),
            new("case-supervision", new Regex(
                @"\bstuck (behind a )?locks?\b|\bbreak (the |a )?(stale )?lock\b|\bstale lock\b|\breassign (this|the) case\b",
                Options)),
            new("case-network", new Regex(
                @"\bnetwork around\b|\bis there a path between\b|\bfollow the money\b|\bwho else used (this|the) device\b",
                Options)),
            new("engine-queue-and-throughput-counters", new Regex(
                @"\bqueues? (are |is )?building\b|\bqueue balance\b|\bkeeping up\b",
                Options)),
            new("activation-watcher-and-archive", new Regex(
                @"\bactivation watcher\b",
                Options)),
            new("visualisation-registry-inspector", new Regex(
                @"\b(what|which) dashboards\b|\b(what|which) visuali[sz]ations\b",
                Options))
        ];
    }
}
