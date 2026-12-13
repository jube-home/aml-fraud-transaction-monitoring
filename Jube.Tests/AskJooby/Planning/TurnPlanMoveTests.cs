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

using System.Linq;
using FluentAssertions;
using Jube.AskJooby.Planning;
using Jube.AskJooby.Planning.Models;
using Xunit;

namespace Jube.Test.AskJooby.Planning
{
    [Trait("Category", "Unit")]
    public sealed class TurnPlanMoveTests
    {
        private static TurnPlan Plan(params PlanStepStatus[] statuses)
        {
            var plan = new TurnPlan();

            plan.Apply([.. statuses.Select((s, i) => new PlanStepState(i + 1, $"Step {i + 1}", null, null, "seen", s))],
                null, 2);

            return plan;
        }

        [Fact]
        public void MovingAStepFromAnAllowedStatusMakesANewRevisionWithOneChange()
        {
            var plan = Plan(PlanStepStatus.Pending, PlanStepStatus.Pending);

            var result = plan.Move(1, PlanStepStatus.InProgress, PlanStepStatus.Pending);

            result.Should().NotBeNull();
            result!.Snapshot.Revision.Should().Be(2);
            result.Snapshot.Steps[0].Status.Should().Be(PlanStepStatus.InProgress);
            result.Snapshot.Steps[1].Status.Should().Be(PlanStepStatus.Pending);
            result.Changes.Should().Equal(new PlanChange(1, PlanStepStatus.Pending, PlanStepStatus.InProgress));
            plan.Replans.Should().Be(0, "a status move is never a replan");
        }

        [Theory]
        [InlineData(PlanStepStatus.Done)]
        [InlineData(PlanStepStatus.Skipped)]
        [InlineData(PlanStepStatus.Blocked)]
        public void AStepThatIsSettledIsNotMovedBackToReturned(PlanStepStatus settled)
        {
            var plan = Plan(settled);

            plan.Move(1, PlanStepStatus.Returned, PlanStepStatus.InProgress, PlanStepStatus.Pending).Should().BeNull();
            plan.Current!.Steps[0].Status.Should().Be(settled);
        }

        [Fact]
        public void AMoveToTheStatusTheStepAlreadyHasOrOutsideThePlanDoesNothing()
        {
            var plan = Plan(PlanStepStatus.InProgress);

            plan.Move(1, PlanStepStatus.InProgress, PlanStepStatus.InProgress, PlanStepStatus.Pending).Should()
                .BeNull();
            plan.Move(2, PlanStepStatus.Returned, PlanStepStatus.InProgress).Should().BeNull();
            plan.Move(0, PlanStepStatus.Returned, PlanStepStatus.InProgress).Should().BeNull();
            new TurnPlan().Move(1, PlanStepStatus.Returned, PlanStepStatus.Pending).Should().BeNull();
        }

        [Fact]
        public void AReturnedStepIsTheCurrentOneUntilItIsCheckedButNeverCountsAsDone()
        {
            var plan = Plan(PlanStepStatus.Returned, PlanStepStatus.Pending);

            plan.Current!.Current!.Number.Should().Be(1);
            plan.Current.DoneCount.Should().Be(0);
            PlanText.Mark(PlanStepStatus.Returned).Should().Be("[~]");
            PlanText.StatusName(PlanStepStatus.Returned).Should().Be("returned");
            PlanText.TryParseStatus("returned", out var parsed).Should().BeTrue();
            parsed.Should().Be(PlanStepStatus.Returned);
        }
    }
}