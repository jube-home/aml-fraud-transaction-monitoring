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

using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyConversation.Models;

namespace Jube.Service.AskJoobyConversation
{
    public static class CompactionPlanner
    {
        public const int LastAskCharacters = 2000;

        public static CompactionPlan? Plan(IReadOnlyList<AskJoobyMessage> messages, int keepVerbatimMessages,
            int triggerMessages, int triggerCharacters)
        {
            var window = ConversationWindow.Select(messages);
            var earlier = window.FirstOrDefault(f => f.IsCompact == true);
            var live = window.Where(w => w.IsCompact != true).ToList();

            if (live.Count == 0
                || (live.Count < triggerMessages && live.Sum(m => m.Content?.Length ?? 0) < triggerCharacters))
            {
                return null;
            }

            var kept = Math.Min(Math.Max(keepVerbatimMessages, 0), live.Count);
            var folded = live.Take(live.Count - kept).ToList();

            if (folded.Count == 0)
            {
                return null;
            }

            var lines = new List<string>();

            if (earlier?.Content is { Length: > 0 } summary)
            {
                lines.Add($"Earlier summary: {summary}");
            }

            lines.AddRange(folded.Select(m => $"{RoleName(m.RoleId)}: {m.Content}"));

            var lastAsk = live.LastOrDefault(l => l.RoleId == (byte)AskJoobyMessageRole.User)?.Content ?? string.Empty;

            if (lastAsk.Length > LastAskCharacters)
            {
                lastAsk = lastAsk[..LastAskCharacters];
            }

            return new CompactionPlan(string.Join("\n\n", lines), folded[^1].Id, folded.Count, kept, lastAsk);
        }

        private static string RoleName(byte? role)
        {
            return role switch
            {
                (byte)AskJoobyMessageRole.User => "User",
                (byte)AskJoobyMessageRole.System => "System",
                _ => "Assistant"
            };
        }
    }
}