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

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Agents.Basic;
using Jube.AskJooby.Observability.Models;
using Jube.AskJooby.Routing;
using Jube.AskJooby.Routing.Interfaces;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class AgentRouterPinnedTests
    {
        [Fact]
        public async Task APinnedAgentIsReturnedWithoutAskingTheModelAndRecordedAsPinnedAsync()
        {
            var available = AgentDefinitions.Available(_ => true, true);
            var chat = new CountingChatClient();
            var ledger = new CapturingLedger();

            var agentType = await AgentRouter.RouteAsync("Look up what the documentation says about TTL counters", chat,
                null, available, ledger: ledger, pinnedAgentType: "process-observer");

            agentType.Should().Be("process-observer");
            chat.Calls.Should().Be(0);
            ledger.Stage.Should().Be(AgentRoutingStage.Pinned);
        }

        [Fact]
        public async Task APinnedAgentTheCallerCannotUseIsIgnoredAndTheTaskIsRoutedNormallyAsync()
        {
            var available = AgentDefinitions.Available(_ => false);
            var chat = new CountingChatClient();
            var ledger = new CapturingLedger();

            var agentType = await AgentRouter.RouteAsync("anything at all", chat, null, available, ledger: ledger,
                pinnedAgentType: "process-observer");

            agentType.Should().NotBe("process-observer");
            ledger.Stage.Should().NotBe(AgentRoutingStage.Pinned);
        }

        [Fact]
        public async Task AnInternalAgentCannotBePinnedAsync()
        {
            var available = AgentDefinitions.Available(_ => true, true);

            var agentType = await AgentRouter.RouteAsync("anything at all", new CountingChatClient(), null, available,
                pinnedAgentType: "validator");

            agentType.Should().NotBe("validator");
        }

        private sealed class CapturingLedger : IAgentRoutingLedger
        {
            public AgentRoutingStage? Stage { get; private set; }

            public Task RecordAsync(AgentRoutingDecision decision, CancellationToken token = default)
            {
                Stage = decision.Stage;

                return Task.CompletedTask;
            }
        }

        private sealed class CountingChatClient : IChatClient
        {
            public int Calls { get; private set; }

            public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
                CancellationToken cancellationToken = default)
            {
                Calls++;

                return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "general")));
            }

            public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
                IEnumerable<ChatMessage> messages, ChatOptions? options = null,
                [EnumeratorCancellation] CancellationToken cancellationToken = default)
            {
                await Task.CompletedTask;
                Calls++;
                yield return new ChatResponseUpdate(ChatRole.Assistant, "general");
            }

            public object? GetService(System.Type serviceType, object? serviceKey = null)
            {
                return null;
            }

            public void Dispose()
            {
            }
        }
    }
}
