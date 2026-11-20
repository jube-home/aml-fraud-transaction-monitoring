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
using System.Threading.Channels;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Agents.Models;
using Jube.AskJooby.Governance;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Observability;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class GovernedChatClientTests
    {
        private static TurnGovernor Governor(TurnGovernorOptions options, out TurnActivityLedger ledger)
        {
            ledger = new TurnActivityLedger();

            return new TurnGovernor(options, ledger, null, new ManualTimeProvider());
        }

        private static ChatOptions WithATool()
        {
            return new ChatOptions
            {
                Tools = [AIFunctionFactory.Create(() => "x", "SomeTool")],
                ToolMode = ChatToolMode.Auto
            };
        }

        [Fact]
        public async Task ANormalCallPassesThroughUntouchedAsync()
        {
            var inner = new CapturingChatClient();
            var client = new GovernedChatClient(inner, Governor(TurnGovernorOptions.Default, out _));
            var options = WithATool();

            await client.GetResponseAsync([new ChatMessage(ChatRole.User, "hello")], options);

            inner.Messages.Should().HaveCount(1);
            inner.Options.Should().BeSameAs(options);
            inner.Options!.Tools.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task ASoftLimitAddsOneNudgeToTheMessagesAndLeavesTheToolsAloneAsync()
        {
            var governor = Governor(new TurnGovernorOptions(MaxModelCalls: 10), out _);

            for (var i = 0; i < 6; i++)
            {
                governor.RecordModelCall();
            }

            var inner = new CapturingChatClient();
            var client = new GovernedChatClient(inner, governor);

            await client.GetResponseAsync([new ChatMessage(ChatRole.User, "hello")], WithATool());

            inner.Messages.Should().HaveCount(2);
            inner.Messages.Last().Text.Should().Contain("Answer now");
            inner.Options!.Tools.Should().NotBeNullOrEmpty("a nudge is advice, not a withdrawal of the tools");

            await client.GetResponseAsync([new ChatMessage(ChatRole.User, "hello")], WithATool());

            inner.Messages.Should().HaveCount(1, "the nudge is given once, not on every model call after it");
        }

        [Fact]
        public async Task AHardLimitRemovesEveryToolAndTellsTheModelToAnswerFromWhatItHasAsync()
        {
            var governor = Governor(new TurnGovernorOptions(MaxModelCalls: 3), out _);
            governor.RecordModelCall();
            governor.RecordModelCall();

            var inner = new CapturingChatClient();
            var client = new GovernedChatClient(inner, governor);
            var options = WithATool();

            await client.GetResponseAsync([new ChatMessage(ChatRole.User, "hello")], options);

            inner.Options!.Tools.Should().BeNullOrEmpty(
                "without tools the model has nothing to call, so the only thing left to produce is the answer");

            inner.Options.ToolMode.Should().BeNull();
            inner.Messages.Last().Text.Should().Contain("no more tools are available");
            options.Tools.Should().NotBeNullOrEmpty("the caller's own options must not be altered in place");
        }

        [Fact]
        public async Task TheSameShapingAppliesToStreamingCallsAsync()
        {
            var governor = Governor(new TurnGovernorOptions(MaxModelCalls: 1), out _);
            var inner = new CapturingChatClient();
            var client = new GovernedChatClient(inner, governor);

            await foreach (var _ in client.GetStreamingResponseAsync(
                               [new ChatMessage(ChatRole.User, "hello")], WithATool()))
            {
            }

            inner.Options!.Tools.Should().BeNullOrEmpty();
            inner.Messages.Last().Text.Should().Contain("no more tools are available");
        }

        [Fact]
        public async Task WrappingUpIsAnnouncedOnTheTranscriptOnlyOnceAsync()
        {
            var governor = Governor(new TurnGovernorOptions(MaxModelCalls: 1), out _);
            var channel = Channel.CreateUnbounded<AgentStreamItem>();
            var client = new GovernedChatClient(new CapturingChatClient(), governor, channel.Writer, "[Jooby]");

            await client.GetResponseAsync([new ChatMessage(ChatRole.User, "a")], WithATool());
            await client.GetResponseAsync([new ChatMessage(ChatRole.User, "b")], WithATool());

            channel.Writer.Complete();

            var items = new List<AgentStreamItem>();

            await foreach (var item in channel.Reader.ReadAllAsync())
            {
                items.Add(item);
            }

            var steps = items.Where(i => i.Kind == AgentStreamItemKind.Step).ToList();

            steps.Should().ContainSingle();
            steps[0].Text.Should().Contain("Wrapping up").And.Contain("[Jooby]");
        }

        [Fact]
        public async Task EveryModelCallIsCountedAgainstTheTurnAsync()
        {
            var governor = Governor(TurnGovernorOptions.Default, out _);
            var client = new GovernedChatClient(new CapturingChatClient(), governor);

            await client.GetResponseAsync([new ChatMessage(ChatRole.User, "a")]);
            await client.GetResponseAsync([new ChatMessage(ChatRole.User, "b")]);

            governor.ModelCalls.Should().Be(2);
        }

        [Fact]
        public async Task AToolThatIsCalledAfterTheTurnHasEndedIsRefusedWithoutRunningAsync()
        {
            var governor = Governor(new TurnGovernorOptions(MaxToolCalls: 1), out var ledger);
            ledger.RecordToolCall();
            var ran = false;

            var function = new BudgetedAiFunction(
                AIFunctionFactory.Create(() =>
                {
                    ran = true;

                    return "did the work";
                }, "DoWork"), null, ledger, governor);

            var result = await function.InvokeAsync(new AIFunctionArguments());

            ran.Should().BeFalse();
            result?.ToString().Should().Contain("Do not call another tool");
        }

        [Fact]
        public async Task AGovernedToolCountsAndRecordsEachCallItRunsAsync()
        {
            var governor = Governor(TurnGovernorOptions.Default, out var ledger);

            var function = new BudgetedAiFunction(
                AIFunctionFactory.Create(() => "ok", "DoWork"), null, ledger, governor);

            await function.InvokeAsync(new AIFunctionArguments());
            await function.InvokeAsync(new AIFunctionArguments());
            await function.InvokeAsync(new AIFunctionArguments());

            ledger.ToolCalls.Should().Be(3);
            governor.Assess().Reason.Should().Be(TurnStopReason.LoopDetected);
        }

        private sealed class CapturingChatClient : IChatClient
        {
            public IReadOnlyList<ChatMessage> Messages { get; private set; } = [];
            public ChatOptions? Options { get; private set; }

            public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
                ChatOptions? options = null, CancellationToken cancellationToken = default)
            {
                Messages = messages.ToList();
                Options = options;

                return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "reply")));
            }

            public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
                IEnumerable<ChatMessage> messages, ChatOptions? options = null,
                [EnumeratorCancellation] CancellationToken cancellationToken = default)
            {
                Messages = messages.ToList();
                Options = options;

                await Task.CompletedTask;

                yield return new ChatResponseUpdate(ChatRole.Assistant, "reply");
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
