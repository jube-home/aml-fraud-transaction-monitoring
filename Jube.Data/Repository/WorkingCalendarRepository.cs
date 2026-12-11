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
using Jube.Data.Context;
using Jube.Data.Extensions;
using Jube.Data.Helpers;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Data.Seeding;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;

namespace Jube.Data.Repository
{
    public class WorkingCalendarRepository(DbContext dbContext, int tenantRegistryId, string userName)
    {
        public async Task<WorkingCalendarRows> GetAsync(CancellationToken token = default)
        {
            var calendar = await dbContext.WorkingCalendar
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .FirstOrDefaultAsync(token).ConfigureAwait(false);

            if (calendar is null)
            {
                return null;
            }

            var days = await new WorkingCalendarDayRepository(dbContext, userName)
                .GetByWorkingCalendarIdOrderByDayOfWeekIdAsync(calendar.Id, token).ConfigureAwait(false);

            var holidays = await new WorkingCalendarHolidayRepository(dbContext, userName)
                .GetByWorkingCalendarIdOrderByHolidayDateAsync(calendar.Id, token).ConfigureAwait(false);

            return new WorkingCalendarRows(calendar, days, holidays);
        }

        public async Task<WorkingCalendarRows> ReplaceAsync(string timeZoneId,
            IReadOnlyList<(short DayOfWeekId, short StartMinute, short EndMinute)> days,
            IReadOnlyList<(DateTime Date, string Name)> holidays, CancellationToken token = default)
        {
            await dbContext.InTransactionAsync(async () =>
            {
                var calendar = await dbContext.WorkingCalendar
                    .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                    .FirstOrDefaultAsync(token).ConfigureAwait(false);

                int id;

                if (calendar is null)
                {
                    id = await dbContext.InsertWithInt32IdentityAsync(new WorkingCalendar
                    {
                        Guid = Guid.NewGuid(),
                        TenantRegistryId = tenantRegistryId,
                        TimeZoneId = timeZoneId,
                        CreatedUser = userName,
                        CreatedDate = DateTime.UtcNow,
                        UpdatedUser = userName,
                        UpdatedDate = DateTime.UtcNow
                    }, token: token).ConfigureAwait(false);
                }
                else
                {
                    id = calendar.Id;

                    await dbContext.WorkingCalendar.Where(w => w.Id == id)
                        .Set(s => s.TimeZoneId, timeZoneId)
                        .Set(s => s.UpdatedUser, userName)
                        .Set(s => s.UpdatedDate, DateTime.UtcNow)
                        .UpdateAsync(token).ConfigureAwait(false);
                }

                var dayRepository = new WorkingCalendarDayRepository(dbContext, userName);
                var holidayRepository = new WorkingCalendarHolidayRepository(dbContext, userName);

                await dayRepository.DeleteByWorkingCalendarIdsAsync([id], null, token).ConfigureAwait(false);
                await holidayRepository.DeleteByWorkingCalendarIdsAsync([id], null, token).ConfigureAwait(false);

                foreach (var day in days)
                {
                    await dayRepository.InsertAsync(new WorkingCalendarDay
                    {
                        WorkingCalendarId = id,
                        DayOfWeekId = day.DayOfWeekId,
                        StartMinute = day.StartMinute,
                        EndMinute = day.EndMinute
                    }, token).ConfigureAwait(false);
                }

                foreach (var holiday in holidays)
                {
                    await holidayRepository.InsertAsync(new WorkingCalendarHoliday
                    {
                        WorkingCalendarId = id,
                        HolidayDate = holiday.Date.Date,
                        Name = holiday.Name
                    }, token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);

            return await GetAsync(token).ConfigureAwait(false);
        }

        public async Task DeleteAllAsync(int importId, CancellationToken token = default)
        {
            var existing = await dbContext.WorkingCalendar
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .Select(s => s.Id).ToListAsync(token).ConfigureAwait(false);

            await new WorkingCalendarDayRepository(dbContext, userName)
                .DeleteByWorkingCalendarIdsAsync(existing, importId, token).ConfigureAwait(false);

            await new WorkingCalendarHolidayRepository(dbContext, userName)
                .DeleteByWorkingCalendarIdsAsync(existing, importId, token).ConfigureAwait(false);

            await dbContext.WorkingCalendar.Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .Set(s => s.Deleted, (byte)1)
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .Set(s => s.ImportId, importId)
                .UpdateAsync(token).ConfigureAwait(false);
        }

        public async Task<WorkingCalendar> InsertAsync(WorkingCalendar model, CancellationToken token = default)
        {
            model.TenantRegistryId = tenantRegistryId;
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;
            model.UpdatedUser = userName;
            model.UpdatedDate = model.CreatedDate;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<DefaultProvisionOutcome> InsertDefaultsAsync(string namesJson, int generation,
            CancellationToken token = default)
        {
            return CopyDefaultsAsync(
                "SELECT pg_temp.default_working_calendar_provision(@tenant, @user, @names::jsonb, @generation)::text",
                namesJson, generation, token);
        }

        public Task<DefaultProvisionOutcome> ResetDefaultsAsync(string namesJson, int generation,
            CancellationToken token = default)
        {
            return CopyDefaultsAsync(
                "SELECT pg_temp.default_working_calendar_reset(@tenant, @user, @names::jsonb, @generation)::text",
                namesJson, generation, token);
        }

        private Task<DefaultProvisionOutcome> CopyDefaultsAsync(string statement, string namesJson,
            int generation, CancellationToken token)
        {
            return DefaultProvisionCopy.CopyAsync(dbContext, DefaultProvisionSql.WorkingCalendar, statement, token,
                new DataParameter("tenant", tenantRegistryId, DataType.Int32),
                new DataParameter("user", userName, DataType.NVarChar),
                new DataParameter("names", namesJson, DataType.NVarChar),
                new DataParameter("generation", generation, DataType.Int32));
        }
    }
}
