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
    public class AskJoobySettingVersionRepository(DbContext dbContext)
    {
        public Task<List<AskJoobySettingVersion>> GetByTenantRegistryIdKeyOrderByVersionDescAsync(int tenantRegistryId,
            string key, int limit,
            CancellationToken token = default)
        {
            return dbContext.AskJoobySettingVersion
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Key == key && w.Deleted == 0)
                .OrderByDescending(o => o.Version)
                .Take(limit)
                .ToListAsync(token);
        }

        public Task<AskJoobySettingVersion> GetByTenantRegistryIdKeyVersionAsync(int tenantRegistryId, string key,
            int version,
            CancellationToken token = default)
        {
            return dbContext.AskJoobySettingVersion
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Key == key && w.Version == version
                            && w.Deleted == 0)
                .FirstOrDefaultAsync(token);
        }

        public async Task<int> GetLastVersionByTenantRegistryIdKeyAsync(int tenantRegistryId, string key,
            CancellationToken token = default)
        {
            var latest = await dbContext.AskJoobySettingVersion
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Key == key && w.Deleted == 0)
                .Select(s => (int?)s.Version)
                .MaxAsync(token).ConfigureAwait(false);

            return latest ?? 0;
        }

        public async Task<Dictionary<string, int>> GetLastVersionsByTenantRegistryIdAsync(int tenantRegistryId,
            CancellationToken token = default)
        {
            var rows = await dbContext.AskJoobySettingVersion
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .GroupBy(g => g.Key)
                .Select(g => new { g.Key, Latest = g.Max(m => m.Version) })
                .ToListAsync(token).ConfigureAwait(false);

            return rows.ToDictionary(r => r.Key, r => r.Latest, StringComparer.Ordinal);
        }

        public Task InsertAsync(AskJoobySettingVersion model, CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;

            return dbContext.InsertAsync(model, token: token);
        }
    }
}