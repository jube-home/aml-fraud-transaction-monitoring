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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Observability;
using Microsoft.Extensions.AI;
using Xunit;
using ChatMessage = Microsoft.Extensions.AI.ChatMessage;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class InlineThinkChatClientTests
    {
        private static async Task<List<ChatResponseUpdate>> DrainAsync(IAsyncEnumerable<ChatResponseUpdate> source)
        {
            var updates = new List<ChatResponseUpdate>();

            await foreach (var update in source)
            {
                updates.Add(update);
            }

            return updates;
        }

        [Fact]
        public async Task AStreamedThinkBlockBecomesReasoningAndLeavesTheContentCleanAsync()
        {
            var inner = new Scripted(["<thi", "nk>weigh", "ing</think>The ", "answer."]);
            var client = new InlineThinkChatClient(inner);

            var updates = await DrainAsync(client.GetStreamingResponseAsync([new ChatMessage(ChatRole.User, "x")]));

            string.Concat(updates.Select(u => u.Text)).Should().Be("The answer.");

            string.Concat(updates.SelectMany(u => u.Contents).OfType<TextReasoningContent>().Select(c => c.Text))
                .Should().Be("weighing");
        }

        [Fact]
        public async Task AStreamWithNoTagIsPassedThroughUnchangedAsync()
        {
            var inner = new Scripted(["Hello ", "world."]);
            var client = new InlineThinkChatClient(inner);

            var updates = await DrainAsync(client.GetStreamingResponseAsync([new ChatMessage(ChatRole.User, "x")]));

            string.Concat(updates.Select(u => u.Text)).Should().Be("Hello world.");
            updates.SelectMany(u => u.Contents).OfType<TextReasoningContent>().Should().BeEmpty();
        }

        [Fact]
        public async Task ToolCallUpdatesPassThroughUntouchedAsync()
        {
            var call = new FunctionCallContent("c1", "Lookup");
            var inner = new Scripted([], new ChatResponseUpdate(ChatRole.Assistant, [call]));
            var client = new InlineThinkChatClient(inner);

            var updates = await DrainAsync(client.GetStreamingResponseAsync([new ChatMessage(ChatRole.User, "x")]));

            updates.SelectMany(u => u.Contents).OfType<FunctionCallContent>().Should().ContainSingle()
                .Which.Should().BeSameAs(call);
        }

        [Fact]
        public async Task AnUnclosedThinkBlockIsFlushedAsReasoningAtTheEndAsync()
        {
            var inner = new Scripted(["<think>never closed"]);
            var client = new InlineThinkChatClient(inner);

            var updates = await DrainAsync(client.GetStreamingResponseAsync([new ChatMessage(ChatRole.User, "x")]));

            string.Concat(updates.Select(u => u.Text)).Should().BeEmpty();

            string.Concat(updates.SelectMany(u => u.Contents).OfType<TextReasoningContent>().Select(c => c.Text))
                .Should().Be("never closed");
        }

        [Fact]
        public async Task ANonStreamingThinkBlockIsSplitIntoReasoningContentAsync()
        {
            var inner = new Scripted([], null, new ChatResponse(new ChatMessage(ChatRole.Assistant,
                "<think>weighing</think>The answer.")));

            var client = new InlineThinkChatClient(inner);

            var response = await client.GetResponseAsync([new ChatMessage(ChatRole.User, "x")]);

            response.Text.Should().Be("The answer.");

            response.Messages.SelectMany(m => m.Contents).OfType<TextReasoningContent>().Single().Text
                .Should().Be("weighing");
        }

        [Fact]
        public async Task ANonStreamingReplyWithNoTagIsReturnedAsIsAsync()
        {
            var original = new ChatResponse(new ChatMessage(ChatRole.Assistant, "plain"));
            var client = new InlineThinkChatClient(new Scripted([], null, original));

            var response = await client.GetResponseAsync([new ChatMessage(ChatRole.User, "x")]);

            response.Should().BeSameAs(original);
            response.Text.Should().Be("plain");
        }

        private sealed class Scripted(string[] chunks, ChatResponseUpdate? extra = null, ChatResponse? response = null)
            : IChatClient
        {
            public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
                ChatOptions? options = null, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(response ?? new ChatResponse());
            }

            public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
                IEnumerable<ChatMessage> messages, ChatOptions? options = null,
                [EnumeratorCancellation] CancellationToken cancellationToken = default)
            {
                await Task.CompletedTask;

                foreach (var chunk in chunks)
                {
                    yield return new ChatResponseUpdate(ChatRole.Assistant, chunk);
                }

                if (extra is not null)
                {
                    yield return extra;
                }

                yield return new ChatResponseUpdate(ChatRole.Assistant, string.Empty)
                {
                    FinishReason = ChatFinishReason.Stop
                };
            }

            public object? GetService(Type serviceType, object? serviceKey = null)
            {
                return null;
            }

            public void Dispose()
            {
            }
        }
    }
}
