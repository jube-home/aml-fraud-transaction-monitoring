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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Seeding;
using Jube.Test.DefaultTemplates.Provision.Support;
using Jube.Test.DefaultTemplates.Role;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.DefaultTemplates.WorkingCalendar
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultWorkingCalendarTests(DatabaseFixture fx)
    {
        private const string Provision =
            "SELECT pg_temp.default_working_calendar_provision(@tenant, @user, @names::jsonb, @generation)::text";

        private const string Reset =
            "SELECT pg_temp.default_working_calendar_reset(@tenant, @user, @names::jsonb, @generation)::text";

        private const string Preview = "SELECT pg_temp.default_working_calendar_preview(@tenant)::text";

        private async Task<(int Day, int Start, int End)[]> DaysAsync(int calendarId)
        {
            await using var dbContext = fx.GetDbContext();

            return
            [
                .. (await dbContext.GetTable<WorkingCalendarDay>()
                    .Where(w => w.WorkingCalendarId == calendarId && w.Deleted == 0)
                    .OrderBy(o => o.DayOfWeekId).ThenBy(o => o.StartMinute).ToListAsync())
                .Select(s => ((int)s.DayOfWeekId, (int)s.StartMinute, (int)s.EndMinute))
            ];
        }

        private async Task<Jube.Data.Poco.WorkingCalendar?> CalendarAsync(int tenantId)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.GetTable<Jube.Data.Poco.WorkingCalendar>()
                .FirstOrDefaultAsync(f => f.TenantRegistryId == tenantId && f.Deleted == 0);
        }

        private static readonly (int, int, int)[] standard =
            [(1, 540, 1020), (2, 540, 1020), (3, 540, 1020), (4, 540, 1020), (5, 540, 1020)];

        [Fact]
        public async Task TheStandardTemplateIsMondayToFridayNineToFiveInUtcAsync()
        {
            var rows = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                "SELECT \"Key\" || '|' || \"TimeZoneId\" FROM \"DefaultWorkingCalendar\" WHERE \"Deleted\" = 0");
            var days = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                "SELECT \"DayOfWeekId\" || ':' || \"StartMinute\" || ':' || \"EndMinute\" FROM \"DefaultWorkingCalendarDay\" WHERE \"Deleted\" = 0 ORDER BY 1");

            rows.Should().Equal("Standard|UTC");
            days.Should().Equal("1:540:1020", "2:540:1020", "3:540:1020", "4:540:1020", "5:540:1020");
        }

        [Fact]
        public async Task ProvisionCreatesTheCalendarWithItsMarkerAndDaysAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);

            var outcome = await tenant.CallAsync(DefaultProvisionSql.WorkingCalendar, Provision);

            outcome.GetProperty("copied").GetInt32().Should().Be(1);
            var calendar = (await CalendarAsync(tenant.TenantId))!;
            calendar.DefaultTemplateGuid.Should().NotBeNull();
            calendar.TimeZoneId.Should().Be("UTC");
            (await DaysAsync(calendar.Id)).Should().Equal(standard);
        }

        [Fact]
        public async Task ProvisionAdoptsAnExistingCalendarUnchangedAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            await using (var dbContext = fx.GetDbContext())
            {
                var id = await dbContext.InsertWithInt32IdentityAsync(new Jube.Data.Poco.WorkingCalendar
                {
                    Guid = Guid.NewGuid(), TenantRegistryId = tenant.TenantId, TimeZoneId = "Europe/London",
                    Deleted = 0, CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
                });
                await dbContext.InsertAsync(new WorkingCalendarDay
                {
                    WorkingCalendarId = id, DayOfWeekId = 6, StartMinute = 600, EndMinute = 700, Deleted = 0
                });
            }

            var outcome = await tenant.CallAsync(DefaultProvisionSql.WorkingCalendar, Provision);

            outcome.GetProperty("copied").GetInt32().Should().Be(0);
            var calendar = (await CalendarAsync(tenant.TenantId))!;
            calendar.TimeZoneId.Should().Be("Europe/London");
            calendar.DefaultTemplateGuid.Should().NotBeNull();
            (await DaysAsync(calendar.Id)).Should().Equal((6, 600, 700));
        }

        [Fact]
        public async Task ResetPutsTheWorkingHoursBackAndKeepsTheTimeZoneAndHolidaysAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            await tenant.CallAsync(DefaultProvisionSql.WorkingCalendar, Provision);
            var calendar = (await CalendarAsync(tenant.TenantId))!;

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.GetTable<Jube.Data.Poco.WorkingCalendar>().Where(w => w.Id == calendar.Id)
                    .Set(s => s.TimeZoneId, "Asia/Tokyo").UpdateAsync();
                await dbContext.GetTable<WorkingCalendarDay>().Where(w => w.WorkingCalendarId == calendar.Id)
                    .Set(s => s.Deleted, (byte)1).UpdateAsync();
                await dbContext.InsertAsync(new WorkingCalendarDay
                {
                    WorkingCalendarId = calendar.Id, DayOfWeekId = 0, StartMinute = 0, EndMinute = 60, Deleted = 0
                });
                await dbContext.InsertAsync(new WorkingCalendarHoliday
                {
                    WorkingCalendarId = calendar.Id, HolidayDate = new DateTime(2030, 12, 25), Name = "Mine",
                    Deleted = 0
                });
            }

            var outcome = await tenant.CallAsync(DefaultProvisionSql.WorkingCalendar, Reset, generation: 1);

            outcome.GetProperty("replaced").GetInt32().Should().Be(1);
            var after = (await CalendarAsync(tenant.TenantId))!;
            after.Id.Should().Be(calendar.Id);
            after.TimeZoneId.Should().Be("Asia/Tokyo");
            (await DaysAsync(calendar.Id)).Should().Equal(standard);
            await using var check = fx.GetDbContext();
            (await check.GetTable<WorkingCalendarHoliday>()
                    .CountAsync(c => c.WorkingCalendarId == calendar.Id && c.Deleted == 0))
                .Should().Be(1);
        }

        [Fact]
        public async Task ResetRecreatesAMissingCalendarAndPreviewCountsItAsMissingAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);

            var preview = await tenant.CallAsync(DefaultProvisionSql.WorkingCalendar, Preview);
            preview.GetProperty("missing").GetInt32().Should().Be(1);

            var outcome = await tenant.CallAsync(DefaultProvisionSql.WorkingCalendar, Reset, generation: 1);

            outcome.GetProperty("copied").GetInt32().Should().Be(1);
            var after = await tenant.CallAsync(DefaultProvisionSql.WorkingCalendar, Preview);
            after.GetProperty("pristine").GetInt32().Should().Be(1);
        }

        [Fact]
        public async Task ProvisionForOneTenantNeverTouchesAnotherTenantsCalendarAsync()
        {
            var tenant = await DefaultRoleScratchTenant.CreateAsync(fx);
            var other = await DefaultRoleScratchTenant.CreateAsync(fx);

            await tenant.CallAsync(DefaultProvisionSql.WorkingCalendar, Provision);

            (await CalendarAsync(other.TenantId)).Should().BeNull();
        }

        [Fact]
        public async Task EveryLiveTenantOfTheDatabaseHasAMarkedCalendarWhenItHasOneAsync()
        {
            var unmarked = await DefaultTemplateCatalogue.ListAsync<int>(fx.ConnectionString,
                "SELECT \"Id\" FROM \"WorkingCalendar\" WHERE \"Deleted\" = 0 AND \"TenantRegistryId\" IN (SELECT \"TenantRegistryId\" FROM \"DefaultProvision\" WHERE \"DefaultAreaId\" = 4 AND \"Deleted\" = 0) AND \"DefaultTemplateGuid\" IS NULL AND \"CreatedUser\" = 'Administrator'");

            unmarked.Should().BeEmpty();
        }
    }
}