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
using Jube.AskJooby.Observability.Models;
using Jube.AskJooby.Routing.Models;

namespace Jube.AskJooby.Routing
{
    public static class RoutingSafeguard
    {
        public const double CrossCheckEmbeddingFloor = 0.70;
        public const double CrossCheckMargin = 0.10;
        public const double AmbiguityMargin = 0.03;
        public const double StickyMargin = 0.10;

        private static readonly Regex declined = new(
            @"\b(outside (of )?(my|this) (scope|remit|area)|out of (my )?scope|not (something|a thing) (i|this specialist) can|(i|we) (do not|don't|cannot|can't|am not able to|am unable to|have no way to) (have|find|see|reach|access|do|help|answer|run)\b.{0,60}\b(tool|access|permission|that here|with that|this here)|no tool (for|to|that)|(another|a different|the right) specialist\b)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static bool IsDecline(string? reply)
        {
            return !string.IsNullOrWhiteSpace(reply) && reply.Length < 1200 && declined.IsMatch(reply);
        }

        public static bool IsTrusted(AgentRoutingStage? stage)
        {
            return stage is null or AgentRoutingStage.Pattern or AgentRoutingStage.Pinned
                or AgentRoutingStage.Embedding or AgentRoutingStage.Continuity or AgentRoutingStage.Conversation;
        }

        public static bool IsUncertain(AgentRoutingStage? stage)
        {
            return stage is AgentRoutingStage.Model or AgentRoutingStage.Default or AgentRoutingStage.Safeguard
                or AgentRoutingStage.NoCandidates;
        }

        public static bool IsAmbiguous(EmbeddingScores scores)
        {
            var ordered = scores.ByAgent.Values.OrderByDescending(v => v).Take(2).ToList();

            return ordered.Count == 2 && ordered[0] - ordered[1] < AmbiguityMargin;
        }

        public static string? ReviewModelPick(string modelPick, EmbeddingScores? scores)
        {
            if (scores is null || scores.Best() is not ({ } best, var bestScore)
                || string.Equals(best, modelPick, StringComparison.Ordinal)
                || bestScore < CrossCheckEmbeddingFloor)
            {
                return null;
            }

            var pickScore = scores.ByAgent.TryGetValue(modelPick, out var found) ? found : 0;

            return bestScore - pickScore >= CrossCheckMargin ? best : null;
        }
    }
}
