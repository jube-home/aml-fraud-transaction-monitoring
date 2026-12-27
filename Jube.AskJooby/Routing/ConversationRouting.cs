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

using Jube.AskJooby.Routing.Models;

namespace Jube.AskJooby.Routing
{
    public static class ConversationRouting
    {
        public const string GeneralAgentType = "general";

        public static string? Decide(string task, ConversationRoutingContext? conversation,
            IReadOnlyList<RoutingRule> candidates, EmbeddingScores? scores)
        {
            if (conversation is not { StickyEnabled: true, LastAgentType: { } last }
                || string.Equals(last, GeneralAgentType, StringComparison.Ordinal)
                || !candidates.Any(rule => string.Equals(rule.AgentType, last, StringComparison.Ordinal)))
            {
                return null;
            }

            if (conversation.LastDeclined || !RoutingSafeguard.IsTrusted(conversation.LastStage))
            {
                return null;
            }

            var lastScore = scores is not null && scores.ByAgent.TryGetValue(last, out var found)
                ? found
                : (double?)null;

            if (scores is not null && ClearChangeOfSubject(scores, last, lastScore ?? 0))
            {
                return null;
            }

            if (task.Length <= conversation.StickyMaxMessageCharacters || AnaphoricMessage.IsAnaphoric(task))
            {
                return last;
            }

            return lastScore is { } score && score >= conversation.StickyEmbeddingFloor ? last : null;
        }

        public static double? ScoreOf(EmbeddingScores? scores, string agentType)
        {
            return scores is not null && scores.ByAgent.TryGetValue(agentType, out var found) ? found : null;
        }

        private static bool ClearChangeOfSubject(EmbeddingScores scores, string last, double lastScore)
        {
            return scores.ByAgent.Any(entry => !string.Equals(entry.Key, last, StringComparison.Ordinal)
                                               && BeatsLastAgent(entry.Value, lastScore));
        }

        private static bool BeatsLastAgent(double score, double lastScore)
        {
            return (score >= RoutingRules.EmbeddingConfidenceThreshold && score > lastScore)
                   || (score >= RoutingSafeguard.CrossCheckEmbeddingFloor
                       && score - lastScore >= RoutingSafeguard.StickyMargin);
        }
    }
}