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
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Async;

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

            var days = await dbContext.WorkingCalendarDay.Where(w => w.WorkingCalendarId == calendar.Id && w.Deleted == 0)
                .OrderBy(o => o.DayOfWeekId).ThenBy(o => o.StartMinute).ToListAsync(token).ConfigureAwait(false);

            var holidays = await dbContext.WorkingCalendarHoliday.Where(w => w.WorkingCalendarId == calendar.Id && w.Deleted == 0)
                .OrderBy(o => o.HolidayDate).ToListAsync(token).ConfigureAwait(false);

            return new WorkingCalendarRows(calendar, days, holidays);
        }

        public async Task<WorkingCalendarRows> ReplaceAsync(string timeZoneId,
            IReadOnlyList<(short DayOfWeekId, short StartMinute, short EndMinute)> days,
            IReadOnlyList<(DateTime Date, string Name)> holidays, CancellationToken token = default)
        {
            await AdvancedAnalyticsRunGuard.InTransactionAsync(dbContext, async () =>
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

                await dbContext.WorkingCalendarDay.Where(w => w.WorkingCalendarId == id && w.Deleted == 0)
                    .Set(s => s.Deleted, (byte)1)
                    .Set(s => s.DeletedDate, DateTime.UtcNow)
                    .Set(s => s.DeletedUser, userName)
                    .UpdateAsync(token).ConfigureAwait(false);

                await dbContext.WorkingCalendarHoliday.Where(w => w.WorkingCalendarId == id && w.Deleted == 0)
                    .Set(s => s.Deleted, (byte)1)
                    .Set(s => s.DeletedDate, DateTime.UtcNow)
                    .Set(s => s.DeletedUser, userName)
                    .UpdateAsync(token).ConfigureAwait(false);

                foreach (var day in days)
                {
                    await dbContext.InsertAsync(new WorkingCalendarDay
                    {
                        WorkingCalendarId = id,
                        DayOfWeekId = day.DayOfWeekId,
                        StartMinute = day.StartMinute,
                        EndMinute = day.EndMinute
                    }, token: token).ConfigureAwait(false);
                }

                foreach (var holiday in holidays)
                {
                    await dbContext.InsertAsync(new WorkingCalendarHoliday
                    {
                        WorkingCalendarId = id,
                        HolidayDate = holiday.Date.Date,
                        Name = holiday.Name
                    }, token: token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);

            return await GetAsync(token).ConfigureAwait(false);
        }

        public async Task DeleteAllAsync(int importId, CancellationToken token = default)
        {
            var existing = await dbContext.WorkingCalendar
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .Select(s => s.Id).ToListAsync(token).ConfigureAwait(false);

            await dbContext.WorkingCalendarDay.Where(w => existing.Contains(w.WorkingCalendarId) && w.Deleted == 0)
                .Set(s => s.Deleted, (byte)1)
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .Set(s => s.ImportId, importId)
                .UpdateAsync(token).ConfigureAwait(false);

            await dbContext.WorkingCalendarHoliday
                .Where(w => existing.Contains(w.WorkingCalendarId) && w.Deleted == 0)
                .Set(s => s.Deleted, (byte)1)
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .Set(s => s.ImportId, importId)
                .UpdateAsync(token).ConfigureAwait(false);

            await dbContext.WorkingCalendar.Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .Set(s => s.Deleted, (byte)1)
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .Set(s => s.ImportId, importId)
                .UpdateAsync(token).ConfigureAwait(false);
        }
    }
}
