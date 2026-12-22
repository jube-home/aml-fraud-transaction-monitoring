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
using Jube.AskJooby.Planning.Models;
using Jube.AskJooby.Resume;
using Jube.AskJooby.Resume.Models;
using Xunit;

namespace Jube.Test.AskJooby.Resume
{
    [Trait("Category", "AskJooby")]
    public sealed class ResumePlanAndBriefTests
    {
        private static PlanSnapshot Plan()
        {
            return new PlanSnapshot(3,
            [
                new PlanStepState(1, "Find the model", null, null, "found", PlanStepStatus.Done),
                new PlanStepState(2, "Count the rows", "assistant-admin", "assistant-admin", "counted",
                    PlanStepStatus.InProgress),
                new PlanStepState(3, "Say which has most", null, null, "said", PlanStepStatus.Pending)
            ], "scope changed");
        }

        [Fact]
        public void ThePlanSurvivesStorageWithItsMarksSpecialistsAndReason()
        {
            var restored = ResumePlanJson.Deserialize(ResumePlanJson.Serialize(Plan()));

            restored.Should().NotBeNull();
            restored!.Revision.Should().Be(3);
            restored.Reason.Should().Be("scope changed");
            restored.Steps.Should().HaveCount(3);
            restored.Steps[0].Status.Should().Be(PlanStepStatus.Done);
            restored.Steps[1].Status.Should().Be(PlanStepStatus.InProgress);
            restored.Steps[1].Specialist.Should().Be("assistant-admin");
            restored.Steps[2].Check.Should().Be("said");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not json")]
        [InlineData("{\"steps\":[]}")]
        public void AnUnreadablePlanIsNoPlan(string? json)
        {
            ResumePlanJson.Deserialize(json).Should().BeNull();
        }

        [Fact]
        public void TheBriefCarriesTheVerbatimAskThePlanWithMarksAndTheDigest()
        {
            var brief = ResumeBrief.Build(
                new ResumeContext(7, "Count the rows for tenant X", "WallClock", Plan(),
                    "- RunSqlQuery(x) returned: 4"),
                600);

            brief.Should().StartWith("[Turn anchor");
            brief.Should().Contain("WallClock").And.Contain("Count the rows for tenant X");
            brief.Should().Contain("1. [x] Find the model").And.Contain("2. [>] Count the rows");
            brief.Should().Contain("- RunSqlQuery(x) returned: 4");
            brief.Should().Contain("Carry on from the first step that is not done");
        }

        [Fact]
        public void TheBriefSaysWhenThereWasNoPlanAndCapsAVeryLongAsk()
        {
            var brief = ResumeBrief.Build(new ResumeContext(7, new string('a', 900), "Budget", null, ""), 100);

            brief.Should().Contain("No plan had been written").And.NotContain(new string('a', 101));
        }
    }
}