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

using System.Collections.Concurrent;
using Jube.AskJooby.Control.Interfaces;
using Jube.AskJooby.Governance.Interfaces;

namespace Jube.AskJooby.Control
{
    public sealed class LiveTurnRegistry : ILiveTurnRegistry
    {
        private readonly ConcurrentDictionary<int, LiveTurn> byRun = new();
        private readonly ConcurrentDictionary<string, LiveTurn> byConversation = new(StringComparer.Ordinal);

        private readonly ConcurrentDictionary<string, ConcurrentDictionary<TurnWake, byte>> listeners =
            new(StringComparer.Ordinal);

        public ILiveTurn Register(string conversationKey, int rootRunId, ITurnGovernor governor, Action<string> steer)
        {
            var turn = new LiveTurn(this, conversationKey, rootRunId, governor, steer);

            byRun[rootRunId] = turn;
            byConversation[conversationKey] = turn;

            return turn;
        }

        public ILiveTurn? Find(int rootRunId)
        {
            return byRun.GetValueOrDefault(rootRunId);
        }

        public ILiveTurn? FindByConversation(string conversationKey)
        {
            return byConversation.GetValueOrDefault(conversationKey);
        }

        public ITurnWake Listen(string conversationKey)
        {
            var wake = new TurnWake(this, conversationKey);

            listeners.GetOrAdd(conversationKey, _ => new ConcurrentDictionary<TurnWake, byte>())[wake] = 0;

            return wake;
        }

        public void Wake(string conversationKey)
        {
            if (!listeners.TryGetValue(conversationKey, out var set))
            {
                return;
            }

            foreach (var wake in set.Keys)
            {
                wake.Set();
            }
        }

        internal void Remove(LiveTurn turn)
        {
            byRun.TryRemove(new KeyValuePair<int, LiveTurn>(turn.RootRunId, turn));
            byConversation.TryRemove(new KeyValuePair<string, LiveTurn>(turn.ConversationKey, turn));
        }

        internal void Remove(string conversationKey, TurnWake wake)
        {
            if (listeners.TryGetValue(conversationKey, out var set))
            {
                set.TryRemove(wake, out _);
            }
        }
    }
}
