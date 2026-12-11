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
using System.Globalization;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Helpers;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Helpers
{
    [Trait("Category", "Unit")]
    public sealed class DateHelperAuditTests
    {
        private static readonly DateTime endOfJanuary = new(2024, 1, 31, 23, 59, 59);

        private static readonly DateTime startOfFebruary = new(2024, 2, 1, 0, 0, 0);

        [Theory]
        [InlineData(DateHelper.DateInterval.Second, 1)]
        [InlineData(DateHelper.DateInterval.Minute, 0)]
        [InlineData(DateHelper.DateInterval.Hour, 0)]
        [InlineData(DateHelper.DateInterval.Day, 0)]
        [InlineData(DateHelper.DateInterval.DayOfYear, 0)]
        [InlineData(DateHelper.DateInterval.Month, 1)]
        [InlineData(DateHelper.DateInterval.Quarter, 0)]
        [InlineData(DateHelper.DateInterval.Year, 0)]
        public void ElapsedUnitsTruncateAndCalendarUnitsCountTheBoundariesCrossed(DateHelper.DateInterval interval,
            int expected)
        {
            DateHelper.DateDiff(interval, endOfJanuary, startOfFebruary).Should().Be(expected);
        }

        [Theory]
        [InlineData(DateHelper.DateInterval.Month)]
        [InlineData(DateHelper.DateInterval.Quarter)]
        [InlineData(DateHelper.DateInterval.Year)]
        public void CrossingTheTurnOfTheYearCountsOneCalendarUnit(DateHelper.DateInterval interval)
        {
            DateHelper.DateDiff(interval, new DateTime(2023, 12, 31, 23, 59, 59), new DateTime(2024, 1, 1)).Should()
                .Be(1);
        }

        [Theory]
        [InlineData(DateHelper.DateInterval.Day, -2)]
        [InlineData(DateHelper.DateInterval.Hour, -60)]
        [InlineData(DateHelper.DateInterval.Minute, -3600)]
        [InlineData(DateHelper.DateInterval.Second, -216000)]
        [InlineData(DateHelper.DateInterval.Weekday, 0)]
        [InlineData(DateHelper.DateInterval.Month, 0)]
        [InlineData(DateHelper.DateInterval.Year, 0)]
        public void ANegativeSpanTruncatesTowardZero(DateHelper.DateInterval interval, int expected)
        {
            DateHelper.DateDiff(interval, new DateTime(2024, 3, 10, 12, 0, 0), new DateTime(2024, 3, 8)).Should()
                .Be(expected);
        }

        [Theory]
        [InlineData(DateHelper.DateInterval.Day, 1461)]
        [InlineData(DateHelper.DateInterval.Month, 48)]
        [InlineData(DateHelper.DateInterval.Quarter, 16)]
        [InlineData(DateHelper.DateInterval.Year, 4)]
        [InlineData(DateHelper.DateInterval.Weekday, 208)]
        public void AFourYearSpanAcrossALeapDayIsMeasuredInEachUnit(DateHelper.DateInterval interval, int expected)
        {
            DateHelper.DateDiff(interval, new DateTime(2020, 2, 29), new DateTime(2024, 2, 29)).Should().Be(expected);
        }

        [Theory]
        [InlineData("en-US", 1, 0)]
        [InlineData("en-GB", 0, 1)]
        public void TheWeekBoundaryFollowsTheFirstDayOfTheWeekOfTheCurrentCulture(string culture,
            int saturdayToSunday, int sundayToMonday)
        {
            var previous = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);

                DateHelper.DateDiff(DateHelper.DateInterval.WeekOfYear, new DateTime(2024, 6, 15),
                    new DateTime(2024, 6, 16)).Should().Be(saturdayToSunday);
                DateHelper.DateDiff(DateHelper.DateInterval.WeekOfYear, new DateTime(2024, 6, 16),
                    new DateTime(2024, 6, 17)).Should().Be(sundayToMonday);
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [Fact]
        public void AnUndefinedIntervalIsZero()
        {
            DateHelper.DateDiff((DateHelper.DateInterval)99, endOfJanuary, startOfFebruary).Should().Be(0);
        }
    }
}
