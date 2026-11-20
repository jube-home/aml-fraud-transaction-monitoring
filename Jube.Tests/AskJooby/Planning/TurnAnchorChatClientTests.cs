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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Guidance;
using Jube.AskJooby.Observability;
using Jube.AskJooby.Planning;
using Jube.AskJooby.Planning.Models;
using Jube.AskJooby.Tools.Delegation;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby.Planning
{
    [Trait("Category", "Unit")]
    public sealed class TurnAnchorChatClientTests
    {
        private const string Ask = "Why did model 7 stop scoring between March and April?";

        private sealed class CapturingClient : IChatClient
        {
            public List<List<ChatMessage>> Seen { get; } = [];

            public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
                CancellationToken cancellationToken = default)
            {
                Seen.Add([.. messages]);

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

        private static async Task PlanAsync(TurnActivityLedger ledger, string? owner = null)
        {
            await new PlanTool(ledger, owner).WritePlan(
            [
                new PlanStep("Find the model", null, "Its id comes back", Status: "in_progress"),
                new PlanStep("Read its scores", null, "Scores come back")
            ]);
        }

        private static List<ChatMessage> History(params ChatMessage[] extra)
        {
            return [new ChatMessage(ChatRole.System, "system"), new ChatMessage(ChatRole.User, Ask), .. extra];
        }

        private static ChatMessage ToolBatch(string tool)
        {
            return new ChatMessage(ChatRole.Assistant, [new FunctionCallContent("c1", tool, new Dictionary<string, object?>())]);
        }

        private static ChatMessage ToolResult()
        {
            return new ChatMessage(ChatRole.Tool, [new FunctionResultContent("c1", "result")]);
        }

        private static bool Anchored(List<ChatMessage> messages)
        {
            return messages.Any(m => (m.Text ?? string.Empty).StartsWith(TurnAnchorChatClient.Marker));
        }

        [Fact]
        public async Task NothingIsAddedWhenThereIsNoPlanAsync()
        {
            var inner = new CapturingClient();
            var client = new TurnAnchorChatClient(inner, new TurnActivityLedger(), PlanningOptions.Default, null, true, Ask);

            await client.GetResponseAsync(History());
            await client.GetResponseAsync(History(ToolBatch("SearchRag"), ToolResult()));

            inner.Seen.Should().OnlyContain(m => !Anchored(m));
        }

        [Fact]
        public async Task NothingIsAddedOnTheFirstCallEvenWithAPlanAsync()
        {
            var ledger = new TurnActivityLedger();
            await PlanAsync(ledger);
            var inner = new CapturingClient();
            var client = new TurnAnchorChatClient(inner, ledger, PlanningOptions.Default, null, true, Ask);

            await client.GetResponseAsync(History());

            Anchored(inner.Seen[0]).Should().BeFalse();
        }

        [Fact]
        public async Task TheAnchorIsAppendedAtTheTailAndTheCallersListIsLeftAloneAsync()
        {
            var ledger = new TurnActivityLedger();
            await PlanAsync(ledger);
            var inner = new CapturingClient();
            var client = new TurnAnchorChatClient(inner, ledger, PlanningOptions.Default, null, true, Ask);
            var messages = History(ToolBatch("SearchRag"), ToolResult());

            await client.GetResponseAsync(History());
            await client.GetResponseAsync(messages);

            var seen = inner.Seen[1];

            seen.Should().HaveCount(messages.Count + 1);
            seen.Take(messages.Count).Should().Equal(messages);
            seen[^1].Text.Should().StartWith(TurnAnchorChatClient.Marker).And.Contain(Ask)
                .And.Contain("1. [>] Find the model").And.Contain("2. [ ] Read its scores");
            messages.Should().HaveCount(4, "the history the loop keeps is never touched");
        }

        [Fact]
        public async Task ASteerIsKeptLastAndTheAnchorGoesJustBeforeItAsync()
        {
            var ledger = new TurnActivityLedger();
            await PlanAsync(ledger);
            var inner = new CapturingClient();
            var client = new TurnAnchorChatClient(inner, ledger, PlanningOptions.Default, null, true, Ask);

            var steer = new ChatMessage(ChatRole.User, GuidanceInjectingChatClient.Preamble + ", and it takes precedence:\n\nuse March");

            await client.GetResponseAsync(History());
            await client.GetResponseAsync(History(ToolBatch("SearchRag"), ToolResult()));
            await client.GetResponseAsync(History(ToolBatch("SearchRag"), ToolResult(), steer));

            var seen = inner.Seen[2];

            seen[^1].Should().BeSameAs(steer);
            seen[^2].Text.Should().StartWith(TurnAnchorChatClient.Marker);
        }

        [Fact]
        public async Task ADelegationResultAnchorsEvenOffTheScheduleAsync()
        {
            var ledger = new TurnActivityLedger();
            await PlanAsync(ledger);
            var inner = new CapturingClient();

            var client = new TurnAnchorChatClient(inner, ledger, new PlanningOptions(AnchorEveryModelCalls: 50), null,
                true, Ask);

            await client.GetResponseAsync(History());
            await client.GetResponseAsync(History(ToolBatch("SearchRag"), ToolResult()));
            await client.GetResponseAsync(History(ToolBatch("SearchRag"), ToolResult(), ToolBatch("SearchRag"), ToolResult()));
            await client.GetResponseAsync(History(ToolBatch("SpawnAgent"), ToolResult()));

            Anchored(inner.Seen[1]).Should().BeTrue("the first batch is anchored");
            Anchored(inner.Seen[2]).Should().BeFalse("it is off the schedule and not a delegation");
            Anchored(inner.Seen[3]).Should().BeTrue("a specialist just reported");
        }

        [Fact]
        public async Task AnOverlongAskIsCutAtTheSettingAsync()
        {
            var ledger = new TurnActivityLedger();
            await PlanAsync(ledger);
            var inner = new CapturingClient();

            var client = new TurnAnchorChatClient(inner, ledger, new PlanningOptions(AnchorMaxAskCharacters: 100), null,
                true, new string('q', 500));

            await client.GetResponseAsync(History());
            await client.GetResponseAsync(History(ToolBatch("SearchRag"), ToolResult()));

            inner.Seen[1][^1].Text.Should().Contain(new string('q', 100) + "...").And.NotContain(new string('q', 101));
        }

        [Fact]
        public async Task ASpecialistsAnchorSaysItIsItsAssignmentAndUsesItsStablesPlanAsync()
        {
            var ledger = new TurnActivityLedger();
            await PlanAsync(ledger, "model-risk");
            var inner = new CapturingClient();

            var client = new TurnAnchorChatClient(inner, ledger, PlanningOptions.Default, "model-risk", false,
                "Inspect model 7");

            await client.GetResponseAsync(History());
            await client.GetResponseAsync(History(ToolBatch("SearchRag"), ToolResult()));

            inner.Seen[1][^1].Text.Should().Contain("Your assignment, verbatim:").And.Contain("Inspect model 7")
                .And.NotContain("The caller asked");
        }

        [Fact]
        public async Task ModeOffAddsNothingAsync()
        {
            var ledger = new TurnActivityLedger();
            await PlanAsync(ledger);
            var inner = new CapturingClient();
            var client = new TurnAnchorChatClient(inner, ledger, new PlanningOptions(Anchor: AnchorMode.Off), null, true, Ask);

            await client.GetResponseAsync(History());
            await client.GetResponseAsync(History(ToolBatch("SearchRag"), ToolResult()));

            inner.Seen.Should().OnlyContain(m => !Anchored(m));
        }
    }
}
