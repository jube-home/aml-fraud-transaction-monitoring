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
using Digest = Jube.Engine.CaseDigest.CaseDigest;
using Xunit;

namespace Jube.Test.Audit.Features.Small
{
    [Trait("Category", "Unit")]
    public sealed class CaseDigestIsDueTests
    {
        private static readonly DateTime monday8 = new(2030, 1, 7, 8, 30, 0, DateTimeKind.Utc);

        [Fact]
        public void IsDueInTheConfiguredHourOnAConfiguredDayWhenNotRunToday()
        {
            Digest.IsDue(monday8, 8, "1,2,3", null).Should().BeTrue();
        }

        [Fact]
        public void IsNotDueOutsideTheConfiguredHour()
        {
            Digest.IsDue(monday8, 9, "1", null).Should().BeFalse();
        }

        [Fact]
        public void IsNotDueOnADayThatIsNotListed()
        {
            Digest.IsDue(monday8, 8, "2,3,4", null).Should().BeFalse();
        }

        [Fact]
        public void IsNotDueTwiceOnTheSameDateButIsDueAgainTheNextDay()
        {
            Digest.IsDue(monday8, 8, "1,2", monday8.AddHours(-1)).Should().BeFalse();
            Digest.IsDue(monday8.AddDays(1), 8, "1,2", monday8).Should().BeTrue();
        }

        [Fact]
        public void SundayIsDayZeroAndSaturdayIsDaySix()
        {
            var sunday = new DateTime(2030, 1, 6, 8, 0, 0, DateTimeKind.Utc);
            var saturday = new DateTime(2030, 1, 5, 8, 0, 0, DateTimeKind.Utc);

            Digest.IsDue(sunday, 8, "0", null).Should().BeTrue();
            Digest.IsDue(saturday, 8, "6", null).Should().BeTrue();
            Digest.IsDue(saturday, 8, "0", null).Should().BeFalse();
        }

        [Fact]
        public void WhitespaceEmptyEntriesAndGarbageInTheDayListAreTolerated()
        {
            Digest.IsDue(monday8, 8, " 1 , ,x,", null).Should().BeTrue();
            Digest.IsDue(monday8, 8, "", null).Should().BeFalse();
            Digest.IsDue(monday8, 8, "x,y", null).Should().BeFalse();
        }
    }
}
