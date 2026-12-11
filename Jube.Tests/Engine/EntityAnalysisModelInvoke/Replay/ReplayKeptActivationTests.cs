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
using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using Xunit;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke.Replay
{
    [Trait("Category", "Unit")]
    public sealed class ReplayKeptActivationTests
    {
        private static readonly DateTime archived = new(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime before = archived.AddDays(-1);
        private static readonly DateTime after = archived.AddDays(1);

        [Fact]
        public void NothingIsContributedWhenTheArchivedTransactionWasNotElevated()
        {
            ReplayKeptActivation.Contribution(0, true, before, archived, true, 5).Should()
                .Be(ReplayKeptContribution.None);
        }

        [Fact]
        public void ARuleUnchangedSinceItWasArchivedContributesItsOwnElevation()
        {
            ReplayKeptActivation.Contribution(6, true, before, archived, true, 6).Should()
                .Be(ReplayKeptContribution.Rule);
            ReplayKeptActivation.Contribution(6, true, before, archived, true, 2).Should()
                .Be(ReplayKeptContribution.Rule);
        }

        [Fact]
        public void ARuleUnchangedSinceItWasArchivedThatDoesNotElevateContributesNothing()
        {
            ReplayKeptActivation.Contribution(6, true, before, archived, false, 0).Should()
                .Be(ReplayKeptContribution.None);
        }

        [Fact]
        public void ARuleThatNowElevatesMoreThanWasRecordedFallsBackToTheArchivedElevation()
        {
            ReplayKeptActivation.Contribution(6, true, before, archived, true, 9).Should()
                .Be(ReplayKeptContribution.ArchivedFloor);
        }

        [Fact]
        public void ARuleChangedSinceDeletedOrWithNoKnownDatesFallsBackToTheArchivedElevation()
        {
            ReplayKeptActivation.Contribution(6, true, after, archived, true, 2).Should()
                .Be(ReplayKeptContribution.ArchivedFloor);
            ReplayKeptActivation.Contribution(6, false, before, archived, true, 2).Should()
                .Be(ReplayKeptContribution.ArchivedFloor);
            ReplayKeptActivation.Contribution(6, true, null, archived, true, 2).Should()
                .Be(ReplayKeptContribution.ArchivedFloor);
            ReplayKeptActivation.Contribution(6, true, before, null, true, 2).Should()
                .Be(ReplayKeptContribution.ArchivedFloor);
        }

        [Fact]
        public void TheElevationIsTheHighestOfTheKeptAndTheReevaluatedRules()
        {
            ReplayKeptActivation.Elevation(6,
                    [ReplayKeptContribution.Rule, ReplayKeptContribution.None], [3, 9], [4]).Should()
                .Be(4);
            ReplayKeptActivation.Elevation(6,
                    [ReplayKeptContribution.Rule], [3], [4, 1]).Should().Be(4);
            ReplayKeptActivation.Elevation(6,
                    [ReplayKeptContribution.ArchivedFloor], [0], [2]).Should().Be(6);
        }

        [Fact]
        public void AReplayNeverLowersTheRecordedElevationByOmission()
        {
            ReplayKeptActivation.Elevation(6,
                    [ReplayKeptContribution.ArchivedFloor, ReplayKeptContribution.Rule], [0, 2], []).Should()
                .Be(6);
        }

        [Fact]
        public void AFlaggedRuleThatNoLongerMatchesLowersTheElevationByItsOwnContributionOnly()
        {
            ReplayKeptActivation.Elevation(6, [ReplayKeptContribution.Rule], [2], []).Should().Be(2);
            ReplayKeptActivation.Elevation(6, [], [], []).Should().Be(0);
        }
    }
}
