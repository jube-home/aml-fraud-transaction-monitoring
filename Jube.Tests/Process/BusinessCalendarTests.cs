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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.Process;
using Jube.Service.Process.Calendar;
using Jube.Service.Process.Calendar.Models;
using Jube.Service.Process.Models;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class BusinessCalendarTests
    {
        private static readonly BusinessCalendar nineToFive = BusinessCalendar.Default;

        private static DateTime Utc(int year, int month, int day, int hour = 0, int minute = 0)
        {
            return new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Utc);
        }

        private static BusinessCalendar Weekdays(string zone, params DateOnly[] holidays)
        {
            return new BusinessCalendar(TimeZoneInfo.FindSystemTimeZoneById(zone),
                Enumerable.Range(1, 5).Select(d => new WorkingInterval((DayOfWeek)d, 540, 1020)), holidays);
        }

        [Fact]
        public void WorkInsideOneDayIsAddedDirectly()
        {
            nineToFive.AddWorkingTime(Utc(2026, 11, 16, 10), TimeSpan.FromHours(2)).Should().Be(Utc(2026, 11, 16, 12));
        }

        [Fact]
        public void WorkThatRunsPastClosingResumesAtTheNextOpening()
        {
            nineToFive.AddWorkingTime(Utc(2026, 11, 16, 16), TimeSpan.FromHours(2)).Should().Be(Utc(2026, 11, 17, 10));
        }

        [Fact]
        public void WorkEndingExactlyAtClosingEndsThereAndNotTheNextMorning()
        {
            nineToFive.AddWorkingTime(Utc(2026, 11, 16, 9), TimeSpan.FromHours(8)).Should().Be(Utc(2026, 11, 16, 17));
        }

        [Fact]
        public void AStartOutsideWorkingHoursWaitsForTheNextOpening()
        {
            nineToFive.AddWorkingTime(Utc(2026, 11, 14, 12), TimeSpan.FromHours(1)).Should().Be(Utc(2026, 11, 16, 10));
            nineToFive.AddWorkingTime(Utc(2026, 11, 16, 6), TimeSpan.FromHours(1)).Should().Be(Utc(2026, 11, 16, 10));
            nineToFive.AddWorkingTime(Utc(2026, 11, 16, 20), TimeSpan.FromHours(1)).Should().Be(Utc(2026, 11, 17, 10));
        }

        [Fact]
        public void AWeekendIsSkippedAndAWorkingDayIsEightHours()
        {
            nineToFive.AddWorkingTime(Utc(2026, 11, 13, 16), TimeSpan.FromHours(8)).Should().Be(Utc(2026, 11, 16, 16));
            nineToFive.AddWorkingTime(Utc(2026, 11, 16, 9), TimeSpan.FromHours(16)).Should().Be(Utc(2026, 11, 17, 17));
        }

        [Fact]
        public void AHolidayIsSkippedLikeAWeekend()
        {
            var calendar = new BusinessCalendar(TimeZoneInfo.Utc, nineToFive.Intervals, [new DateOnly(2026, 11, 16)]);

            calendar.AddWorkingTime(Utc(2026, 11, 13, 16), TimeSpan.FromHours(2)).Should().Be(Utc(2026, 11, 17, 10));
        }

        [Fact]
        public void SeveralPeriodsInADayLeaveTheBreakOut()
        {
            var calendar = new BusinessCalendar(TimeZoneInfo.Utc,
            [
                new WorkingInterval(DayOfWeek.Monday, 540, 720),
                new WorkingInterval(DayOfWeek.Monday, 780, 1020)
            ]);

            calendar.AddWorkingTime(Utc(2026, 11, 16, 11), TimeSpan.FromHours(2)).Should().Be(Utc(2026, 11, 16, 14));
            calendar.AddWorkingTime(Utc(2026, 11, 16, 16), TimeSpan.FromHours(2)).Should().Be(Utc(2026, 11, 23, 10));
        }

        [Fact]
        public void WorkingHoursAreReadInTheTimeZoneOfTheCalendar()
        {
            var newYork = Weekdays("America/New_York");

            newYork.AddWorkingTime(Utc(2026, 1, 5, 13), TimeSpan.FromHours(1)).Should().Be(Utc(2026, 1, 5, 15));
            newYork.AddWorkingTime(Utc(2026, 7, 6, 12), TimeSpan.FromHours(1)).Should().Be(Utc(2026, 7, 6, 14));
        }

        [Fact]
        public void TheClocksGoingForwardMovesTheOpeningInUniversalTimeButNotInLocalTime()
        {
            var london = Weekdays("Europe/London");

            london.AddWorkingTime(Utc(2026, 3, 27, 16, 30), TimeSpan.FromHours(1)).Should().Be(Utc(2026, 3, 30, 8, 30));
            london.AddWorkingTime(Utc(2026, 3, 27, 9), TimeSpan.FromHours(8)).Should().Be(Utc(2026, 3, 27, 17));
        }

        [Fact]
        public void TheClocksGoingBackMovesTheOpeningInUniversalTimeButNotInLocalTime()
        {
            var london = Weekdays("Europe/London");

            london.AddWorkingTime(Utc(2026, 10, 23, 15, 30), TimeSpan.FromHours(1)).Should()
                .Be(Utc(2026, 10, 26, 9, 30));
        }

        [Fact]
        public void APeriodThatBeginsInsideASpringForwardGapOpensAfterTheGap()
        {
            var calendar = new BusinessCalendar(TimeZoneInfo.FindSystemTimeZoneById("Europe/London"),
                [new WorkingInterval(DayOfWeek.Sunday, 90, 240)]);

            calendar.AddWorkingTime(Utc(2026, 3, 29), TimeSpan.FromHours(1)).Should().Be(Utc(2026, 3, 29, 2, 30));
        }

        [Fact]
        public void NoDurationReturnsTheStartAndANegativeOneIsRefused()
        {
            nineToFive.AddWorkingTime(Utc(2026, 11, 14, 12), TimeSpan.Zero).Should().Be(Utc(2026, 11, 14, 12));

            var negative = () => nineToFive.AddWorkingTime(Utc(2026, 11, 14, 12), TimeSpan.FromMinutes(-1));

            negative.Should().Throw<ArgumentOutOfRangeException>();
        }

        [Fact]
        public void ACalendarWithNoWorkingTimeOrADurationBeyondTenYearsIsRefusedNotLoopedOn()
        {
            var empty = new BusinessCalendar(TimeZoneInfo.Utc, []);

            var none = () => empty.AddWorkingTime(Utc(2026, 11, 16), TimeSpan.FromHours(1));
            var longRequest = () => nineToFive.AddWorkingTime(Utc(2026, 11, 16), TimeSpan.FromDays(5000));

            none.Should().Throw<InvalidOperationException>();
            longRequest.Should().Throw<InvalidOperationException>();
            empty.HasWorkingTime.Should().BeFalse();
        }

        [Fact]
        public void IsWorkingFollowsTheDaysTheHolidaysAndTheZone()
        {
            var london = Weekdays("Europe/London", new DateOnly(2026, 7, 6));

            london.IsWorking(Utc(2026, 7, 7, 8)).Should().BeTrue("09:00 BST is 08:00 UTC");
            london.IsWorking(Utc(2026, 7, 7, 7, 59)).Should().BeFalse();
            london.IsWorking(Utc(2026, 7, 7, 16)).Should().BeFalse("17:00 BST is 16:00 UTC and the end is exclusive");
            london.IsWorking(Utc(2026, 7, 6, 12)).Should().BeFalse("a holiday");
            london.IsWorking(Utc(2026, 7, 11, 12)).Should().BeFalse("a Saturday");
        }

        [Fact]
        public async Task TheDueCalculatorUsesWorkingTimeOnlyWhenTheStepAsksForItAsync()
        {
            var loads = 0;

            var calculator = new ProcessDueCalculator(() =>
            {
                loads++;

                return Task.FromResult(nineToFive);
            });

            var created = Utc(2026, 11, 13, 16);

            var wall = new TaskPolicy(false, TimeSpan.FromHours(2), null, []);
            var working = new TaskPolicy(false, null, null, [], null, TimeSpan.FromHours(2));
            var neither = new TaskPolicy(false, null, null, []);

            (await calculator.DueAsync(wall, created)).Should().Be(Utc(2026, 11, 13, 18));
            loads.Should().Be(0, "a wall clock due time never needs the calendar");

            (await calculator.DueAsync(working, created)).Should().Be(Utc(2026, 11, 16, 10));
            (await calculator.DueAsync(working, created.AddHours(1))).Should().Be(Utc(2026, 11, 16, 11));
            loads.Should().Be(1, "the calendar is read once per calculator");

            (await calculator.DueAsync(neither, created)).Should().BeNull();
            (await calculator.DueAsync(null, created)).Should().BeNull();
            (await calculator.DueAsync(working, null)).Should().BeNull();
        }

        [Fact]
        public void ADiagramDeclaresWorkingHoursAndTheParserReadsThemBesideTheWallClockOne()
        {
            const string xml = "<bpmn:process xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\" "
                               + "xmlns:camunda=\"http://camunda.org/schema/1.0/bpmn\" id=\"p\">"
                               + "<bpmn:userTask id=\"a\"><bpmn:extensionElements><camunda:properties>"
                               + "<camunda:property name=\"jube.dueBusiness\" value=\"PT8H\"/>"
                               + "</camunda:properties></bpmn:extensionElements></bpmn:userTask>"
                               + "<bpmn:userTask id=\"b\"><bpmn:extensionElements><camunda:properties>"
                               + "<camunda:property name=\"jube.due\" value=\"PT1H\"/>"
                               + "</camunda:properties></bpmn:extensionElements></bpmn:userTask>"
                               + "<bpmn:userTask id=\"c\"><bpmn:extensionElements><camunda:properties>"
                               + "<camunda:property name=\"jube.dueBusiness\" value=\"soon\"/>"
                               + "</camunda:properties></bpmn:extensionElements></bpmn:userTask></bpmn:process>";

            var policies = ProcessTaskPolicies.Parse(xml);

            policies["a"].DueBusiness.Should().Be(TimeSpan.FromHours(8));
            policies["a"].Due.Should().BeNull();
            policies["b"].Due.Should().Be(TimeSpan.FromHours(1));
            policies["b"].DueBusiness.Should().BeNull();
            policies.Should().NotContainKey("c");
        }

        [Fact]
        public void ParsedTimesOfDayAreStrictlyHoursAndMinutes()
        {
            var cases = new Dictionary<string, int?>
            {
                ["09:00"] = 540,
                ["00:00"] = 0,
                ["23:59"] = 1439,
                ["24:00"] = 1440,
                ["9:00"] = null,
                ["09:60"] = null,
                ["24:01"] = null,
                ["25:00"] = null,
                ["ab:cd"] = null,
                [""] = null
            };

            foreach (var (text, expected) in cases)
            {
                Jube.Service.Repository.WorkingCalendar.WorkingCalendarService.TryParseTime(text, out var minute)
                    .Should().Be(expected is not null, text);

                if (expected is not null)
                {
                    minute.Should().Be(expected.Value, text);
                }
            }
        }
    }
}