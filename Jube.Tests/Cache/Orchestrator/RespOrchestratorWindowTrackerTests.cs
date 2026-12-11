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
using FluentAssertions;
using Jube.Cache.Orchestrator;
using Jube.Cache.Orchestrator.Models;
using Jube.Test.Cache.Orchestrator.Fakes;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    public sealed class RespOrchestratorWindowTrackerTests
    {
        private readonly FakeRespOrchestratorClock clock = new();

        [Fact]
        public void ConditionsLostForOneIterationRestartTheGrace()
        {
            var tracker = new RespOrchestratorWindowTracker(clock);
            var met = new RespPlannedAction { FailoverConditionsMet = true };

            tracker.Planned(met);
            clock.Advance(400);
            tracker.Current().FailoverConditionsMetFor.Should().Be(TimeSpan.FromMilliseconds(400));

            tracker.Planned(new RespPlannedAction());
            tracker.Planned(met);

            tracker.Current().FailoverConditionsMetFor.Should().Be(TimeSpan.Zero);
        }

        [Fact]
        public void TheUnreachableWindowAndLastOffsetFollowTheStatePrimary()
        {
            var tracker = new RespOrchestratorWindowTracker(clock);
            var state = RespOrchestratorScenario.State();

            tracker.Observe(RespOrchestratorScenario.Garnet(RespOrchestratorScenario.Primary(1, 700)), state);
            tracker.Observe(RespOrchestratorScenario.Garnet(RespOrchestratorScenario.Down(1)), state);
            clock.Advance(600);

            tracker.Current().PrimaryUnreachableFor.Should().Be(TimeSpan.FromMilliseconds(600));
            tracker.Current().LastPrimaryOffset.Should().Be(700);

            tracker.Observe(RespOrchestratorScenario.Garnet(RespOrchestratorScenario.Down(1)),
                RespOrchestratorScenario.State(2));

            tracker.Current().LastPrimaryOffset.Should().BeNull();
        }
    }
}
