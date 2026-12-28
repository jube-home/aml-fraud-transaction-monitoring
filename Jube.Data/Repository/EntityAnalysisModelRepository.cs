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

namespace Jube.Data.Repository
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Extensions;
    using LinqToDB;
    using LinqToDB.Async;
    using Poco;

    public class EntityAnalysisModelRepository :
        VersionedApprovalRepository<EntityAnalysisModel, EntityAnalysisModelVersion>
    {
        private readonly DbContext dbContext;
        private readonly int? tenantRegistryId;
        private readonly string userName;

        public EntityAnalysisModelRepository(DbContext dbContext, string userName) : this(dbContext,
            dbContext.UserInTenant.Where(w => w.User == userName).Select(s => s.TenantRegistryId).FirstOrDefault(),
            userName)
        {
        }

        public EntityAnalysisModelRepository(DbContext dbContext, int tenantRegistryId) : this(dbContext,
            tenantRegistryId, null)
        {
        }

        public EntityAnalysisModelRepository(DbContext dbContext) : this(dbContext, null, null)
        {
        }

        private EntityAnalysisModelRepository(DbContext dbContext, int? tenantRegistryId,
            string userName) : base(dbContext, EntityApprovalKind.EntityAnalysisModel,
            nameof(EntityAnalysisModelVersion.EntityAnalysisModelId), tenantRegistryId, userName)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
            this.userName = userName;
        }

        protected override Task<EntityAnalysisModel> LoadForMutationAsync(int id, CancellationToken token)
        {
            return GetByIdAsync(id, token);
        }

        public Task<List<EntityAnalysisModelQueueOwner>> GetQueueOwnersAsync(CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModel
                .Where(w => w.TenantRegistryId != null)
                .Select(s => new EntityAnalysisModelQueueOwner
                {
                    Id = s.Id,
                    Guid = s.Guid,
                    // codeql[cs/dereferenced-value-may-be-null]
                    TenantRegistryId = (int)s.TenantRegistryId,
                    Active = s.Active == 1,
                    Deleted = s.Deleted == 1
                })
                .ToListAsync(token);
        }

        public Task<List<EntityAnalysisModel>> GetAllTenantsAsync(CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModel.Where(w => w.Deleted == null || w.Deleted == 0).ToListAsync(token);
        }

        public Task<EntityAnalysisModel> GetByNameAsync(string name, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModel
                .FirstOrDefaultAsync(f =>
                    f.TenantRegistryId == tenantRegistryId
                    && (f.Deleted == 0 || f.Deleted == null)
                    && f.Name.ToLower() == name.ToLower(), token);
        }

        public async Task<IEnumerable<EntityAnalysisModel>> GetAsync(CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModel.Where(w =>
                (w.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                && (w.Deleted == null || w.Deleted == 0)).ToListAsync(token).ConfigureAwait(false);
        }

        public Task<EntityAnalysisModel> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModel.FirstOrDefaultAsync(w
                => (w.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                   && w.Id == id, token);
        }

        public Task<EntityAnalysisModel> GetByGuidAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModel.FirstOrDefaultAsync(w
                => (w.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                   && w.Guid == guid && (w.Deleted == null || w.Deleted == 0), token);
        }

        public async Task<EntityAnalysisModel> InsertAsync(EntityAnalysisModel model, CancellationToken token = default)
        {
            model.CreatedUser = userName ?? model.CreatedUser;
            model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
            model.TenantRegistryId = tenantRegistryId;
            model.Version = 1;
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<EntityAnalysisModel> UpdateAsync(EntityAnalysisModel model, CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(() => UpdateVersionedAsync(model, token), token);
        }

        public Task<EntityAnalysisModel> UnlockAsync(int id, CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(() => UnlockVersionedAsync(id, token), token);
        }

        public Task DeleteAsync(int id, CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(() => DeleteVersionedAsync(id, token), token);
        }

        public Task DeleteByTenantRegistryIdOutsideOfInstanceAsync(int tenantRegistryIdOutsideOfInstance, int importId,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModel
                .Where(d => d.TenantRegistryId == tenantRegistryIdOutsideOfInstance
                            && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.ImportId, importId)
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public async Task<IEnumerable<EntityAnalysisModel>> GetApprovedAsync(
            CancellationToken token = default)
        {
            var current = await dbContext.EntityAnalysisModel
                .Where(w =>
                    w.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                .ToListAsync(token).ConfigureAwait(false);

            return await new GetApprovedEntityQuery<EntityAnalysisModel, EntityAnalysisModelVersion>(dbContext,
                    EntityApprovalKind.EntityAnalysisModel, nameof(EntityAnalysisModelVersion.EntityAnalysisModelId),
                    tenantRegistryId)
                .ExecuteAsync(current, token).ConfigureAwait(false);
        }

        private async Task<EntityAnalysisModel> UpdateVersionedAsync(EntityAnalysisModel model, CancellationToken token)
        {
            var existing = tenantRegistryId.HasValue
                ? await dbContext.EntityAnalysisModel
                    .FirstOrDefaultAsync(w => w.Id
                                              == model.Id
                                              && w.TenantRegistryId == tenantRegistryId
                                              && (w.Locked == 0 || w.Locked == null), token)
                : null;

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            model.TenantRegistryId = tenantRegistryId;
            model.CreatedUser = existing.CreatedUser;
            model.CreatedDate = existing.CreatedDate;
            model.UpdatedUser = userName;
            model.UpdatedDate = DateTime.UtcNow;
            await OptimisticConcurrency.ClaimAsync<EntityAnalysisModel>(dbContext, existing.Id, model.Version,
                existing.Version, token);
            model.Version = existing.Version.GetValueOrDefault() + 1;
            model.Deleted = 0;
            model.DeletedDate = null;
            model.DeletedUser = null;
            model.Guid = existing.Guid;
            model.ImportId = existing.ImportId;

            await dbContext.UpdateAsync(model, token: token);

            var audit = EntityAnalysisModelVersionMapper.ToVersion(existing);
            audit.EntityAnalysisModelId = existing.Id;

            if (existing.Deleted != 1)
            {
                await dbContext.InsertAsync(audit, token: token);
            }

            return model;
        }

        private async Task<EntityAnalysisModel> UnlockVersionedAsync(int id, CancellationToken token)
        {
            var existing = tenantRegistryId.HasValue
                ? await dbContext.EntityAnalysisModel
                    .FirstOrDefaultAsync(w => w.TenantRegistryId == tenantRegistryId
                                              && w.Id == id
                                              && (w.Deleted == 0 || w.Deleted == null)
                                              && w.Locked == 1, token)
                : null;

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            var audit = EntityAnalysisModelVersionMapper.ToVersion(existing);
            audit.EntityAnalysisModelId = existing.Id;

            await dbContext.InsertAsync(audit, token: token);

            var records = await dbContext.EntityAnalysisModel
                .Where(d => d.TenantRegistryId == tenantRegistryId
                            && d.Id == id
                            && (d.Deleted == 0 || d.Deleted == null)
                            && d.Locked == 1)
                .Set(s => s.Locked, Convert.ToByte(0))
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .Set(s => s.UpdatedUser, userName)
                .Set(s => s.Version, (existing.Version ?? 1) + 1)
                .UpdateAsync(token);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }

            existing.Locked = Convert.ToByte(0);
            existing.UpdatedDate = DateTime.UtcNow;
            existing.UpdatedUser = userName;
            existing.Version = (existing.Version ?? 1) + 1;

            return existing;
        }

        private async Task DeleteVersionedAsync(int id, CancellationToken token)
        {
            var existing = tenantRegistryId.HasValue
                ? await dbContext.EntityAnalysisModel
                    .FirstOrDefaultAsync(w => w.TenantRegistryId == tenantRegistryId
                                              && w.Id == id
                                              && (w.Deleted == 0 || w.Deleted == null)
                                              && (w.Locked == 0 || w.Locked == null), token)
                : null;

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            var audit = EntityAnalysisModelVersionMapper.ToVersion(existing);
            audit.EntityAnalysisModelId = existing.Id;

            await dbContext.InsertAsync(audit, token: token);

            var records = await dbContext.EntityAnalysisModel
                .Where(d => d.TenantRegistryId == tenantRegistryId
                            && d.Id == id
                            && (d.Deleted == 0 || d.Deleted == null)
                            && (d.Locked == 0 || d.Locked == null))
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .Set(s => s.Version, (existing.Version ?? 1) + 1)
                .UpdateAsync(token);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }

            var deletedState = EntityAnalysisModelVersionMapper.ToVersion(existing);
            deletedState.EntityAnalysisModelId = existing.Id;
            deletedState.Deleted = Convert.ToByte(1);
            deletedState.DeletedDate = DateTime.UtcNow;
            deletedState.DeletedUser = userName;
            deletedState.Version = (existing.Version ?? 1) + 1;

            await dbContext.InsertAsync(deletedState, token: token);
        }
    }
}