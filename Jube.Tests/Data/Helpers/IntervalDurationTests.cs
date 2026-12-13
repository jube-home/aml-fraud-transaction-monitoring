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
using Jube.Data.Helpers;
using Xunit;

// ReSharper disable once CheckNamespace
namespace Jube.Test.DataHelpers
{
    [Trait("Category", "Unit")]
    public sealed class IntervalDurationTests
    {
        [Theory]
        [InlineData("s", 90, 1.5)]
        [InlineData("n", 45, 45d)]
        [InlineData("h", 2, 120d)]
        [InlineData("d", 3, 4320d)]
        [InlineData("m", 1, 43200d)]
        [InlineData("y", 1, 525600d)]
        [InlineData("x", 1, null)]
        [InlineData(null, 1, null)]
        [InlineData("d", null, null)]
        public void EveryLetterConvertsToMinutes(string? interval, int? value, double? minutes)
        {
            IntervalDuration.Minutes(interval!, value).Should().Be(minutes);
        }

        [Fact]
        public void AnAmountThatIsNotWholeInTheUnitOrDoesNotFitIsNull()
        {
            IntervalDuration.WholeHours("n", 90).Should().BeNull();
            IntervalDuration.WholeDays("h", 12).Should().BeNull();
            IntervalDuration.Days("h", 12).Should().Be(0.5);
            IntervalDuration.WholeMinutes("y", int.MaxValue).Should().BeNull();
            IntervalDuration.WholeMinutes("s", 90).Should().BeNull();
        }

        [Theory]
        [InlineData(4320, "d", 3)]
        [InlineData(120, "h", 2)]
        [InlineData(45, "n", 45)]
        [InlineData(1, "n", 1)]
        [InlineData(59, "n", 59)]
        [InlineData(60, "h", 1)]
        [InlineData(1440, "d", 1)]
        [InlineData(525600, "d", 365)]
        public void StoredMinutesBecomeTheLargestExactUnitAndComeBackTheSame(int minutes, string interval, int value)
        {
            var pair = IntervalDuration.FromMinutes(minutes);

            pair.Should().Be((interval, value));
            IntervalDuration.WholeMinutes(interval, value).Should().Be(minutes);
        }

        [Fact]
        public void StoredHoursAndDaysKeepTheirMeaning()
        {
            IntervalDuration.FromHours(48).Should().Be(("d", 2));
            IntervalDuration.FromHours(25).Should().Be(("h", 25));
            IntervalDuration.FromDays(30).Should().Be(("d", 30));
            IntervalDuration.FromFractionalDays(180).Should().Be(("d", 180));
            IntervalDuration.FromFractionalDays(0.5).Should().Be(("h", 12));
            IntervalDuration.FromFractionalDays(0.001).Should().Be(("h", 1));
        }

        [Fact]
        public void NothingStoredGivesNoPair()
        {
            IntervalDuration.FromMinutes(null).Should().BeNull();
            IntervalDuration.FromHours(null).Should().BeNull();
            IntervalDuration.FromDays(null).Should().BeNull();
            IntervalDuration.FromFractionalDays(null).Should().BeNull();
            IntervalDuration.FromFractionalDays(double.NaN).Should().BeNull();
        }

        [Fact]
        public void OnlyTheOfferedLettersAreAllowed()
        {
            IntervalDuration.Allowed("d", "h", "d").Should().BeTrue();
            IntervalDuration.Allowed("D", "h", "d").Should().BeFalse();
            IntervalDuration.Allowed(null!, "h", "d").Should().BeFalse();
        }
    }
}
