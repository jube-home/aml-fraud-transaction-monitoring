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
using LinqToDB.Data;

namespace Jube.Data.Repository
{
    public class DefaultProvisionRepository(DbContext dbContext, int tenantRegistryId)
    {
        private const string InsertSql = """
                                         INSERT INTO "DefaultProvision" ("Guid", "TenantRegistryId", "DefaultAreaId", "ProvisionedDate", "ProvisionedUser",
                                             "Generation", "Version", "CreatedDate", "CreatedUser", "Deleted")
                                         VALUES (@guid, @tenant, @area, @now, @user, 0, 1, @now, @user, 0)
                                         ON CONFLICT ("TenantRegistryId", "DefaultAreaId") WHERE "Deleted" = 0 DO NOTHING
                                         """;

        public Task<DefaultProvision> GetByAreaAsync(short defaultAreaId, CancellationToken token = default)
        {
            return dbContext.DefaultProvision
                .FirstOrDefaultAsync(f => f.TenantRegistryId == tenantRegistryId
                                          && f.DefaultAreaId == defaultAreaId
                                          && f.Deleted == 0, token);
        }

        public Task<DefaultProvision> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.DefaultProvision
                .FirstOrDefaultAsync(f => f.TenantRegistryId == tenantRegistryId
                                          && f.Id == id
                                          && f.Deleted == 0, token);
        }

        public Task<List<DefaultProvision>> GetAsync(CancellationToken token = default)
        {
            return dbContext.DefaultProvision
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .OrderBy(o => o.DefaultAreaId)
                .ToListAsync(token);
        }

        public async Task<DefaultProvision> InsertAsync(short defaultAreaId, string userName,
            CancellationToken token = default)
        {
            var inserted = await dbContext.ExecuteAsync(InsertSql, token,
                new DataParameter("guid", Guid.NewGuid(), DataType.Guid),
                new DataParameter("tenant", tenantRegistryId, DataType.Int32),
                new DataParameter("area", defaultAreaId, DataType.Int16),
                new DataParameter("now", DateTime.UtcNow, DataType.DateTime),
                new DataParameter("user", userName, DataType.NVarChar)).ConfigureAwait(false);

            return inserted == 0 ? null : await GetByAreaAsync(defaultAreaId, token).ConfigureAwait(false);
        }

        public async Task<DefaultProvision> MarkResetAsync(int id, int expectedGeneration, string userName,
            CancellationToken token = default)
        {
            var updated = await dbContext.DefaultProvision
                .Where(w => w.Id == id
                            && w.TenantRegistryId == tenantRegistryId
                            && w.Generation == expectedGeneration
                            && w.Deleted == 0)
                .Set(s => s.Generation, expectedGeneration + 1)
                .Set(s => s.Version, s => s.Version + 1)
                .Set(s => s.ResetDate, DateTime.UtcNow)
                .Set(s => s.ResetUser, userName)
                .UpdateAsync(token).ConfigureAwait(false);

            return updated == 0 ? null : await GetByIdAsync(id, token).ConfigureAwait(false);
        }
    }
}