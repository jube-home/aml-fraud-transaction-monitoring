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
    public sealed class ReplayAbstractionCoverageTests
    {
        private static readonly DateTime windowStart = new(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void AWindowIsCoveredWhenTheFetchWasNotAtItsLimit()
        {
            ReplayAbstractionCoverage.WindowIsCovered(true, null, 3, 100, windowStart.AddHours(5), windowStart)
                .Should().BeTrue();
            ReplayAbstractionCoverage.WindowIsCovered(true, null, 0, 100, null, windowStart).Should().BeTrue();
        }

        [Fact]
        public void AWindowIsCoveredWhenTheFetchAtItsLimitReachesBackToTheStartOfTheWindow()
        {
            ReplayAbstractionCoverage.WindowIsCovered(true, null, 100, 100, windowStart.AddHours(-1), windowStart)
                .Should().BeTrue();
        }

        [Fact]
        public void AWindowIsNotCoveredWhenTheFetchAtItsLimitStartsAfterTheStartOfTheWindow()
        {
            ReplayAbstractionCoverage.WindowIsCovered(true, null, 100, 100, windowStart.AddHours(1), windowStart)
                .Should().BeFalse();
            ReplayAbstractionCoverage.WindowIsCovered(true, null, 100, 100, null, windowStart).Should().BeFalse();
        }

        [Fact]
        public void AWindowIsNotCoveredWhenTheCacheNoLongerHoldsTheTransactionItself()
        {
            ReplayAbstractionCoverage.WindowIsCovered(false, null, 3, 100, windowStart.AddHours(5), windowStart)
                .Should().BeFalse();
        }

        [Fact]
        public void AWindowIsNotCoveredWhenItStartsBeforeTheRetentionHorizonOfTheCache()
        {
            ReplayAbstractionCoverage.WindowIsCovered(true, windowStart.AddDays(1), 3, 100, windowStart.AddHours(5),
                windowStart).Should().BeFalse();
            ReplayAbstractionCoverage.WindowIsCovered(true, windowStart.AddDays(-1), 3, 100,
                windowStart.AddHours(5), windowStart).Should().BeTrue();
        }

        [Fact]
        public void ARuleIsCoveredOnlyWhenItsGroupingKeyWasAssessedAsCovered()
        {
            var coverage = new ReplayAbstractionCoverage();
            coverage.RecordHolds("AccountId", true);

            coverage.Assess(1, "AccountId", 2, 100, windowStart.AddHours(1), windowStart);
            coverage.Assess(2, "Other", 2, 100, windowStart.AddHours(1), windowStart);

            coverage.Covers(1).Should().BeTrue();
            coverage.Covers(2).Should().BeFalse();
            coverage.Covers(3).Should().BeFalse();
        }
    }
}
