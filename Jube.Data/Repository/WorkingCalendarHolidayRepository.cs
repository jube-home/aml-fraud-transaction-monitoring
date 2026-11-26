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
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class WorkingCalendarHolidayRepository(DbContext dbContext, string userName)
    {
        public Task<List<WorkingCalendarHoliday>> GetByWorkingCalendarIdOrderByHolidayDateAsync(int workingCalendarId,
            CancellationToken token = default)
        {
            return dbContext.WorkingCalendarHoliday
                .Where(w => w.WorkingCalendarId == workingCalendarId && w.Deleted == 0)
                .OrderBy(o => o.HolidayDate).ToListAsync(token);
        }

        public async Task<WorkingCalendarHoliday> InsertAsync(WorkingCalendarHoliday model,
            CancellationToken token = default)
        {
            await dbContext.InsertAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task<int> DeleteByWorkingCalendarIdsAsync(IReadOnlyCollection<int> workingCalendarIds, int? importId,
            CancellationToken token = default)
        {
            var query = dbContext.WorkingCalendarHoliday
                .Where(w => workingCalendarIds.Contains(w.WorkingCalendarId) && w.Deleted == 0)
                .Set(s => s.Deleted, (byte)1)
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName);

            return importId.HasValue
                ? query.Set(s => s.ImportId, importId).UpdateAsync(token)
                : query.UpdateAsync(token);
        }
    }
}
