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
    public class ProcessBindingRepository(DbContext dbContext, int tenantRegistryId, string userName)
    {
        public Task<ProcessBinding> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.ProcessBinding.Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .FirstOrDefaultAsync(token);
        }

        public Task<ProcessBinding> GetByEntityAsync(
            short kindId, Guid entityGuid, short decisionKindId, CancellationToken token = default)
        {
            return dbContext.ProcessBinding.Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0
                                                       && w.EntityKindId == kindId && w.EntityGuid == entityGuid
                                                       && w.DecisionKindId == decisionKindId)
                .FirstOrDefaultAsync(token);
        }

        public Task<List<ProcessBinding>> ListByEntityGuidAsync(Guid entityGuid, CancellationToken token = default)
        {
            return dbContext.ProcessBinding.Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0
                                                       && w.EntityGuid == entityGuid)
                .OrderBy(o => o.DecisionKindId).ThenBy(o => o.Id).ToListAsync(token);
        }

        public Task<List<ProcessBinding>> ListAsync(CancellationToken token = default)
        {
            return dbContext.ProcessBinding.Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .OrderBy(o => o.EntityKindId).ThenBy(o => o.Id).ToListAsync(token);
        }

        public async Task<ProcessBinding> InsertAsync(ProcessBinding model, CancellationToken token = default)
        {
            model.Guid = Guid.NewGuid();
            model.TenantRegistryId = tenantRegistryId;
            model.CreatedDate = DateTime.UtcNow;
            model.CreatedUser = userName;
            model.Deleted = 0;
            model.DeletedDate = null;
            model.DeletedUser = null;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task UpdateAsync(ProcessBinding model, CancellationToken token = default)
        {
            model.UpdatedDate = DateTime.UtcNow;
            model.UpdatedUser = userName;

            return dbContext.UpdateAsync(model, token: token);
        }

        public Task DeleteAsync(int id, CancellationToken token = default)
        {
            return dbContext.ProcessBinding
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .Set(s => s.Deleted, (byte)1)
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .UpdateAsync(token);
        }

        public Task<int> DeleteAllAsync(int importId, CancellationToken token = default)
        {
            return dbContext.ProcessBinding
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .Set(s => s.Deleted, (byte)1)
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .Set(s => s.ImportId, importId)
                .UpdateAsync(token);
        }

        public Task<List<ProcessBinding>> GetByDefinitionKeyOrderByIdAsync(string definitionKey,
            CancellationToken token = default)
        {
            return dbContext.ProcessBinding
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0
                                                                   && w.DefinitionKey == definitionKey)
                .OrderBy(o => o.Id)
                .ToListAsync(token);
        }

        public Task<bool> ExistsByDefinitionKeyReEntrantAsync(string definitionKey, CancellationToken token = default)
        {
            return dbContext.ProcessBinding.AnyAsync(w =>
                w.TenantRegistryId == tenantRegistryId && w.Deleted == 0 && w.DefinitionKey == definitionKey
                && w.ReEntrant, token);
        }
    }
}
