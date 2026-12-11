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
using Microsoft.Extensions.AI;

namespace Jube.AskJooby.Observability
{
    public sealed class InlineThinkChatClient(IChatClient inner) : DelegatingChatClient(inner)
    {
        public override async Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var response = await base.GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);

            foreach (var message in response.Messages)
            {
                if (!message.Contents.Any(content => content is TextContent text
                                                     && text.Text.Contains('<', StringComparison.Ordinal)))
                {
                    continue;
                }

                var splitter = new InlineThinkSplitter();
                var rebuilt = new List<AIContent>();

                foreach (var content in message.Contents)
                {
                    if (content is TextContent text)
                    {
                        Emit(rebuilt, splitter.Feed(text.Text));
                    }
                    else
                    {
                        rebuilt.Add(content);
                    }
                }

                Emit(rebuilt, splitter.Finish());

                message.Contents = rebuilt;
            }

            return response;
        }

        public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var splitter = new InlineThinkSplitter();
            ChatRole? role = null;

            await foreach (var update in base.GetStreamingResponseAsync(messages, options, cancellationToken)
                               .ConfigureAwait(false))
            {
                role = update.Role ?? role;

                if (!update.Contents.Any(content => content is TextContent))
                {
                    yield return update;
                    continue;
                }

                var rebuilt = new List<AIContent>();

                foreach (var content in update.Contents)
                {
                    if (content is not TextContent text)
                    {
                        rebuilt.Add(content);
                        continue;
                    }

                    if (splitter.Idle && !text.Text.Contains('<', StringComparison.Ordinal))
                    {
                        rebuilt.Add(content);
                        continue;
                    }

                    Emit(rebuilt, splitter.Feed(text.Text));
                }

                if (rebuilt.Count == 0 && update.FinishReason is null)
                {
                    continue;
                }

                update.Contents = rebuilt;

                yield return update;
            }

            var remainder = new List<AIContent>();
            Emit(remainder, splitter.Finish());

            if (remainder.Count > 0)
            {
                yield return new ChatResponseUpdate(role ?? ChatRole.Assistant, remainder);
            }
        }

        private static void Emit(List<AIContent> target, (string Content, string Reasoning) parts)
        {
            if (parts.Reasoning.Length > 0)
            {
                target.Add(new TextReasoningContent(parts.Reasoning));
            }

            if (parts.Content.Length > 0)
            {
                target.Add(new TextContent(parts.Content));
            }
        }
    }
}
