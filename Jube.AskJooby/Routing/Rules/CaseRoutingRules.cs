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
    public static partial class CaseRoutingRules
    {
        public static readonly IReadOnlyList<RoutingDirectRule> All =
        [
            new("case-lookup-and-notes", CaseLookupAndNotes()),
            new("case-checklists", CaseChecklists()),
            new("case-journal-and-events", CaseJournalAndEvents()),
            new("case-supervision", CaseSupervision()),
            new("case-holds", CaseHolds()),
            new("case-journal-replay", CaseJournalReplay()),
            new("activation-watcher-and-archive", ActivationWatcherAndArchive()),
            new("case-analyst", CaseAnalyst())
        ];

        [GeneratedRegex(
            @"\b(add|write|record|leave|log)\s+(a\s+|the\s+)?(case\s+)?notes?\b|\bnotes?\s+(on|to|against)\s+(the\s+)?case\b|\b(find|open|show|look up|pull up)\s+(me\s+)?(the\s+)?case\s+[a-z]{2,}-[a-z0-9-]*\d",
            RegexOptions.IgnoreCase)]
        private static partial Regex CaseLookupAndNotes();

        [GeneratedRegex(
            @"\bchecklist\s+(on|for|item)\b|\b(tick|untick)\b|\b(show|read|open)\s+(me\s+)?(the\s+)?checklist\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex CaseChecklists();

        [GeneratedRegex(
            @"\bwalk me through the evidence\b|\bevidence on (the )?case\b|\bcase journal\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex CaseJournalAndEvents();

        [GeneratedRegex(
            @"\bstuck (behind a )?locks?\b|\bbreak (the |a )?(stale )?lock\b|\bstale lock\b|\breassign (this|the) case\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex CaseSupervision();

        [GeneratedRegex(
            @"\bholds? on (my|the|this) cases?\b|\b(list|release|refuse)\s+(my\s+|the\s+)?holds?\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex CaseHolds();

        [GeneratedRegex(
            @"\baround the time of the alert\b|\bwhat happened on (the )?(account|case)\b|\breplay\b.*\b(account|case|journal)\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex CaseJournalReplay();

        [GeneratedRegex(
            @"\bactivation watcher\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex ActivationWatcherAndArchive();

        [GeneratedRegex(
            @"\bopen cases\b|\blook at first\b|\b(close|reopen|escalate)\s+(the\s+)?case\b|\bwhich open cases\b|\bcase narrative\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex CaseAnalyst();
    }
}