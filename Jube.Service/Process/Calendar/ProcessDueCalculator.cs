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
using Jube.Service.Process.Models;

namespace Jube.Service.Process.Calendar
{
    public sealed class ProcessDueCalculator(Func<Task<BusinessCalendar>> load)
    {
        private BusinessCalendar? calendar;

        public static ProcessDueCalculator For(DbContext dbContext, int tenantRegistryId, CancellationToken token)
        {
            return new ProcessDueCalculator(() => WorkingCalendarLoader.LoadAsync(dbContext, tenantRegistryId, token));
        }

        public async Task<DateTime?> DueAsync(TaskPolicy? policy, DateTime? createdUtc)
        {
            if (policy is null || createdUtc is null)
            {
                return null;
            }

            var created = DateTime.SpecifyKind(createdUtc.Value, DateTimeKind.Utc);

            if (policy.DueBusiness is { } working)
            {
                calendar ??= await load().ConfigureAwait(false);

                return calendar.AddWorkingTime(created, working);
            }

            return policy.Due is { } period ? created + period : null;
        }
    }
}
