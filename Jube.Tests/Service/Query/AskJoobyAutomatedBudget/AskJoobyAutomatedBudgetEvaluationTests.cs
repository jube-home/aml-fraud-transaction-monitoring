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

using FluentAssertions;
using Jube.AskJooby.Settings;
using Jube.Data.Query.GetAskJoobyAutomatedSpendQuery;
using Jube.Service.Query.AskJoobyAutomatedBudget;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyAutomatedBudget
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyAutomatedBudgetEvaluationTests
    {
        private static AskJoobySettingsSnapshot Settings(string? measure = null, string? tokens = null,
            string? cost = null, string? cachedWeight = null)
        {
            return AskJoobySettingsSnapshot.FromEnvironment(key => key switch
            {
                "AskJoobyAutomatedDailyBudgetMeasure" => measure,
                "AskJoobyAutomatedDailyTokenBudget" => tokens,
                "AskJoobyAutomatedDailyCostBudget" => cost,
                "AskJoobyCachedTokenBudgetWeight" => cachedWeight,
                _ => null
            });
        }

        [Fact]
        public void SpendUnderTheTokenBudgetIsNotSpent()
        {
            var state = AskJoobyAutomatedBudgetService.Evaluate(
                new GetAskJoobyAutomatedSpendQueryDto { InputTokens = 40000, OutputTokens = 9999 },
                Settings(tokens: "50000"));

            state.Spent.Should().BeFalse();
            state.Measure.Should().Be("Tokens");
            state.Used.Should().Be(49999);
            state.Limit.Should().Be(50000);
        }

        [Fact]
        public void SpendThatReachesTheTokenBudgetIsSpent()
        {
            var state = AskJoobyAutomatedBudgetService.Evaluate(
                new GetAskJoobyAutomatedSpendQueryDto { InputTokens = 40000, OutputTokens = 10000 },
                Settings(tokens: "50000"));

            state.Spent.Should().BeTrue();
            state.Describe().Should().Be("50000 of 50000 tokens");
        }

        [Fact]
        public void TheDefaultMeasureIsTokensAndTheDefaultBudgetIsFiveMillion()
        {
            var state = AskJoobyAutomatedBudgetService.Evaluate(new GetAskJoobyAutomatedSpendQueryDto(), Settings());

            state.Measure.Should().Be("Tokens");
            state.Limit.Should().Be(5000000);
            state.Spent.Should().BeFalse();
        }

        [Fact]
        public void CachedInputCountsAtItsWeightAsItDoesInTheTurnBudget()
        {
            var spend = new GetAskJoobyAutomatedSpendQueryDto
            {
                InputTokens = 100000, CachedInputTokens = 80000, OutputTokens = 1000
            };

            AskJoobyAutomatedBudgetService.WeightedTokens(spend, 0.1).Should().Be(29000);
            AskJoobyAutomatedBudgetService.WeightedTokens(spend, 1).Should().Be(101000);
        }

        [Fact]
        public void CachedInputLargerThanTheInputIsNotAllowedToTurnTheTotalNegative()
        {
            var spend = new GetAskJoobyAutomatedSpendQueryDto { InputTokens = 100, CachedInputTokens = 5000 };

            AskJoobyAutomatedBudgetService.WeightedTokens(spend, 0.1).Should().Be(10);
        }

        [Fact]
        public void WithCostAsTheMeasureTheCostBudgetDecides()
        {
            var spend = new GetAskJoobyAutomatedSpendQueryDto
            {
                InputTokens = 900000000, Cost = 1.5, CostedTurns = 3
            };

            var under = AskJoobyAutomatedBudgetService.Evaluate(spend, Settings("Cost", cost: "2"));
            var over = AskJoobyAutomatedBudgetService.Evaluate(spend, Settings("cost", cost: "1.5"));

            under.Spent.Should().BeFalse();
            under.Measure.Should().Be("Cost");
            over.Spent.Should().BeTrue();
            over.Describe().Should().Be("1.5 of 1.5 cost");
        }

        [Fact]
        public void WithCostAsTheMeasureButNoCostRecordedTheTokenBudgetStillHolds()
        {
            var spend = new GetAskJoobyAutomatedSpendQueryDto { InputTokens = 60000 };

            var state = AskJoobyAutomatedBudgetService.Evaluate(spend, Settings("Cost", "50000", "2"));

            state.Spent.Should().BeTrue();
            state.Measure.Should().Be("Tokens");
        }

        [Fact]
        public void WithCostAsTheMeasureAndNothingSpentTheCostBudgetIsReported()
        {
            var state = AskJoobyAutomatedBudgetService.Evaluate(new GetAskJoobyAutomatedSpendQueryDto(),
                Settings("Cost", cost: "2"));

            state.Spent.Should().BeFalse();
            state.Measure.Should().Be("Cost");
        }
    }
}
