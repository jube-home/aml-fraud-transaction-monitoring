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

using Jube.Data.Concurrency;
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

namespace Jube.Data.Repository
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using AutoMapper;
    using Context;
    using LinqToDB;
    using LinqToDB.Async;
    using Microsoft.Extensions.Logging.Abstractions;
    using Poco;

    public class TenantRegistryRepository(DbContext dbContext, string userName)
    {
        public Task<TenantRegistry> GetByNameAsync(string name, CancellationToken token = default)
        {
            return dbContext.TenantRegistry
                .FirstOrDefaultAsync(f =>
                    (f.Deleted == 0 || f.Deleted == null)
                    && f.Name.ToLower() == name.ToLower(), token);
        }

        public async Task<IEnumerable<TenantRegistry>> GetAsync(CancellationToken token = default)
        {
            return await dbContext.TenantRegistry.Where(w => w.Deleted == 0 || w.Deleted == null).ToListAsync(token);
        }

        public Task<TenantRegistry> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.TenantRegistry.FirstOrDefaultAsync(w => w.Id == id
                                                                     && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public async Task<IEnumerable<TenantRegistry>> GetByFilterAsync(string filter,
            CancellationToken token = default)
        {
            var lowerFilter = filter.ToLower();

            return await dbContext.TenantRegistry.Where(w => w.Name.ToLower().Contains(lowerFilter)
                                                             && (w.Deleted == 0 || w.Deleted == null))
                .ToListAsync(token);
        }

        public async Task<TenantRegistry> InsertAsync(TenantRegistry model, CancellationToken token = default)
        {
            model.CreatedUser = userName;
            model.Version = 1;
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public async Task<TenantRegistry> UpdateAsync(TenantRegistry model, CancellationToken token = default)
        {
            var existing = await dbContext.TenantRegistry
                .FirstOrDefaultAsync(w => w.Id
                                          == model.Id
                                          && (w.Deleted == 0 || w.Deleted == null)
                                          && (w.Locked == 0 || w.Locked == null), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            model.CreatedUser = existing.CreatedUser;
            model.CreatedDate = existing.CreatedDate;

            model.Landlord = existing.Landlord;
            model.UpdatedUser = userName;
            model.UpdatedDate = DateTime.UtcNow;
            OptimisticConcurrency.Verify(model.Version, existing.Version);
            model.Version = existing.Version + 1;

            await dbContext.UpdateAsync(model, token: token);

            var mapper = new Mapper(new MapperConfiguration(
                cfg => { cfg.CreateMap<TenantRegistry, TenantRegistryVersion>(); }, NullLoggerFactory.Instance));

            var audit = mapper.Map<TenantRegistryVersion>(existing);
            audit.TenantRegistryId = existing.Id;

            await dbContext.InsertAsync(audit, token: token);

            if (model.Active != 1)
            {
                await ReturnSwitchedUsersHomeAsync(model.Id, token).ConfigureAwait(false);
            }

            return model;
        }

        private async Task ReturnSwitchedUsersHomeAsync(int tenantRegistryId, CancellationToken token)
        {
            var stranded = await (from uit in dbContext.UserInTenant
                                  join ur in dbContext.UserRegistry on uit.User equals ur.Name
                                  join rr in dbContext.RoleRegistry on ur.RoleRegistryGuid equals rr.Guid
                                  where uit.TenantRegistryId == tenantRegistryId
                                        && rr.TenantRegistryId != tenantRegistryId
                                        && rr.TenantRegistryId != null
                                        && (rr.Deleted == 0 || rr.Deleted == null)
                                        && (ur.Deleted == 0 || ur.Deleted == null)
                                  select new { uit.Id, Home = rr.TenantRegistryId.Value })
                .ToListAsync(token).ConfigureAwait(false);

            foreach (var row in stranded)
            {
                await dbContext.UserInTenant.Where(w => w.Id == row.Id)
                    .Set(s => s.TenantRegistryId, row.Home)
                    .Set(s => s.SwitchedUser, userName)
                    .Set(s => s.SwitchedDate, DateTime.UtcNow)
                    .UpdateAsync(token).ConfigureAwait(false);
            }
        }

        public async Task DeleteAsync(int id, CancellationToken token = default)
        {
            var records = await dbContext.TenantRegistry
                .Where(d => d.Id == id
                            && (d.Locked == 0 || d.Locked == null)
                            && (d.Landlord == 0 || d.Landlord == null)
                            && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .UpdateAsync(token);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }

            await ReturnSwitchedUsersHomeAsync(id, token).ConfigureAwait(false);
        }
    }
}