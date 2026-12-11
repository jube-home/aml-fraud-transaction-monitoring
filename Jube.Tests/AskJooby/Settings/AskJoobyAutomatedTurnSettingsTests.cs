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
using Xunit;

namespace Jube.Test.AskJooby.Settings
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyAutomatedTurnSettingsTests
    {
        private static AskJoobySettingsSnapshot Snapshot(string? calls = null, string? tokens = null,
            string? automatedCalls = null, string? automatedTokens = null)
        {
            return AskJoobySettingsSnapshot.FromEnvironment(key => key switch
            {
                "AskJoobyMaxModelCallsPerTurn" => calls,
                "AskJoobyTurnTokenBudget" => tokens,
                "AskJoobyAutomatedMaxModelCallsPerTurn" => automatedCalls,
                "AskJoobyAutomatedTurnTokenBudget" => automatedTokens,
                _ => null
            });
        }

        [Fact]
        public void AnAutomatedTurnTakesTheAutomatedLimitsWhereTheyAreTheLower()
        {
            var automated = Snapshot().ForAutomatedTurn();

            automated.Int32("AskJoobyMaxModelCallsPerTurn").Should().Be(20);
            automated.Whole("AskJoobyTurnTokenBudget").Should().Be(500000);
        }

        [Fact]
        public void AnAutomatedTurnNeverGetsMoreThanAChatTurn()
        {
            var automated = Snapshot("5", "20000", "50", "900000").ForAutomatedTurn();

            automated.Int32("AskJoobyMaxModelCallsPerTurn").Should().Be(5);
            automated.Whole("AskJoobyTurnTokenBudget").Should().Be(20000);
        }

        [Fact]
        public void TheChatSnapshotIsLeftAsItWasAndEveryOtherSettingIsCarriedOver()
        {
            var chat = Snapshot();
            var automated = chat.ForAutomatedTurn();

            chat.Int32("AskJoobyMaxModelCallsPerTurn").Should().Be(150);
            chat.Whole("AskJoobyTurnTokenBudget").Should().Be(10000000);
            automated.Int32("AskJoobyMaxToolCallsPerTurn").Should().Be(chat.Int32("AskJoobyMaxToolCallsPerTurn"));
            automated.All.Should().HaveSameCount(chat.All);
            automated.Stamp.Should().NotBe(chat.Stamp);
        }
    }
}
