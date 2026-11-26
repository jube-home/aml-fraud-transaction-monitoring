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
    public class ProcessTaskClaimRepository(DbContext dbContext, int tenantRegistryId)
    {
        public async Task RecordAsync(string engineTaskId, string user, CancellationToken token = default)
        {
            await ClearAsync(engineTaskId, token).ConfigureAwait(false);

            await dbContext.InsertAsync(new ProcessTaskClaim
            {
                TenantRegistryId = tenantRegistryId,
                EngineTaskId = engineTaskId,
                ClaimedUser = user,
                ClaimedDate = DateTime.UtcNow
            }, token: token).ConfigureAwait(false);
        }

        public Task ClearAsync(string engineTaskId, CancellationToken token = default)
        {
            return dbContext.ProcessTaskClaim
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.EngineTaskId == engineTaskId && w.Deleted == 0)
                .Set(s => s.Deleted, (byte)1)
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, "claim-release")
                .UpdateAsync(token);
        }

        public Task<ProcessTaskClaim> GetByEngineTaskIdAsync(string engineTaskId, CancellationToken token = default)
        {
            return dbContext.ProcessTaskClaim
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.EngineTaskId == engineTaskId && w.Deleted == 0)
                .FirstOrDefaultAsync(token);
        }

        public Task<List<ProcessTaskClaim>> ListHeldBeforeAsync(DateTime before, int limit,
            CancellationToken token = default)
        {
            return dbContext.ProcessTaskClaim
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0 && w.ClaimedDate < before)
                .OrderBy(o => o.ClaimedDate).Take(limit).ToListAsync(token);
        }
    }
}
