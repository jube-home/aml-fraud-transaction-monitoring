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

using System.Runtime.CompilerServices;
using Jube.AskJooby.Reasoning;
using Jube.AskJooby.Reasoning.Models;
using Microsoft.Extensions.AI;

namespace Jube.AskJooby.Planning
{
    public sealed class PlanningThinkingChatClient(
        IChatClient inner,
        int? effort,
        ThinkingDialect dialect = ThinkingDialect.DeepSeek) : IChatClient
    {
        private int calls;

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            return inner.GetResponseAsync(messages, Adjust(options), cancellationToken);
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await foreach (var update in inner
                               .GetStreamingResponseAsync(messages, Adjust(options), cancellationToken)
                               .ConfigureAwait(false))
            {
                yield return update;
            }
        }

        public object? GetService(Type serviceType, object? serviceKey = null)
        {
            return inner.GetService(serviceType, serviceKey);
        }

        public void Dispose()
        {
            inner.Dispose();
        }

        private ChatOptions? Adjust(ChatOptions? options)
        {
            if (Interlocked.Increment(ref calls) != 1)
            {
                return options;
            }

            var adjusted = options?.Clone() ?? new ChatOptions();
            adjusted.RawRepresentationFactory = _ => ThinkingOptions.Enabled(dialect, effort);

            return adjusted;
        }
    }
}