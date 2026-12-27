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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.AskJooby.Routing.Models
{
    public sealed record EmbeddingScores(
        IReadOnlyDictionary<string, double> ByAgent,
        int Requests,
        int Values)
    {
        public (string? AgentType, double Score) Best()
        {
            string? best = null;
            var score = 0.0;

            foreach (var (agentType, value) in ByAgent)
            {
                if ((value > score) is false)
                {
                    continue;
                }

                score = value;
                best = agentType;
            }

            return (best, score);
        }
    }
}