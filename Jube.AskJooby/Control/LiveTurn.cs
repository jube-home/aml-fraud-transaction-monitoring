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

using Jube.AskJooby.Control.Interfaces;
using Jube.AskJooby.Control.Models;
using Jube.AskJooby.Governance.Interfaces;
using Jube.AskJooby.Governance.Models;

namespace Jube.AskJooby.Control
{
    public sealed class LiveTurn(
        LiveTurnRegistry owner,
        string conversationKey,
        int rootRunId,
        ITurnGovernor governor,
        Action<string> steer) : ILiveTurn
    {
        private readonly CancellationTokenSource forced = new();
        private readonly Lock gate = new();
        private bool stopRequested;
        private bool forcedRequested;

        public int RootRunId { get; } = rootRunId;
        public string ConversationKey { get; } = conversationKey;

        public bool StopRequested
        {
            get
            {
                lock (gate)
                {
                    return stopRequested;
                }
            }
        }

        public bool Forced
        {
            get
            {
                lock (gate)
                {
                    return forcedRequested;
                }
            }
        }

        public CancellationToken ForcedToken => forced.Token;

        public TurnStopOutcome RequestStop()
        {
            lock (gate)
            {
                if (!stopRequested)
                {
                    stopRequested = true;
                    governor.ForceStop(TurnStopReason.UserStopped);

                    return TurnStopOutcome.Graceful;
                }

                if (forcedRequested)
                {
                    return TurnStopOutcome.AlreadyForced;
                }

                forcedRequested = true;
            }

            forced.Cancel();

            return TurnStopOutcome.Forced;
        }

        public void Steer(string guidance)
        {
            steer(guidance);
        }

        public void Dispose()
        {
            owner.Remove(this);
        }
    }
}
