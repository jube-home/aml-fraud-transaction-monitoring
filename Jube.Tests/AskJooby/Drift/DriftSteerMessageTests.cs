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

using System.Collections.Generic;
using FluentAssertions;
using Jube.AskJooby.Drift;
using Jube.AskJooby.Planning.Models;
using Xunit;

namespace Jube.Test.AskJooby.Drift
{
    [Trait("Category", "AskJooby")]
    public sealed class DriftSteerMessageTests
    {
        private static PlanSnapshot Plan()
        {
            return new PlanSnapshot(1,
                [
                    new PlanStepState(1, "Count the rows", null, null, "A count returns", PlanStepStatus.Done),
                    new PlanStepState(2, "Name the largest model", null, null, "A name returns",
                        PlanStepStatus.InProgress)
                ], null);
        }

        [Fact]
        public void TheSteerNamesTheAskAndTheCurrentStepAndOffersTheThreeWaysBack()
        {
            var text = DriftSteerMessage.Build("How many rows are there?", Plan());

            text.Should().Contain("You have moved away from the request: How many rows are there?")
                .And.Contain("You are on step 2: Name the largest model")
                .And.Contain("finish that step").And.Contain("update the plan with a reason")
                .And.Contain("answer now with what you have");
        }

        [Fact]
        public void WithNoPlanTheSteerAsksForOneOrAnAnswer()
        {
            DriftSteerMessage.Build("Ask", null).Should().Contain("WritePlan").And.Contain("answer now");
        }

        [Fact]
        public void ALongAskIsCutInTheSteer()
        {
            var text = DriftSteerMessage.Build(new string('x', 2000), Plan());

            text.Length.Should().BeLessThan(1000);
        }
    }
}
