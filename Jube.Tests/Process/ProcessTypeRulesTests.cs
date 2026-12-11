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
using System.Linq;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessTypeRulesTests
    {
        [Theory]
        [InlineData(1, "jube.case.close", false)]
        [InlineData(1, "jube.decision.apply", false)]
        [InlineData(1, "jube.approval.approve", true)]
        [InlineData(2, "jube.case.close", true)]
        [InlineData(2, "jube.decision.apply", true)]
        [InlineData(2, "jube.approval.approve", false)]
        [InlineData(3, "jube.case.close", true)]
        [InlineData(3, "jube.decision.apply", true)]
        [InlineData(3, "jube.approval.approve", true)]
        [InlineData(4, "jube.case.close", true)]
        [InlineData(4, "jube.decision.apply", true)]
        [InlineData(4, "jube.approval.approve", true)]
        [InlineData(2, "jube.tool.CaseSummaryGet", false)]
        [InlineData(3, "jube.agent.process-observer", false)]
        public void EachTypeRefusesItsTopicFamilies(int type, string topic, bool refused)
        {
            ProcessTypeRules.RefusedTopics(type, [topic]).Count.Should().Be(refused ? 1 : 0);
        }

        [Fact]
        public void OnlyACaseProcessCollectsCaseForms()
        {
            Enum.GetValues<ProcessType>().Where(t => ProcessTypeRules.AllowsCaseForms((int)t))
                .Should().Equal(ProcessType.Case);
        }

        [Fact]
        public void TheDeclaredTypesAreThoseOfTheEnumeration()
        {
            Enum.GetValues<ProcessType>().Should().OnlyContain(t => ProcessTypeRules.IsDeclared((int)t));
            ProcessTypeRules.IsDeclared(0).Should().BeFalse();
            ProcessTypeRules.IsDeclared(5).Should().BeFalse();
        }

        [Fact]
        public void OnlyAnApprovalStepInfersAType()
        {
            ProcessTypeRules.Infer(["jube.case.close", "jube.approval.approve"]).Should().Be((int)ProcessType.Approval);
            ProcessTypeRules.Infer(["jube.case.close"]).Should().BeNull();
        }

        [Theory]
        [InlineData(ProcessOfferPlace.Case, 1, true)]
        [InlineData(ProcessOfferPlace.Case, 2, false)]
        [InlineData(ProcessOfferPlace.Case, null, true)]
        [InlineData(ProcessOfferPlace.ModelApproval, 2, true)]
        [InlineData(ProcessOfferPlace.ModelApproval, 1, false)]
        [InlineData(ProcessOfferPlace.ModelApproval, null, false)]
        [InlineData(ProcessOfferPlace.ActivationRule, 4, true)]
        [InlineData(ProcessOfferPlace.ActivationRule, 1, false)]
        [InlineData(ProcessOfferPlace.ActivationRule, null, true)]
        [InlineData(ProcessOfferPlace.Manual, 3, true)]
        [InlineData(ProcessOfferPlace.Manual, null, true)]
        public void APlaceIsOfferedItsOwnTypeAndUntypedProcessesExceptForModelApproval(
            ProcessOfferPlace place, int? type, bool offered)
        {
            ProcessTypeRules.IsOffered(type, place).Should().Be(offered);
        }
    }
}
