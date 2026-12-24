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

using Jube.Service.AskJoobyConversation.Models;
using log4net;

namespace Jube.Service.AskJoobyConversation
{
    internal sealed class SubScopeLease(IAsyncDisposable? scope, SubAgentOutcome outcome, ILog log)
        : IAsyncDisposable
    {
        private static readonly TimeSpan drainLimit = TimeSpan.FromMinutes(2);

        public ValueTask DisposeAsync()
        {
            if (scope is null)
            {
                return ValueTask.CompletedTask;
            }

            if (!outcome.Abandoned)
            {
                return scope.DisposeAsync();
            }

            _ = DisposeAbandonedAsync(scope);

            return ValueTask.CompletedTask;
        }

        private async Task DisposeAbandonedAsync(IAsyncDisposable abandoned)
        {
            await Task.Yield();

            try
            {
                await outcome.Drained.WaitAsync(drainLimit).ConfigureAwait(false);
            }
            catch (TimeoutException ex)
            {
                log.Warn("AskJoobyConversation: an abandoned sub-agent run is still going; closing its scope", ex);
            }

            try
            {
                await abandoned.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn("AskJoobyConversation: an abandoned sub-agent scope did not close cleanly", ex);
            }
        }
    }
}