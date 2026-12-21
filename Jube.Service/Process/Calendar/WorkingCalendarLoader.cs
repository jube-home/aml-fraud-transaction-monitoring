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

using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Service.Process.Calendar.Models;

namespace Jube.Service.Process.Calendar
{
    public static class WorkingCalendarLoader
    {
        public static async Task<BusinessCalendar> LoadAsync(
            DbContext dbContext, int tenantRegistryId, CancellationToken token = default)
        {
            var rows = await new WorkingCalendarRepository(dbContext, tenantRegistryId, "working-calendar-loader")
                .GetAsync(token).ConfigureAwait(false);

            return rows is null
                ? BusinessCalendar.Default
                : Build(rows.Calendar.TimeZoneId,
                    rows.Days.Select(d => new WorkingInterval((DayOfWeek)d.DayOfWeekId, d.StartMinute, d.EndMinute)),
                    rows.Holidays.Select(h => DateOnly.FromDateTime(h.HolidayDate)));
        }

        public static BusinessCalendar Build(
            string timeZoneId, IEnumerable<WorkingInterval> intervals, IEnumerable<DateOnly> holidays)
        {
            var list = intervals.ToList();

            return new BusinessCalendar(Zone(timeZoneId) ?? TimeZoneInfo.Utc,
                list.Count == 0 ? BusinessCalendar.Default.Intervals : list, holidays);
        }

        public static TimeZoneInfo? Zone(string? timeZoneId)
        {
            if (string.IsNullOrWhiteSpace(timeZoneId))
            {
                return null;
            }

            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId.Trim());
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                return null;
            }
        }
    }
}