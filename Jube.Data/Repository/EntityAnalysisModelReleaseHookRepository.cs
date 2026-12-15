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

namespace Jube.Data.Repository
{
    public class EntityAnalysisModelReleaseHookRepository :
        VersionedApprovalRepository<EntityAnalysisModelReleaseHook, EntityAnalysisModelReleaseHookVersion>
    {
        private readonly DbContext dbContext;
        private readonly int? tenantRegistryId;
        private readonly string userName;

        public EntityAnalysisModelReleaseHookRepository(DbContext dbContext, string userName) : this(dbContext,
            dbContext.UserInTenant.Where(w => w.User == userName).Select(s => s.TenantRegistryId).FirstOrDefault(),
            userName)
        {
        }

        public EntityAnalysisModelReleaseHookRepository(DbContext dbContext, int tenantRegistryId) : this(dbContext,
            tenantRegistryId, null)
        {
        }

        private EntityAnalysisModelReleaseHookRepository(DbContext dbContext, int? tenantRegistryId, string userName) :
            base(dbContext, EntityApprovalKind.EntityAnalysisModelReleaseHook,
                nameof(EntityAnalysisModelReleaseHookVersion.EntityAnalysisModelReleaseHookId), tenantRegistryId,
                userName)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
            this.userName = userName;
        }

        protected override Task<EntityAnalysisModelReleaseHook> LoadForMutationAsync(int id, CancellationToken token)
        {
            return GetByIdAsync(id, token);
        }

        public Task<bool> ParentModelVisibleAsync(int entityAnalysisModelId, CancellationToken token = default)
        {
            return EntityAnalysisModelParentGuard.IsVisibleAsync(dbContext, tenantRegistryId, entityAnalysisModelId,
                token);
        }

        public Task<EntityAnalysisModelReleaseHook> GetByNameAsync(string name, int entityAnalysisModelId,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelReleaseHook
                .FirstOrDefaultAsync(f =>
                    f.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && f.EntityAnalysisModelId == entityAnalysisModelId
                    && (f.Deleted == 0 || f.Deleted == null)
                    && f.Name.ToLower() == name.ToLower(), token);
        }

        public async Task<IEnumerable<EntityAnalysisModelReleaseHook>> GetAsync(CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelReleaseHook
                .Where(w =>
                    w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && (w.Deleted == 0 || w.Deleted == null)).ToListAsync(token);
        }

        public async Task<IEnumerable<EntityAnalysisModelReleaseHook>> GetByEntityAnalysisModelIdOrderByIdAsync(
            int entityAnalysisModelId, bool includeDeleted = false, CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelReleaseHook
                .Where(w =>
                    w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && w.EntityAnalysisModelId == entityAnalysisModelId
                    && (includeDeleted || w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync(token).ConfigureAwait(false);
        }

        public Task<EntityAnalysisModelReleaseHook> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelReleaseHook.FirstOrDefaultAsync(w =>
                w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                && w.Id == id, token);
        }

        public Task<EntityAnalysisModelReleaseHook> GetByGuidAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelReleaseHook.FirstOrDefaultAsync(w =>
                w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                && w.Guid == guid && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public async Task<EntityAnalysisModelReleaseHook> InsertAsync(EntityAnalysisModelReleaseHook model,
            CancellationToken token = default)
        {
            model.CreatedUser = userName ?? model.CreatedUser;
            model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
            model.CreatedDate = DateTime.UtcNow;
            model.Version = 1;
            model.Deleted = 0;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<EntityAnalysisModelReleaseHook> UpdateAsync(EntityAnalysisModelReleaseHook model,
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
            return dbContext.EntityAnalysisModelReleaseHook
                .Where(d =>
                    d.EntityAnalysisModel.TenantRegistryId == tenantRegistryIdOutsideOfInstance
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.ImportId, importId)
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public async Task<IEnumerable<EntityAnalysisModelReleaseHook>> GetApprovedByEntityAnalysisModelIdOrderByIdAsync(
            int entityAnalysisModelId,
            CancellationToken token = default)
        {
            var current = await dbContext.EntityAnalysisModelReleaseHook
                .Where(w =>
                    w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && w.EntityAnalysisModelId == entityAnalysisModelId)
                .OrderBy(o => o.Id)
                .ToListAsync(token).ConfigureAwait(false);

            return await new
                    GetApprovedEntityQuery<EntityAnalysisModelReleaseHook, EntityAnalysisModelReleaseHookVersion>(
                        dbContext,
                        EntityApprovalKind.EntityAnalysisModelReleaseHook,
                        nameof(EntityAnalysisModelReleaseHookVersion.EntityAnalysisModelReleaseHookId),
                        tenantRegistryId)
                .ExecuteAsync(current, token).ConfigureAwait(false);
        }

        private async Task<EntityAnalysisModelReleaseHook> UpdateVersionedAsync(EntityAnalysisModelReleaseHook model,
            CancellationToken token)
        {
            var existing = await dbContext.EntityAnalysisModelReleaseHook
                .FirstOrDefaultAsync(w => w.Id == model.Id
                                          && w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                                          && (w.Deleted == 0 || w.Deleted == null)
                                          && (w.Locked == 0 || w.Locked == null), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            await OptimisticConcurrency.ClaimAsync<EntityAnalysisModelReleaseHook>(dbContext,
                existing.Id, model.Version, existing.Version, token);

            model.Version = existing.Version.GetValueOrDefault() + 1;
            model.Deleted = 0;
            model.DeletedDate = null;
            model.DeletedUser = null;
            model.Guid = existing.Guid;
            model.EntityAnalysisModelId = existing.EntityAnalysisModelId;
            model.ImportId = existing.ImportId;
            model.InheritedId = existing.InheritedId;
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;
            model.UpdatedUser = userName;
            model.UpdatedDate = model.CreatedDate;

            await dbContext.UpdateAsync(model, token: token);

            var audit = EntityAnalysisModelReleaseHookVersionMapper.ToVersion(existing);
            audit.EntityAnalysisModelReleaseHookId = existing.Id;

            if (existing.Deleted != 1)
            {
                await dbContext.InsertAsync(audit, token: token);
            }

            return model;
        }

        private async Task DeleteVersionedAsync(int id, CancellationToken token)
        {
            var existing = await dbContext.EntityAnalysisModelReleaseHook
                .FirstOrDefaultAsync(w =>
                    w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && w.Id == id
                    && (w.Locked == 0 || w.Locked == null)
                    && (w.Deleted == 0 || w.Deleted == null), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            var audit = EntityAnalysisModelReleaseHookVersionMapper.ToVersion(existing);
            audit.EntityAnalysisModelReleaseHookId = existing.Id;

            await dbContext.InsertAsync(audit, token: token);

            var records = await dbContext.EntityAnalysisModelReleaseHook
                .Where(d =>
                    d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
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

            var deletedState = EntityAnalysisModelReleaseHookVersionMapper.ToVersion(existing);
            deletedState.EntityAnalysisModelReleaseHookId = existing.Id;
            deletedState.Deleted = Convert.ToByte(1);
            deletedState.DeletedDate = DateTime.UtcNow;
            deletedState.DeletedUser = userName;
            deletedState.Version = (existing.Version ?? 1) + 1;

            await dbContext.InsertAsync(deletedState, token: token);
        }

        public Task<List<string>> ListNameByEntityAnalysisModelIdIncludingDeletedAsync(int entityAnalysisModelId,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelReleaseHook
                .Where(w => w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && w.EntityAnalysisModelId == entityAnalysisModelId)
                .Select(s => s.Name)
                .ToListAsync(token);
        }
    }
}