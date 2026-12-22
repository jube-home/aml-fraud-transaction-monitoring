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

using Jube.Data.Helpers;
using Jube.Data.Query.GetApprovedEntityQuery;
using Jube.Data.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Extensions;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;

namespace Jube.Data.Repository
{
    public class EntityAnalysisModelRequestXpathRepository :
        VersionedApprovalRepository<EntityAnalysisModelRequestXpath, EntityAnalysisModelRequestXpathVersion>
    {
        private readonly DbContext dbContext;
        private readonly int? tenantRegistryId;
        private readonly string userName;

        public EntityAnalysisModelRequestXpathRepository(DbContext dbContext, string userName) : this(dbContext,
            dbContext.UserInTenant.Where(w => w.User == userName).Select(s => s.TenantRegistryId).FirstOrDefault(),
            userName)
        {
        }

        public EntityAnalysisModelRequestXpathRepository(DbContext dbContext, int tenantRegistryId) : this(dbContext,
            tenantRegistryId, null)
        {
        }

        public EntityAnalysisModelRequestXpathRepository(DbContext dbContext) : this(dbContext, null, null)
        {
        }

        private EntityAnalysisModelRequestXpathRepository(DbContext dbContext, int? tenantRegistryId,
            string userName) : base(dbContext, EntityApprovalKind.EntityAnalysisModelRequestXPath,
            nameof(EntityAnalysisModelRequestXpathVersion.EntityAnalysisModelRequestXpathId), tenantRegistryId,
            userName)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
            this.userName = userName;
        }

        protected override Task<EntityAnalysisModelRequestXpath> LoadForMutationAsync(int id,
            CancellationToken token)
        {
            return GetByIdAsync(id, token);
        }

        public Task<EntityAnalysisModelRequestXpath> GetByNameEntityAnalysisModelIdAsync(string name,
            int entityAnalysisModelId, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelRequestXpath
                .FirstOrDefaultAsync(f =>
                    f.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && f.EntityAnalysisModelId == entityAnalysisModelId
                    && (f.Deleted == 0 || f.Deleted == null)
                    && f.Name.ToLower() == name.ToLower(), token);
        }

        public Task<bool> ExistsByEntityAnalysisModelIdNameIncludingDeletedAsync(int entityAnalysisModelId,
            string name, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelRequestXpath
                .AnyAsync(w => w.EntityAnalysisModelId == entityAnalysisModelId && w.Name == name, token);
        }

        public Task<int> SetGuidWhereEmptyByEntityAnalysisModelIdNameAsync(int entityAnalysisModelId, string name,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelRequestXpath
                .Where(w => w.EntityAnalysisModelId == entityAnalysisModelId && w.Name == name
                                                                             && w.Guid == Guid.Empty)
                .Set(s => s.Guid, _ => Sql.NewGuid())
                .UpdateAsync(token);
        }

        public async Task<IEnumerable<EntityAnalysisModelRequestXpath>> GetAsync(CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelRequestXpath
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && (w.Deleted == 0 || w.Deleted == null)).ToListAsync(token);
        }

        public async Task<IEnumerable<EntityAnalysisModelRequestXpath>> GetByEntityAnalysisModelIdOrderByIdAsync(
            int entityAnalysisModelId, bool includeDeleted = false, CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelRequestXpath
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelId == entityAnalysisModelId
                    && (includeDeleted || w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync(token).ConfigureAwait(false);
        }

        public async Task<IEnumerable<EntityAnalysisModelRequestXpath>> GetByEntityAnalysisModelIdOrderByNameAsync(
            int entityAnalysisModelId, CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelRequestXpath
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelId == entityAnalysisModelId
                    && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Name).ToListAsync(token).ConfigureAwait(false);
        }

        public async Task<IEnumerable<EntityAnalysisModelRequestXpath>>
            GetByEntityAnalysisModelIdOrderByNameCacheOnlyAsync(int entityAnalysisModelId,
                CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelRequestXpath
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelId == entityAnalysisModelId
                    && w.Cache == 1
                    && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Name).ToListAsync(token).ConfigureAwait(false);
        }

        public async Task<IEnumerable<EntityAnalysisModelRequestXpath>> GetByOverrideKeysAsync(
            CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelRequestXpath
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && (w.EntityAnalysisModel.Deleted == 0 || w.EntityAnalysisModel.Deleted == null)
                    && w.EnableOverride == 1 && (w.Deleted == 0 || w.Deleted == null)).ToListAsync(token);
        }

        public async Task<IEnumerable<EntityAnalysisModelRequestXpath>> GetByEntityAnalysisModelIdByDataTypeAsync(
            int entityAnalysisModelId, CancellationToken token = default, params int[] dataTypeIds)
        {
            var dataTypeIdsList = dataTypeIds.ToList();

            return await dbContext.EntityAnalysisModelRequestXpath
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && dataTypeIdsList.Contains(w.DataTypeId.GetValueOrDefault())
                    && w.EntityAnalysisModelId == entityAnalysisModelId && (w.Deleted == 0 || w.Deleted == null))
                .ToListAsync(token);
        }

        public Task<EntityAnalysisModelRequestXpath> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelRequestXpath.FirstOrDefaultAsync(w =>
                (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                && w.Id == id, token);
        }

        public Task<EntityAnalysisModelRequestXpath> InsertIncrementCacheIndexIdAsync(
            EntityAnalysisModelRequestXpath model, CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(async () =>
            {
                await dbContext.ExecuteAsync("SELECT pg_advisory_xact_lock(@key)", token,
                    new DataParameter("key", 0x5850415400000000L + model.EntityAnalysisModelId));

                var cacheIndexId = await dbContext.EntityAnalysisModelRequestXpath
                    .Where(w => (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId ||
                                 !tenantRegistryId.HasValue)
                                && w.EntityAnalysisModel.Id == model.EntityAnalysisModelId
                    ).MaxAsync(m => m.CacheIndexId, token) ?? 0;

                model.CreatedUser = userName ?? model.CreatedUser;
                model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
                model.CreatedDate = DateTime.UtcNow;
                model.Version = 1;
                model.CacheIndexId = cacheIndexId + 1;

                model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

                return model;
            }, token);
        }

        public async Task<EntityAnalysisModelRequestXpath> InsertAsync(EntityAnalysisModelRequestXpath model,
            CancellationToken token = default)
        {
            model.CreatedUser = userName ?? model.CreatedUser;
            model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
            model.CreatedDate = DateTime.UtcNow;
            model.Version = 1;

            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<EntityAnalysisModelRequestXpath> UpdateAsync(EntityAnalysisModelRequestXpath model,
            CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(() => UpdateVersionedAsync(model, token), token);
        }

        public Task DeleteAsync(int id, CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(() => DeleteVersionedAsync(id, token), token);
        }

        public Task DeleteByTenantRegistryIdOutsideOfInstanceAsync(int tenantRegistryIdOutsideOfInstance, int importId,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelRequestXpath
                .Where(d =>
                    d.EntityAnalysisModel.TenantRegistryId == tenantRegistryIdOutsideOfInstance
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.ImportId, importId)
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public async Task<IEnumerable<EntityAnalysisModelRequestXpath>>
            GetApprovedByEntityAnalysisModelIdOrderByIdAsync(
                int entityAnalysisModelId,
                CancellationToken token = default)
        {
            var current = await dbContext.EntityAnalysisModelRequestXpath
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelId == entityAnalysisModelId)
                .OrderBy(o => o.Id)
                .ToListAsync(token).ConfigureAwait(false);

            return await new
                    GetApprovedEntityQuery<EntityAnalysisModelRequestXpath, EntityAnalysisModelRequestXpathVersion>(
                        dbContext,
                        EntityApprovalKind.EntityAnalysisModelRequestXPath,
                        nameof(EntityAnalysisModelRequestXpathVersion.EntityAnalysisModelRequestXpathId),
                        tenantRegistryId)
                .ExecuteAsync(current, token).ConfigureAwait(false);
        }

        private async Task<EntityAnalysisModelRequestXpath> UpdateVersionedAsync(EntityAnalysisModelRequestXpath model,
            CancellationToken token)
        {
            var existing = await dbContext.EntityAnalysisModelRequestXpath
                .FirstOrDefaultAsync(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.Id == model.Id
                    && (w.Locked == 0 || w.Locked == null), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            await OptimisticConcurrency.ClaimAsync<EntityAnalysisModelRequestXpath>(dbContext,
                existing.Id, model.Version, existing.Version, token);

            model.Version = existing.Version.GetValueOrDefault() + 1;
            model.Deleted = 0;
            model.DeletedDate = null;
            model.DeletedUser = null;
            model.Guid = existing.Guid;
            model.CacheIndexId = existing.CacheIndexId;
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;

            await dbContext.UpdateAsync(model, token: token);

            var audit = EntityAnalysisModelRequestXpathVersionMapper.ToVersion(existing);
            audit.EntityAnalysisModelRequestXpathId = existing.Id;

            if (existing.Deleted != 1)
            {
                await dbContext.InsertAsync(audit, token: token);
            }

            return model;
        }

        private async Task DeleteVersionedAsync(int id, CancellationToken token)
        {
            var existing = await dbContext.EntityAnalysisModelRequestXpath
                .FirstOrDefaultAsync(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.Id == id
                    && (w.Locked == 0 || w.Locked == null)
                    && (w.Deleted == 0 || w.Deleted == null), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            var audit = EntityAnalysisModelRequestXpathVersionMapper.ToVersion(existing);
            audit.EntityAnalysisModelRequestXpathId = existing.Id;

            await dbContext.InsertAsync(audit, token: token);

            var records = await dbContext.EntityAnalysisModelRequestXpath
                .Where(d =>
                    (d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && d.Id == id
                    && (d.Locked == 0 || d.Locked == null)
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .Set(s => s.Version, (existing.Version ?? 1) + 1)
                .UpdateAsync(token);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }

            var deletedState = EntityAnalysisModelRequestXpathVersionMapper.ToVersion(existing);
            deletedState.EntityAnalysisModelRequestXpathId = existing.Id;
            deletedState.Deleted = Convert.ToByte(1);
            deletedState.DeletedDate = DateTime.UtcNow;
            deletedState.DeletedUser = userName;
            deletedState.Version = (existing.Version ?? 1) + 1;

            await dbContext.InsertAsync(deletedState, token: token);
        }

        public Task<List<EntityAnalysisModelRequestXpath>>
            GetByEntityAnalysisModelIdDataTypeIdsOrderByIdActiveOnlyAsync(
                int entityAnalysisModelId, IReadOnlyCollection<int> dataTypeIds, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelRequestXpath
                .Where(w => (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                            && w.EntityAnalysisModelId == entityAnalysisModelId
                            && dataTypeIds.Contains(w.DataTypeId.GetValueOrDefault())
                            && w.Active == 1
                            && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id)
                .ToListAsync(token);
        }

        public Task<List<int?>> ListEntityAnalysisModelIdByNameReportTableOrderByIdActiveOnlyAsync(string name,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelRequestXpath
                .Where(w => (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                            && w.Name == name && w.ReportTable == 1 && w.Active == 1
                            && (w.Deleted == null || w.Deleted == 0)
                            && (w.EntityAnalysisModel.Deleted == null || w.EntityAnalysisModel.Deleted == 0))
                .OrderBy(o => o.Id).Select(s => s.EntityAnalysisModelId)
                .ToListAsync(token);
        }
    }
}