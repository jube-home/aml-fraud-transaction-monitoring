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
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Agents.Models;
using Jube.AskJooby.Governance;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Observability;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby.Health
{
    [Trait("Category", "AskJooby")]
    public sealed class GovernedChatClientHealthTests
    {
        private static async Task<List<AgentStreamItem>> Drain(Channel<AgentStreamItem> channel)
        {
            channel.Writer.Complete();

            var items = new List<AgentStreamItem>();

            await foreach (var item in channel.Reader.ReadAllAsync())
            {
                items.Add(item);
            }

            return items;
        }

        private static async Task CallAsync(GovernedChatClient client)
        {
            await client.GetResponseAsync([new ChatMessage(ChatRole.User, "hello")]);
        }

        [Fact]
        public async Task AQuietTurnPutsNothingOnTheStreamHoweverManyModelCallsItMakes()
        {
            var governor = new TurnGovernor(TurnGovernorOptions.Default, new TurnActivityLedger(), null,
                new ManualTimeProvider());

            var channel = Channel.CreateUnbounded<AgentStreamItem>();
            var client = new GovernedChatClient(new EchoClient(), governor, channel.Writer);

            for (var i = 0; i < 5; i++)
            {
                await CallAsync(client);
            }

            (await Drain(channel)).Should().BeEmpty();
        }

        [Fact]
        public async Task ATurnThatTurnsHeavyPutsOneHealthItemOnTheStreamAndNotOneForEveryCallAfterIt()
        {
            var ledger = new TurnActivityLedger();
            var governor = new TurnGovernor(TurnGovernorOptions.Default, ledger, null, new ManualTimeProvider());
            var channel = Channel.CreateUnbounded<AgentStreamItem>();
            var client = new GovernedChatClient(new EchoClient(), governor, channel.Writer);

            await CallAsync(client);

            for (var i = 0; i < 7; i++)
            {
                ledger.RecordToolCall();
                governor.RecordToolOutcome("SearchRag", false, $"passage {i}", false);
            }

            await CallAsync(client);
            await CallAsync(client);

            var items = await Drain(channel);

            items.Should().ContainSingle();
            items[0].Kind.Should().Be(AgentStreamItemKind.Health);
            items[0].Health!.Effort.Should().Be(TurnEffortGrade.Heavy);
            items[0].Text.Should().Contain("Heavy");
        }

        [Fact]
        public async Task AWorseningTurnPutsAFurtherItemOnTheStream()
        {
            var ledger = new TurnActivityLedger();
            var governor = new TurnGovernor(TurnGovernorOptions.Default, ledger, null, new ManualTimeProvider());
            var channel = Channel.CreateUnbounded<AgentStreamItem>();
            var client = new GovernedChatClient(new EchoClient(), governor, channel.Writer);

            for (var i = 0; i < 7; i++)
            {
                ledger.RecordToolCall();
                governor.RecordToolOutcome("SearchRag", false, $"passage {i}", false);
            }

            await CallAsync(client);

            for (var i = 7; i < 14; i++)
            {
                ledger.RecordToolCall();
                governor.RecordToolOutcome("SearchRag", false, $"passage {i}", false);
            }

            await CallAsync(client);

            var items = await Drain(channel);

            items.Select(i => i.Health!.Effort).Should().Equal(TurnEffortGrade.Heavy, TurnEffortGrade.Extreme);
        }

        [Fact]
        public async Task HealthSwitchedOffByTheSettingPutsNothingOnTheStream()
        {
            var ledger = new TurnActivityLedger();

            var governor = new TurnGovernor(new TurnGovernorOptions(Health: new TurnHealthThresholds(Enabled: false)),
                ledger, null, new ManualTimeProvider());

            var channel = Channel.CreateUnbounded<AgentStreamItem>();
            var client = new GovernedChatClient(new EchoClient(), governor, channel.Writer);

            for (var i = 0; i < 20; i++)
            {
                ledger.RecordToolCall();
                governor.RecordToolOutcome("SearchRag", false, $"passage {i}", false);
            }

            await CallAsync(client);

            (await Drain(channel)).Should().BeEmpty();
        }

        [Fact]
        public async Task AClientWithNoTranscriptNeverFailsBecauseOfHealthAsync()
        {
            var governor = new TurnGovernor(new TurnGovernorOptions(MaxModelCalls: 1), new TurnActivityLedger(), null,
                new ManualTimeProvider());

            var client = new GovernedChatClient(new EchoClient(), governor);

            await CallAsync(client);

            governor.Health().Level.Should().Be(TurnHealthLevel.OffTrack);
        }

        private sealed class EchoClient : IChatClient
        {
            public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
                CancellationToken cancellationToken = default)
            {
                return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")));
            }

            public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
                IEnumerable<ChatMessage> messages, ChatOptions? options = null,
                [EnumeratorCancellation] CancellationToken cancellationToken = default)
            {
                await Task.CompletedTask;

                yield return new ChatResponseUpdate(ChatRole.Assistant, "ok");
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
