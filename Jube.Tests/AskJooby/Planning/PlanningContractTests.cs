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
using FluentAssertions;
using Jube.AskJooby.Planning;
using Jube.AskJooby.Planning.Models;
using Jube.AskJooby.Settings;
using Jube.Data.Repository.Models;
using Xunit;

namespace Jube.Test.AskJooby.Planning
{
    [Trait("Category", "Unit")]
    public sealed class PlanningContractTests
    {
        [Fact]
        public void TheEventKindsTheAgentWritesAreTheKindsTheTableHolds()
        {
            ((int)PlanEventKind.PlanWritten).Should().Be((int)AskJoobyTurnEventKind.PlanWritten);
            ((int)PlanEventKind.PlanUpdated).Should().Be((int)AskJoobyTurnEventKind.PlanUpdated);
            ((int)PlanEventKind.Anchored).Should().Be((int)AskJoobyTurnEventKind.Anchored);
            ((int)PlanEventKind.Refusal).Should().Be((int)AskJoobyTurnEventKind.Refusal);

            Enum.GetNames<PlanEventKind>().Should().OnlyContain(n => Enum.IsDefined(typeof(AskJoobyTurnEventKind), n));
        }

        [Fact]
        public void TheDefaultsInTheOptionsRecordAreTheDefaultsInTheCatalogue()
        {
            var fromCatalogue = PlanningOptionsFactory.From(AskJoobySettingsSnapshot.FromEnvironment(null));

            fromCatalogue.Should().Be(PlanningOptions.Default);
            PlanningOptions.Default.Mode.Should().Be(PlanMode.Advisory);
            PlanningOptions.Default.MaxSteps.Should().Be(8);
            PlanningOptions.Default.PlanningCallThinking.Should().BeFalse();
        }

        [Fact]
        public void AnEnvironmentValueIsReadThroughTheSettingsIntoTheOptions()
        {
            var snapshot = AskJoobySettingsSnapshot.FromEnvironment(key => key switch
            {
                "AskJoobyPlanMode" => "2",
                "AskJoobyAnchorMode" => "1",
                "AskJoobyMaxReplansPerTurn" => "1",
                "AskJoobyPlanningCallThinking" => "True",
                _ => null
            });

            var options = PlanningOptionsFactory.From(snapshot);

            options.Mode.Should().Be(PlanMode.Required);
            options.Anchor.Should().Be(AnchorMode.OnDelegation);
            options.MaxReplansPerTurn.Should().Be(1);
            options.PlanningCallThinking.Should().BeTrue();
        }

        [Theory]
        [InlineData("AskJoobyPlanMode", 0, 2)]
        [InlineData("AskJoobyAnchorMode", 0, 2)]
        public void TheModeSettingsCannotHoldAValueTheEnumDoesNotKnow(string key, int min, int max)
        {
            var definition = AskJoobySettingCatalogue.Get(key);

            ((int)definition.Min!.Value).Should().Be(min);
            ((int)definition.Max!.Value).Should().Be(max);
        }
    }
}
