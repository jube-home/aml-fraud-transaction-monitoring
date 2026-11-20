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

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Planning;
using Jube.AskJooby.Reasoning;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby.Planning
{
    [Trait("Category", "Unit")]
    public sealed class PlanningThinkingAndChildAskTests
    {
        private sealed class OptionsClient : IChatClient
        {
            public List<ChatOptions?> Options { get; } = [];

            public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
                CancellationToken cancellationToken = default)
            {
                Options.Add(options);

                return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")));
            }

            public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
                ChatOptions? options = null, CancellationToken cancellationToken = default)
            {
                throw new System.NotSupportedException();
            }

            public object? GetService(System.Type serviceType, object? serviceKey = null)
            {
                return null;
            }

            public void Dispose()
            {
            }
        }

        [Fact]
        public async Task OnlyTheFirstCallIsGivenTheThinkingOptionsAndTheCallersOptionsAreNotChangedAsync()
        {
            var inner = new OptionsClient();
            var client = new PlanningThinkingChatClient(inner, 2);
            var original = new ChatOptions { Temperature = 0.2f };

            await client.GetResponseAsync([new ChatMessage(ChatRole.User, "x")], original);
            await client.GetResponseAsync([new ChatMessage(ChatRole.User, "x")], original);

            inner.Options[0]!.RawRepresentationFactory.Should().NotBeNull();
            inner.Options[0]!.Temperature.Should().Be(0.2f, "the rest of the options are kept");
            inner.Options[1].Should().BeSameAs(original);
            original.RawRepresentationFactory.Should().BeNull();
            ThinkingOptions.RawOptions(2).Should().NotBeNull();
        }

        [Fact]
        public void TheChildIsGivenTheAskVerbatimAboveItsSliceAndTheReportShape()
        {
            var wrapped = ChildAsk.Wrap("Why did model 7 stop?", "Read the scores of model 7", 800);

            wrapped.Should().StartWith(ChildAsk.Heading);
            wrapped.Should().Contain("Why did model 7 stop?");
            wrapped.Should().Contain("Your slice of it is:\nRead the scores of model 7");
            wrapped.Should().EndWith("what you could not establish.");
        }

        [Fact]
        public void TheAskIsCutAtTheLimitAndNothingIsWrappedWhenThereIsNoAsk()
        {
            ChildAsk.Wrap(new string('a', 50), "slice", 10).Should().Contain(new string('a', 10) + "...")
                .And.NotContain(new string('a', 11));

            ChildAsk.Wrap(null, "slice", 10).Should().Be("slice");
            ChildAsk.Wrap("   ", "slice", 10).Should().Be("slice");
        }
    }
}
