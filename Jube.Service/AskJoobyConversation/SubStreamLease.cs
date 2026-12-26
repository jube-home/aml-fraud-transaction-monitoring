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

using Jube.AskJooby.Agents.Models;
using Jube.Service.AskJoobyConversation.Models;
using log4net;

namespace Jube.Service.AskJoobyConversation
{
    internal sealed class SubStreamLease(
        IAsyncEnumerator<AgentStreamItem> enumerator,
        SubAgentOutcome outcome,
        ILog log,
        string logContext)
        : IAsyncDisposable
    {
        public Task<bool>? Pending { private get; set; }

        public ValueTask DisposeAsync()
        {
            var move = Pending;

            if (move is null || move.IsCompleted)
            {
                return enumerator.DisposeAsync();
            }

            outcome.Abandoned = true;
            var drained = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            outcome.Drained = drained.Task;
            move.ConfigureAwait(false).GetAwaiter()
                .OnCompleted(() => _ = CloseAbandonedAsync(move.Exception, drained));

            return ValueTask.CompletedTask;
        }

        private async Task CloseAbandonedAsync(AggregateException? failure, TaskCompletionSource drained)
        {
            if (failure is not null && log.IsDebugEnabled)
            {
                log.Debug($"{logContext}: the abandoned run ended in failure", failure);
            }

            try
            {
                await enumerator.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"{logContext}: an abandoned run did not close cleanly", ex);
            }
            finally
            {
                drained.SetResult();
            }
        }
    }
}