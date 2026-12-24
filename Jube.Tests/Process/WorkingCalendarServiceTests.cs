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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Dto.Repository.WorkingCalendar;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Process.Calendar;
using Jube.Service.Reactivity;
using Jube.Service.Repository.WorkingCalendar;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class WorkingCalendarServiceTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        public override async Task DisposeAsync()
        {
            await using (var dbContext = Fixture.GetDbContext())
            {
                var calendars = await dbContext.WorkingCalendar.Where(w => tenantIds.Contains(w.TenantRegistryId))
                    .Select(s => s.Id).ToListAsync();

                await dbContext.WorkingCalendarDay.Where(w => calendars.Contains(w.WorkingCalendarId)).DeleteAsync();
                await dbContext.WorkingCalendarHoliday.Where(w => calendars.Contains(w.WorkingCalendarId))
                    .DeleteAsync();
                await dbContext.WorkingCalendar.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            }

            await base.DisposeAsync();
        }

        private async Task<(int Tenant, string Administrator, string Other)> TenantAsync()
        {
            await using var dbContext = Fixture.GetDbContext();

            var tenant = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}Cal{Guid.NewGuid():N}"[..40],
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Landlord = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            tenantIds.Add(tenant);

            var administrator = await SeedUserAsync(tenant, null, 85);
            var other = await SeedUserAsync(tenant, null, 82);

            return (tenant, administrator.User, other.User);
        }

        private Task<WorkingCalendarService> ServiceAsync(string user)
        {
            return WorkingCalendarService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus());
        }

        private static WorkingCalendarDto London()
        {
            return new WorkingCalendarDto
            {
                TimeZoneId = "Europe/London",
                Days =
                [
                    new WorkingCalendarDayDto { DayOfWeek = 1, Start = "08:30", End = "12:30" },
                    new WorkingCalendarDayDto { DayOfWeek = 1, Start = "13:30", End = "17:30" },
                    new WorkingCalendarDayDto { DayOfWeek = 2, Start = "08:30", End = "24:00" }
                ],
                Holidays =
                [
                    new WorkingCalendarHolidayDto { Date = "2026-12-28", Name = "Boxing Day observed" },
                    new WorkingCalendarHolidayDto { Date = "2026-12-25", Name = "Christmas Day" }
                ]
            };
        }

        [Fact]
        public async Task ATenantThatHasNeverSavedACalendarSeesTheMondayToFridayNineToFiveUtcDefaultAsync()
        {
            var (_, administrator, _) = await TenantAsync();

            var calendar = await (await ServiceAsync(administrator)).GetAsync();

            calendar.IsDefault.Should().BeTrue();
            calendar.TimeZoneId.Should().Be("UTC");
            calendar.Holidays.Should().BeEmpty();
            calendar.Days?.Select(d => d.DayOfWeek).Should().Equal(1, 2, 3, 4, 5);
            (calendar.Days ?? []).Should().NotBeEmpty().And.OnlyContain(d => d.Start == "09:00" && d.End == "17:00");
        }

        [Fact]
        public async Task ASavedCalendarReadsBackAndTheLoaderBuildsTheSameWorkingTimeFromItAsync()
        {
            var (tenant, administrator, _) = await TenantAsync();

            var saved = await (await ServiceAsync(administrator)).ReplaceAsync(London());

            saved.IsDefault.Should().BeFalse();
            saved.TimeZoneId.Should().Be("Europe/London");
            saved.Days.Should().HaveCount(3);
            (saved.Holidays ?? []).Select(h => h.Date).Should().Equal("2026-12-25", "2026-12-28");
            ((await (await ServiceAsync(administrator)).GetAsync()).Days ?? []).Select(d => d.Start + d.End)
                .Should().Equal("08:3012:30", "13:3017:30", "08:3024:00");

            await using var dbContext = Fixture.GetDbContext();

            var calendar = await WorkingCalendarLoader.LoadAsync(dbContext, tenant);

            calendar.Zone.Id.Should().Be("Europe/London");
            calendar.AddWorkingTime(new DateTime(2026, 12, 21, 16, 0, 0, DateTimeKind.Utc), TimeSpan.FromHours(1))
                .Should().Be(new DateTime(2026, 12, 21, 17, 0, 0, DateTimeKind.Utc));
            calendar.AddWorkingTime(new DateTime(2026, 12, 22, 22, 0, 0, DateTimeKind.Utc), TimeSpan.FromHours(3))
                .Should().Be(new DateTime(2026, 12, 29, 9, 30, 0, DateTimeKind.Utc), "the Monday holiday is skipped");
        }

        [Fact]
        public async Task SavingAgainReplacesThePeriodsAndHolidaysRatherThanAddingToThemAsync()
        {
            var (_, administrator, _) = await TenantAsync();
            var service = await ServiceAsync(administrator);

            await service.ReplaceAsync(London());

            var second = await service.ReplaceAsync(new WorkingCalendarDto
            {
                TimeZoneId = "UTC",
                Days = [new WorkingCalendarDayDto { DayOfWeek = 3, Start = "10:00", End = "14:00" }]
            });

            second.Days.Should().ContainSingle().Which.DayOfWeek.Should().Be(3);
            second.Holidays.Should().BeEmpty();
            second.TimeZoneId.Should().Be("UTC");
        }

        [Fact]
        public async Task ACalendarThatCouldNeverMakeAnythingDueIsRefusedAsync()
        {
            var (_, administrator, _) = await TenantAsync();
            var service = await ServiceAsync(administrator);

            var cases = new List<WorkingCalendarDto>
            {
                new() { TimeZoneId = "Mars/Olympus", Days = London().Days },
                new() { TimeZoneId = "UTC", Days = [] },
                new()
                {
                    TimeZoneId = "UTC",
                    Days = [new WorkingCalendarDayDto { DayOfWeek = 7, Start = "09:00", End = "17:00" }]
                },
                new()
                {
                    TimeZoneId = "UTC",
                    Days = [new WorkingCalendarDayDto { DayOfWeek = 1, Start = "17:00", End = "09:00" }]
                },
                new()
                {
                    TimeZoneId = "UTC",
                    Days = [new WorkingCalendarDayDto { DayOfWeek = 1, Start = "9am", End = "5pm" }]
                },
                new()
                {
                    TimeZoneId = "UTC",
                    Days =
                    [
                        new WorkingCalendarDayDto { DayOfWeek = 1, Start = "09:00", End = "13:00" },
                        new WorkingCalendarDayDto { DayOfWeek = 1, Start = "12:00", End = "17:00" }
                    ]
                },
                new()
                {
                    TimeZoneId = "UTC",
                    Days = London().Days,
                    Holidays =
                    [
                        new WorkingCalendarHolidayDto { Date = "2026-12-25", Name = "A" },
                        new WorkingCalendarHolidayDto { Date = "2026-12-25", Name = "B" }
                    ]
                },
                new()
                {
                    TimeZoneId = "UTC",
                    Days = London().Days,
                    Holidays = [new WorkingCalendarHolidayDto { Date = "25/12/2026", Name = "A" }]
                },
                new()
                {
                    TimeZoneId = "UTC",
                    Days = London().Days,
                    Holidays = [new WorkingCalendarHolidayDto { Date = "2026-12-25", Name = " " }]
                }
            };

            // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
            foreach (var request in cases)
            {
                var attempt = () => service.ReplaceAsync(request);

                await attempt.Should().ThrowAsync<DtoValidationException>();
            }

            (await service.GetAsync()).IsDefault.Should().BeTrue("nothing was saved by any refused request");
        }

        [Fact]
        public async Task OnlyAPersonWhoAdministersProcessesMayReadOrChangeTheCalendarAsync()
        {
            var (_, _, other) = await TenantAsync();
            var service = await ServiceAsync(other);

            var read = () => service.GetAsync(CancellationToken.None);
            var write = () => service.ReplaceAsync(London());

            await read.Should().ThrowAsync<ForbiddenException>();
            await write.Should().ThrowAsync<ForbiddenException>();
        }

        [Fact]
        public async Task ACalendarIsPrivateToItsTenantAsync()
        {
            var (_, first, _) = await TenantAsync();
            var (_, second, _) = await TenantAsync();

            await (await ServiceAsync(first)).ReplaceAsync(London());

            (await (await ServiceAsync(second)).GetAsync()).IsDefault.Should().BeTrue();
        }

        [Fact]
        public async Task TheTenantsAlreadyOnTheServerWhenTheTablesWereCreatedWereSeededWithTheDefaultCalendarAsync()
        {
            await using var dbContext = Fixture.GetDbContext();

            var seeded = await dbContext.WorkingCalendar.Where(w => w.CreatedUser == null).ToListAsync();

            foreach (var calendar in seeded)
            {
                calendar.TimeZoneId.Should().Be("UTC");

                (await dbContext.WorkingCalendarDay.CountAsync(w => w.WorkingCalendarId == calendar.Id))
                    .Should().BeGreaterThan(0);
            }
        }

        [Fact]
        public async Task ATenantWithNoRowOrAnUnknownStoredZoneStillGetsAUsableCalendarAsync()
        {
            var (tenant, _, _) = await TenantAsync();

            await using var dbContext = Fixture.GetDbContext();

            (await WorkingCalendarLoader.LoadAsync(dbContext, tenant)).Zone.Should().Be(TimeZoneInfo.Utc);

            var built = WorkingCalendarLoader.Build("Not/AZone", [], []);

            built.Zone.Should().Be(TimeZoneInfo.Utc);
            built.HasWorkingTime.Should().BeTrue();
        }
    }
}