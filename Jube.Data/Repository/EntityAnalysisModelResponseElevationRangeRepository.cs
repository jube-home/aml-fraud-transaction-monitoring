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

using Jube.Data.Query.GetApprovedEntityQuery;
using Jube.Data.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Extensions;
using Jube.Data.Helpers;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class EntityAnalysisModelResponseElevationRangeRepository :
        VersionedApprovalRepository<EntityAnalysisModelResponseElevationRange,
            EntityAnalysisModelResponseElevationRangeVersion>
    {
        private readonly DbContext dbContext;
        private readonly int? tenantRegistryId;
        private readonly string userName;

        public EntityAnalysisModelResponseElevationRangeRepository(DbContext dbContext, string userName) : this(
            dbContext,
            dbContext.UserInTenant.Where(w => w.User == userName).Select(s => s.TenantRegistryId).FirstOrDefault(),
            userName)
        {
        }

        public EntityAnalysisModelResponseElevationRangeRepository(DbContext dbContext, int tenantRegistryId) : this(
            dbContext,
            tenantRegistryId, null)
        {
        }

        public EntityAnalysisModelResponseElevationRangeRepository(DbContext dbContext) : this(dbContext, null, null)
        {
        }

        private EntityAnalysisModelResponseElevationRangeRepository(DbContext dbContext, int? tenantRegistryId,
            string userName) :
            base(dbContext, EntityApprovalKind.EntityAnalysisModelResponseElevationRange,
                nameof(EntityAnalysisModelResponseElevationRangeVersion.EntityAnalysisModelResponseElevationRangeId),
                tenantRegistryId, userName)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
            this.userName = userName;
        }

        public Task<List<EntityAnalysisModelResponseElevationRange>> GetNamedByEntityAnalysisModelIdAsync(
            int entityAnalysisModelId, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelResponseElevationRange
                .Where(w => w.EntityAnalysisModelId == entityAnalysisModelId && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Name)
                .ToListAsync(token);
        }

        protected override Task<EntityAnalysisModelResponseElevationRange> LoadForMutationAsync(int id,
            CancellationToken token)
        {
            return GetByIdAsync(id, token);
        }

        public Task<EntityAnalysisModelResponseElevationRange> GetByNameEntityAnalysisModelIdAsync(string name,
            int entityAnalysisModelId,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelResponseElevationRange
                .FirstOrDefaultAsync(f =>
                    f.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && f.EntityAnalysisModelId == entityAnalysisModelId
                    && (f.Deleted == 0 || f.Deleted == null)
                    && f.Name.ToLower() == name.ToLower(), token);
        }

        public Task<EntityAnalysisModelResponseElevationRange> GetOverlappingAsync(int entityAnalysisModelId,
            int minimum, int maximum, int excludeId, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelResponseElevationRange
                .FirstOrDefaultAsync(f =>
                    f.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && f.EntityAnalysisModelId == entityAnalysisModelId
                    && (f.Deleted == 0 || f.Deleted == null)
                    && f.Id != excludeId
                    && f.Minimum <= maximum
                    && f.Maximum >= minimum, token);
        }

        public Task<EntityAnalysisModelResponseElevationRange> GetActiveContainingAsync(int entityAnalysisModelId,
            int level, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelResponseElevationRange
                .FirstOrDefaultAsync(f =>
                    f.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && f.EntityAnalysisModelId == entityAnalysisModelId
                    && f.Active == 1
                    && (f.Deleted == 0 || f.Deleted == null)
                    && f.Minimum <= level
                    && f.Maximum >= level, token);
        }

        public async Task<IEnumerable<EntityAnalysisModelResponseElevationRange>> GetAsync(
            CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelResponseElevationRange
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && (w.Deleted == 0 || w.Deleted == null)).ToListAsync(token);
        }

        public async Task<IEnumerable<EntityAnalysisModelResponseElevationRange>>
            GetByEntityAnalysisModelIdOrderByIdAsync(int entityAnalysisModelId, bool includeDeleted = false,
                CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelResponseElevationRange
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelId == entityAnalysisModelId
                    && (includeDeleted || w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync(token).ConfigureAwait(false);
        }

        public async Task<IEnumerable<EntityAnalysisModelResponseElevationRange>>
            GetByEntityAnalysisModelIdOrderByNameAsync(
                int entityAnalysisModelId, CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelResponseElevationRange
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelId == entityAnalysisModelId
                    && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Name).ToListAsync(token).ConfigureAwait(false);
        }

        public async Task<IEnumerable<EntityAnalysisModelResponseElevationRange>>
            GetByEntityAnalysisModelIdOrderByNameActiveOnlyAsync(
                int entityAnalysisModelId, CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelResponseElevationRange
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelId == entityAnalysisModelId
                    && w.Active == 1
                    && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Name).ToListAsync(token).ConfigureAwait(false);
        }

        public Task<EntityAnalysisModelResponseElevationRange> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelResponseElevationRange.FirstOrDefaultAsync(w =>
                (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                && w.Id == id, token);
        }

        public Task<EntityAnalysisModelResponseElevationRange> GetByGuidAsync(Guid guid,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelResponseElevationRange.FirstOrDefaultAsync(w =>
                (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                && w.Guid == guid && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public async Task<EntityAnalysisModelResponseElevationRange> InsertAsync(
            EntityAnalysisModelResponseElevationRange model,
            CancellationToken token = default)
        {
            model.CreatedUser = userName ?? model.CreatedUser;
            model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
            model.CreatedDate = DateTime.UtcNow;
            model.Version = 1;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<bool> ExistsEntityAnalysisModelAsync(int entityAnalysisModelId, CancellationToken token = default)
        {
            return EntityAnalysisModelParentGuard.IsVisibleAsync(dbContext, tenantRegistryId, entityAnalysisModelId,
                token);
        }

        public Task<EntityAnalysisModelResponseElevationRange> UpdateAsync(
            EntityAnalysisModelResponseElevationRange model,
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
            return dbContext.EntityAnalysisModelResponseElevationRange
                .Where(d =>
                    d.EntityAnalysisModel.TenantRegistryId == tenantRegistryIdOutsideOfInstance
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.ImportId, importId)
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public async Task<IEnumerable<EntityAnalysisModelResponseElevationRange>>
            GetApprovedByEntityAnalysisModelIdOrderByIdAsync(
                int entityAnalysisModelId,
                CancellationToken token = default)
        {
            var current = await dbContext.EntityAnalysisModelResponseElevationRange
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelId == entityAnalysisModelId)
                .OrderBy(o => o.Id)
                .ToListAsync(token).ConfigureAwait(false);

            return await new GetApprovedEntityQuery<EntityAnalysisModelResponseElevationRange,
                    EntityAnalysisModelResponseElevationRangeVersion>(dbContext,
                    EntityApprovalKind.EntityAnalysisModelResponseElevationRange,
                    nameof(EntityAnalysisModelResponseElevationRangeVersion
                        .EntityAnalysisModelResponseElevationRangeId), tenantRegistryId)
                .ExecuteAsync(current, token).ConfigureAwait(false);
        }

        private async Task<EntityAnalysisModelResponseElevationRange> UpdateVersionedAsync(
            EntityAnalysisModelResponseElevationRange model,
            CancellationToken token)
        {
            var existing = await dbContext.EntityAnalysisModelResponseElevationRange
                .FirstOrDefaultAsync(w => w.Id == model.Id
                                          && w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                                          && (w.Locked == 0 || w.Locked == null), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            await OptimisticConcurrency.ClaimAsync<EntityAnalysisModelResponseElevationRange>(dbContext,
                existing.Id, model.Version, existing.Version, token);

            model.Version = existing.Version.GetValueOrDefault() + 1;
            model.Deleted = 0;
            model.DeletedDate = null;
            model.DeletedUser = null;
            model.Guid = existing.Guid;
            model.EntityAnalysisModelId = existing.EntityAnalysisModelId;
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;

            await dbContext.UpdateAsync(model, token: token);

            var audit = EntityAnalysisModelResponseElevationRangeVersionMapper.ToVersion(existing);
            audit.EntityAnalysisModelResponseElevationRangeId = existing.Id;

            if (existing.Deleted != 1)
            {
                await dbContext.InsertAsync(audit, token: token);
            }

            return model;
        }

        private async Task DeleteVersionedAsync(int id, CancellationToken token)
        {
            var existing = await dbContext.EntityAnalysisModelResponseElevationRange
                .FirstOrDefaultAsync(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.Id == id
                    && (w.Locked == 0 || w.Locked == null)
                    && (w.Deleted == 0 || w.Deleted == null), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            var audit = EntityAnalysisModelResponseElevationRangeVersionMapper.ToVersion(existing);
            audit.EntityAnalysisModelResponseElevationRangeId = existing.Id;

            await dbContext.InsertAsync(audit, token: token);

            var records = await dbContext.EntityAnalysisModelResponseElevationRange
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

            var deletedState = EntityAnalysisModelResponseElevationRangeVersionMapper.ToVersion(existing);
            deletedState.EntityAnalysisModelResponseElevationRangeId = existing.Id;
            deletedState.Deleted = Convert.ToByte(1);
            deletedState.DeletedDate = DateTime.UtcNow;
            deletedState.DeletedUser = userName;
            deletedState.Version = (existing.Version ?? 1) + 1;

            await dbContext.InsertAsync(deletedState, token: token);
        }
    }
}