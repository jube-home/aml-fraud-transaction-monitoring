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
using Jube.AskJooby.Drift;
using Xunit;

namespace Jube.Test.AskJooby.Drift
{
    [Trait("Category", "AskJooby")]
    public sealed class EvidenceNoveltyTests
    {
        [Fact]
        public void AResultSeenForTheFirstTimeIsNewAndResetsTheStreak()
        {
            var novelty = new EvidenceNovelty();

            novelty.Record(false, "alpha", false).Should().BeTrue();

            novelty.Novel.Should().Be(1);
            novelty.Streak.Should().Be(0);
            novelty.Outcomes.Should().Be(1);
        }

        [Fact]
        public void ARepeatedResultIsNotNewEvenWhenItsWhitespaceAndCaseDiffer()
        {
            var novelty = new EvidenceNovelty();

            novelty.Record(false, "Two  rows  returned", false);

            novelty.Record(false, "two rows\nreturned", false).Should().BeFalse();
            novelty.Streak.Should().Be(1);
        }

        [Fact]
        public void AFailureIsNeverNew()
        {
            var novelty = new EvidenceNovelty();

            novelty.Record(false, null, true).Should().BeFalse();
            novelty.Record(false, "some error text", true).Should().BeFalse();

            novelty.Streak.Should().Be(2);
        }

        [Fact]
        public void ANothingNewSearchIsNotNew()
        {
            var novelty = new EvidenceNovelty();

            novelty.Record(false, "Nothing new -- every Bite that came back is one you already have.", false)
                .Should().BeFalse();
        }

        [Fact]
        public void AReportFromAnOffPlanSpecialistIsNotNewButTheNextOnPlanReportIs()
        {
            var novelty = new EvidenceNovelty();

            novelty.NoteOffPlanSpawn();

            novelty.Record(true, "report one", false).Should().BeFalse();
            novelty.Record(true, "report two", false).Should().BeTrue();
        }

        [Fact]
        public void AnEmptyResultIsNotNew()
        {
            new EvidenceNovelty().Record(false, "  ", false).Should().BeFalse();
        }

        [Fact]
        public void TheStreakCountsOnlyTheCallsSinceTheLastNewResult()
        {
            var novelty = new EvidenceNovelty();

            novelty.Record(false, "a", false);
            novelty.Record(false, "a", false);
            novelty.Record(false, "a", false);
            novelty.Record(false, "b", false);
            novelty.Record(false, "b", false);

            novelty.Streak.Should().Be(1);
            novelty.Outcomes.Should().Be(5);
            novelty.Novel.Should().Be(2);
        }
    }
}
