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
    public class ProcessHookRepository(DbContext dbContext, int tenantRegistryId, string userName)
    {
        public Task<List<ProcessHook>> ListAsync(CancellationToken token = default)
        {
            return dbContext.ProcessHook
                .Where(w => w.TenantRegistryId == tenantRegistryId)
                .OrderBy(o => o.Name).ThenBy(o => o.Id)
                .ToListAsync(token);
        }

        public Task<int> CountEnabledAsync(CancellationToken token = default)
        {
            return dbContext.ProcessHook.CountAsync(w => w.TenantRegistryId == tenantRegistryId && w.Enabled, token);
        }

        public Task<ProcessHook> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.ProcessHook
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId)
                .FirstOrDefaultAsync(token);
        }

        public Task<List<ProcessHook>> ListEnabledForEventAsync(short eventKindId, int? scopeId,
            CancellationToken token = default)
        {
            return dbContext.ProcessHook
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Enabled && w.EventKindId == eventKindId
                            && (w.ScopeId == null || w.ScopeId == scopeId))
                .OrderBy(o => o.Id)
                .ToListAsync(token);
        }

        public async Task<ProcessHook> InsertAsync(ProcessHook model, CancellationToken token = default)
        {
            model.Guid = Guid.NewGuid();
            model.TenantRegistryId = tenantRegistryId;
            model.CreatedDate = DateTime.UtcNow;
            model.CreatedUser = userName;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<int> UpdateAsync(ProcessHook model, CancellationToken token = default)
        {
            model.UpdatedDate = DateTime.UtcNow;
            model.UpdatedUser = userName;

            return dbContext.UpdateAsync(model, token: token);
        }

        public Task<int> DeleteAsync(int id, CancellationToken token = default)
        {
            return dbContext.ProcessHook
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId)
                .DeleteAsync(token);
        }
    }
}
