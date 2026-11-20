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
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Validation;
using Xunit;

namespace Jube.Test.AskJooby.Relevance
{
    [Trait("Category", "AskJooby")]
    public sealed class ReviserGovernanceTests
    {
        [Fact]
        public void TheGovernorCarriesTheValidationWallClockAndTheReviseIterationLimit()
        {
            var (governor, _) = ReviserGovernance.Create(45, 8, null, TimeProvider.System);

            governor.Options.RootWallClockSeconds.Should().Be(45);
            governor.Options.MaxModelCalls.Should().Be(8);
            governor.Options.MaxToolCalls.Should().Be(8 * ReviserGovernance.ToolCallsPerIteration);
        }

        [Fact]
        public void TheRevisionIsStoppedAtItsWallClock()
        {
            var clock = new ManualTimeProvider();
            var (governor, _) = ReviserGovernance.Create(30, 8, null, clock);

            governor.Assess().Level.Should().Be(TurnLevel.Normal);

            clock.Advance(TimeSpan.FromSeconds(31));

            var assessment = governor.Assess();

            assessment.Level.Should().Be(TurnLevel.Hard);
            assessment.Reason.Should().Be(TurnStopReason.WallClock);
        }

        [Fact]
        public void TheRevisionIsStoppedAtItsIterationLimit()
        {
            var (governor, _) = ReviserGovernance.Create(600, 3, null, TimeProvider.System);

            governor.RecordModelCall();
            governor.RecordModelCall();
            governor.Assess().Level.Should().NotBe(TurnLevel.Hard);

            governor.RecordModelCall();

            governor.Assess().Reason.Should().Be(TurnStopReason.IterationCap);
        }

        [Fact]
        public void TheRevisionGetsItsOwnLedgerSoTheTurnsPlanAndCountsAreNotShared()
        {
            var (_, first) = ReviserGovernance.Create(60, 8, null, TimeProvider.System);
            var (_, second) = ReviserGovernance.Create(60, 8, null, TimeProvider.System);

            first.RecordToolCall();

            first.ToolCalls.Should().Be(1);
            second.ToolCalls.Should().Be(0);
        }
    }
}
