/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.AskJooby.Observability.Interfaces;

namespace Jube.AskJooby.Observability
{
    public sealed class CompositeTokenBudget(ITokenBudget turn, ITokenBudget agent) : ITokenBudget
    {
        public long Limit => turn.Limit;
        public long Spent => turn.Spent;
        public bool IsExhausted => turn.IsExhausted || agent.IsExhausted;
        public bool IsOverrun => turn.IsOverrun || agent.IsOverrun;

        public void Record(long inputTokens, long outputTokens, long cachedInputTokens = 0)
        {
            turn.Record(inputTokens, outputTokens, cachedInputTokens);
            agent.Record(inputTokens, outputTokens, cachedInputTokens);
        }
    }
}