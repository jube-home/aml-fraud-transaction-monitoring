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

namespace Jube.AskJooby.Control
{
    public sealed class TurnWake(LiveTurnRegistry owner, string conversationKey) : ITurnWake
    {
        private readonly SemaphoreSlim signal = new(0, 1);

        public async Task WaitAsync(TimeSpan timeout, CancellationToken token)
        {
            try
            {
                await signal.WaitAsync(timeout, token).ConfigureAwait(false);
            }
            // codeql[cs/empty-catch-block]
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
        }

        public void Set()
        {
            try
            {
                signal.Release();
            }
            // codeql[cs/empty-catch-block]
            catch (SemaphoreFullException)
            {
            }
        }

        public void Dispose()
        {
            owner.Remove(conversationKey, this);
        }
    }
}