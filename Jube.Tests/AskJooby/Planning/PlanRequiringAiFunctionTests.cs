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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Observability;
using Jube.AskJooby.Planning;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby.Planning
{
    [Trait("Category", "Unit")]
    public sealed class PlanRequiringAiFunctionTests
    {
        private static AIFunction Tool(string name, List<string> calls)
        {
            return AIFunctionFactory.Create(() =>
            {
                calls.Add(name);

                return "ran";
            }, name);
        }

        private static async Task<object?> RunAsync(AIFunction function)
        {
            return (await function.InvokeAsync(new AIFunctionArguments()))?.ToString();
        }

        [Fact]
        public async Task TheFirstSpawnWithoutAPlanIsRefusedOnceAndThenTheClaimIsGoneAsync()
        {
            var calls = new List<string>();
            var ledger = new TurnActivityLedger();
            var spawn = new PlanRequiringAiFunction(Tool("SpawnAgent", calls), ledger);

            (await RunAsync(spawn)).Should().Be(PlanRequiringAiFunction.Refusal);
            (await RunAsync(spawn)).Should().Be("ran");

            calls.Should().Equal("SpawnAgent");
        }

        [Fact]
        public async Task TheThirdOtherToolCallWithoutAPlanIsRefusedButTheFirstTwoAreNotAsync()
        {
            var calls = new List<string>();
            var ledger = new TurnActivityLedger();
            var search = new PlanRequiringAiFunction(Tool("SearchRag", calls), ledger);

            (await RunAsync(search)).Should().Be("ran");
            ledger.RecordToolCall();
            (await RunAsync(search)).Should().Be("ran");
            ledger.RecordToolCall();
            (await RunAsync(search)).Should().Be(PlanRequiringAiFunction.Refusal);
        }

        [Fact]
        public async Task TheThirdCallOfABatchStartedTogetherIsRefusedAsync()
        {
            var calls = new List<string>();
            var ledger = new TurnActivityLedger();
            var search = new PlanRequiringAiFunction(Tool("SearchRag", calls), ledger);

            var results = await Task.WhenAll(RunAsync(search), RunAsync(search), RunAsync(search), RunAsync(search));

            results.Count(r => (string?)r == PlanRequiringAiFunction.Refusal).Should().Be(1);
            calls.Should().HaveCount(3);
        }

        [Fact]
        public async Task CallsThatTheGateNeverCountsDoNotBringTheRefusalForwardAsync()
        {
            var calls = new List<string>();
            var ledger = new TurnActivityLedger();
            var write = new PlanRequiringAiFunction(Tool("WritePlan", calls), ledger);
            var health = new PlanRequiringAiFunction(Tool("CheckTurnHealth", calls), ledger);
            var search = new PlanRequiringAiFunction(Tool("SearchRag", calls), ledger);

            await RunAsync(health);
            await RunAsync(health);
            await RunAsync(health);

            (await RunAsync(search)).Should().Be("ran");
            (await RunAsync(search)).Should().Be("ran");
            (await RunAsync(search)).Should().Be(PlanRequiringAiFunction.Refusal);
            (await RunAsync(write)).Should().Be("ran");
        }

        [Fact]
        public async Task APlanTurnsTheRefusalOffAndWritingThePlanIsNeverRefusedAsync()
        {
            var calls = new List<string>();
            var ledger = new TurnActivityLedger();
            var write = new PlanRequiringAiFunction(Tool("WritePlan", calls), ledger);
            var spawn = new PlanRequiringAiFunction(Tool("SpawnAgent", calls), ledger);

            (await RunAsync(write)).Should().Be("ran");

            PlanFixtures.WritePlan(ledger, null, ("Look up", null, null));

            (await RunAsync(spawn)).Should().Be("ran");
            ledger.TryClaimPlanRefusal().Should().BeTrue("a refusal was never used");
        }
    }
}
