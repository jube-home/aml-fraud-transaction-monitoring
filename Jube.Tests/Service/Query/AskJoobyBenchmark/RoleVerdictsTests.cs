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


using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Unit")]
    public sealed class RoleVerdictsTests
    {
        private static Dictionary<AskJoobyCompatibilityProbe, AskJoobyProbeOutcome> AllPassed()
        {
            return Enum.GetValues<AskJoobyCompatibilityProbe>().ToDictionary(k => k, _ => AskJoobyProbeOutcome.Passed);
        }

        [Fact]
        public void EveryProbePassedFillsEveryRole()
        {
            var verdict = RoleVerdicts.Of(AllPassed());

            verdict.MainChat.Should().BeTrue();
            verdict.Validator.Should().BeTrue();
            verdict.Utility.Should().BeTrue();
            verdict.JsonSteps.Should().BeTrue();
        }

        [Theory]
        [InlineData(AskJoobyCompatibilityProbe.EndpointReachable)]
        [InlineData(AskJoobyCompatibilityProbe.ToolCallValidJson)]
        [InlineData(AskJoobyCompatibilityProbe.ToolCallStreaming)]
        [InlineData(AskJoobyCompatibilityProbe.ToolResultRoundTrip)]
        [InlineData(AskJoobyCompatibilityProbe.ToolMarkupLeak)]
        [InlineData(AskJoobyCompatibilityProbe.ContextWindow)]
        public void AFailedBlockingProbeTakesTheMainChatRoleAway(AskJoobyCompatibilityProbe probe)
        {
            var outcomes = AllPassed();
            outcomes[probe] = AskJoobyProbeOutcome.Failed;

            RoleVerdicts.Of(outcomes).MainChat.Should().BeFalse();
        }

        [Fact]
        public void AWarningOnABlockingProbeStillFillsTheMainChatRole()
        {
            var outcomes = AllPassed();
            outcomes[AskJoobyCompatibilityProbe.ToolResultRoundTrip] = AskJoobyProbeOutcome.Warning;

            RoleVerdicts.Of(outcomes).MainChat.Should().BeTrue();
        }

        [Fact]
        public void TheValidatorNeedsBothAnswerFormatsToPassOutright()
        {
            var outcomes = AllPassed();
            outcomes[AskJoobyCompatibilityProbe.TopicBoundaryFormat] = AskJoobyProbeOutcome.Warning;

            RoleVerdicts.Of(outcomes).Validator.Should().BeFalse();
        }

        [Fact]
        public void AFailedTemperatureProbeTakesTheValidatorRoleAway()
        {
            var outcomes = AllPassed();
            outcomes[AskJoobyCompatibilityProbe.TemperatureZero] = AskJoobyProbeOutcome.Failed;

            RoleVerdicts.Of(outcomes).Validator.Should().BeFalse();
        }

        [Fact]
        public void AMissingProbeIsNotAPass()
        {
            var outcomes = AllPassed();
            outcomes.Remove(AskJoobyCompatibilityProbe.UtilityFormats);
            outcomes.Remove(AskJoobyCompatibilityProbe.JsonMode);

            var verdict = RoleVerdicts.Of(outcomes);

            verdict.Utility.Should().BeFalse();
            verdict.JsonSteps.Should().BeFalse();
        }

        [Fact]
        public void AnEmptyResultFillsNoRole()
        {
            var verdict = RoleVerdicts.Of(new Dictionary<AskJoobyCompatibilityProbe, AskJoobyProbeOutcome>());

            verdict.MainChat.Should().BeFalse();
            verdict.Validator.Should().BeFalse();
            verdict.Utility.Should().BeFalse();
            verdict.JsonSteps.Should().BeFalse();
        }
    }
}
