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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class SanctionRescreenRunRepository(DbContext dbContext)
    {
        public async Task<int> GetMaxUpToImportIdCompletedOnlyAsync(CancellationToken token = default)
        {
            var max = await dbContext.SanctionRescreenRun.Where(w => w.EndDate != null)
                .MaxAsync(m => (int?)m.UpToImportId, token)
                .ConfigureAwait(false);

            return max ?? -1;
        }

        public async Task<SanctionRescreenRun> InsertAsync(SanctionRescreenRun model, CancellationToken token = default)
        {
            model.StartDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public async Task<SanctionRescreenRun> UpdateAsync(SanctionRescreenRun model, CancellationToken token = default)
        {
            model.EndDate = DateTime.UtcNow;

            await dbContext.SanctionRescreenRun.Where(w => w.Id == model.Id)
                .Set(s => s.EndDate, model.EndDate)
                .Set(s => s.ChecksScreened, model.ChecksScreened)
                .Set(s => s.NamesScreened, model.NamesScreened)
                .Set(s => s.EntriesConsidered, model.EntriesConsidered)
                .Set(s => s.Hits, model.Hits)
                .UpdateAsync(token).ConfigureAwait(false);

            return model;
        }
    }
}
