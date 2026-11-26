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
using Jube.AskJooby.Governance;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Observability;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class FunctionInvocationIterationCapTests
    {
        [Fact]
        public async Task TheLibraryCapStopsTheLoopButLeavesNoAnswerBehindAsync()
        {
            var invocations = 0;

            var tool = AIFunctionFactory.Create(() =>
            {
                invocations++;

                return "more";
            }, "KeepGoing");

            var client = new FunctionInvokingChatClient(new AlwaysCallsAToolChatClient("KeepGoing"))
            {
                MaximumIterationsPerRequest = 3
            };

            var response = await client.GetResponseAsync(
                [new ChatMessage(ChatRole.User, "go")], new ChatOptions { Tools = [tool] });

            invocations.Should().BeLessThanOrEqualTo(4,
                "the cap bounds the loop, which is the only thing it was ever relied on for");

            response.Text.Should().BeNullOrEmpty(
                "the library gives up without synthesising anything, so the caller is left with no "
                + "answer at all -- the reason the governor wraps up before this backstop is reached");
        }

        [Fact]
        public async Task TheGovernorEndsTheSameLoopWithAnAnswerBeforeTheLibraryCapIsReachedAsync()
        {
            var invocations = 0;

            var tool = AIFunctionFactory.Create(() =>
            {
                invocations++;

                return "more";
            }, "KeepGoing");

            var ledger = new TurnActivityLedger();

            var governor = new TurnGovernor(
                new TurnGovernorOptions(MaxModelCalls: 4, LoopRepeatThreshold: 0), ledger, null,
                new ManualTimeProvider());

            var governed = new GovernedChatClient(new WrapsUpWhenToolsAreRemovedChatClient("KeepGoing"), governor);

            var client = new FunctionInvokingChatClient(governed) { MaximumIterationsPerRequest = 50 };

            var governedTool = new BudgetedAiFunction(tool, null, ledger, governor);

            var response = await client.GetResponseAsync(
                [new ChatMessage(ChatRole.User, "go")], new ChatOptions { Tools = [governedTool] });

            response.Text.Should().Contain("Best answer from what I have",
                "once the governor takes the tools away the model can only answer, and the loop ends there");

            invocations.Should().BeLessThan(4);
            governor.HardReason.Should().Be(TurnStopReason.IterationCap);
        }
    }
}
