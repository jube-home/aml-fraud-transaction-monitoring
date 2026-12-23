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

namespace Jube.Data.Repository
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Extensions;
    using Jube.Data.Helpers;
    using LinqToDB;
    using LinqToDB.Async;
    using Poco;
    using Query;

    public class EntityAnalysisModelDictionaryKvpRepository :
        VersionedApprovalRepository<EntityAnalysisModelDictionaryKvp, EntityAnalysisModelDictionaryKvpVersion>
    {
        private readonly DbContext dbContext;
        private readonly int? tenantRegistryId;
        private readonly string userName;

        public EntityAnalysisModelDictionaryKvpRepository(DbContext dbContext, string userName) : this(dbContext,
            dbContext.UserInTenant.Where(w => w.User == userName).Select(s => s.TenantRegistryId).FirstOrDefault(),
            userName)
        {
        }

        public EntityAnalysisModelDictionaryKvpRepository(DbContext dbContext, int tenantRegistryId) : this(
            dbContext, tenantRegistryId, null)
        {
        }

        public EntityAnalysisModelDictionaryKvpRepository(DbContext dbContext) : this(dbContext, null, null)
        {
        }

        private EntityAnalysisModelDictionaryKvpRepository(DbContext dbContext, int? tenantRegistryId,
            string userName) : base(dbContext, EntityApprovalKind.EntityAnalysisModelDictionaryKvp,
            nameof(EntityAnalysisModelDictionaryKvpVersion.EntityAnalysisModelDictionaryKvpId), tenantRegistryId,
            userName)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
            this.userName = userName;
        }

        protected override Task<EntityAnalysisModelDictionaryKvp> LoadForMutationAsync(int id,
            CancellationToken token)
        {
            return GetByIdAsync(id, token);
        }

        public async Task<IEnumerable<EntityAnalysisModelDictionaryKvp>> GetAsync(CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelDictionaryKvp
                .Where(w =>
                    w.EntityAnalysisModelDictionary.EntityAnalysisModel.TenantRegistryId == tenantRegistryId ||
                    !tenantRegistryId.HasValue).ToListAsync(token);
        }

        public Task<EntityAnalysisModelDictionaryKvp> GetByIdKvpKeyAsync(int id, string key,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelDictionaryKvp.Where(w =>
                    (w.EntityAnalysisModelDictionary.EntityAnalysisModel.TenantRegistryId == tenantRegistryId ||
                     !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelDictionaryId == id && w.KvpKey == key)
                .FirstOrDefaultAsync(w =>
                    (w.Deleted == 0 || w.Deleted == null)
                    && (w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow), token);
        }

        public async Task<IEnumerable<EntityAnalysisModelDictionaryKvp>>
            GetByEntityAnalysisModelDictionaryIdOrderByIdAsync(int entityAnalysisModelDictionaryId,
                bool includeDeleted = false, CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelDictionaryKvp
                .Where(w =>
                    (w.EntityAnalysisModelDictionary.EntityAnalysisModel.TenantRegistryId == tenantRegistryId ||
                     !tenantRegistryId.HasValue)
                    && (w.EntityAnalysisModelDictionary.EntityAnalysisModel.Deleted == 0 ||
                        w.EntityAnalysisModelDictionary.EntityAnalysisModel.Deleted == null))
                .Where(w =>
                    w.EntityAnalysisModelDictionaryId == entityAnalysisModelDictionaryId
                    && (includeDeleted || w.Deleted == 0 || w.Deleted == null))
                .Where(w => w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow)
                .OrderBy(o => o.Id).ToListAsync(token).ConfigureAwait(false);
        }

        public Task<EntityAnalysisModelDictionaryKvp> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelDictionaryKvp
                .Where(w =>
                    (w.EntityAnalysisModelDictionary.EntityAnalysisModel.TenantRegistryId == tenantRegistryId ||
                     !tenantRegistryId.HasValue)
                    && w.Id == id)
                .FirstOrDefaultAsync(w => w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow, token);
        }

        public Task<EntityAnalysisModelDictionaryKvp> GetByGuidAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelDictionaryKvp
                .Where(w =>
                    (w.EntityAnalysisModelDictionary.EntityAnalysisModel.TenantRegistryId == tenantRegistryId ||
                     !tenantRegistryId.HasValue)
                    && w.Guid == guid)
                .FirstOrDefaultAsync(w =>
                    (w.Deleted == 0 || w.Deleted == null)
                    && (w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow), token);
        }

        public Task<bool> ExistsLiveDuplicateAsync(int entityAnalysisModelDictionaryId, int excludeId, string kvpKey,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelDictionaryKvp.AnyAsync(w =>
                (w.EntityAnalysisModelDictionary.EntityAnalysisModel.TenantRegistryId == tenantRegistryId ||
                 !tenantRegistryId.HasValue)
                && w.EntityAnalysisModelDictionaryId == entityAnalysisModelDictionaryId
                && w.Id != excludeId
                && (w.Deleted == 0 || w.Deleted == null)
                && w.KvpKey == kvpKey, token);
        }

        public async Task<bool> ExistsUnresolvedDeletionAsync(int entityAnalysisModelDictionaryId, int excludeId,
            string kvpKey, CancellationToken token = default)
        {
            var candidates = await dbContext.EntityAnalysisModelDictionaryKvp
                .Where(w =>
                    (w.EntityAnalysisModelDictionary.EntityAnalysisModel.TenantRegistryId == tenantRegistryId ||
                     !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelDictionaryId == entityAnalysisModelDictionaryId
                    && w.Id != excludeId
                    && w.Deleted == 1
                    && w.KvpKey == kvpKey)
                .ToListAsync(token).ConfigureAwait(false);

            if (candidates.Count == 0)
            {
                return false;
            }

            var approvalRepository = tenantRegistryId.HasValue
                ? new EntityApprovalRepository(dbContext, tenantRegistryId.Value)
                : new EntityApprovalRepository(dbContext);

            var approvals = await approvalRepository.GetRowsByKindAndEntityIdsAsync(
                    EntityApprovalKind.EntityAnalysisModelDictionaryKvp, [.. candidates.Select(c => c.Id)], token)
                .ConfigureAwait(false);

            return candidates.Any(c => EntityApprovalResolver.EffectiveVersion(
                approvals.Where(a => a.EntityId == c.Id), c.Version ?? 1) != c.Version);
        }

        public async Task<EntityAnalysisModelDictionaryKvp> InsertAsync(EntityAnalysisModelDictionaryKvp model,
            CancellationToken token = default)
        {
            model.CreatedUser = userName ?? model.CreatedUser;
            model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
            model.CreatedDate = DateTime.UtcNow;
            model.Version = 1;

            try
            {
                model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);
            }
            catch (Exception ex) when (GrantInsertion.IsUniqueViolation(ex))
            {
                throw new InvalidOperationException("A live key with this text already exists.", ex);
            }

            return model;
        }

        public Task<EntityAnalysisModelDictionaryKvp> UpdateAsync(EntityAnalysisModelDictionaryKvp model,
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
            return dbContext.EntityAnalysisModelDictionaryKvp
                .Where(d =>
                    d.EntityAnalysisModelDictionary.EntityAnalysisModel.TenantRegistryId ==
                    tenantRegistryIdOutsideOfInstance
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.ImportId, importId)
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public async Task<IEnumerable<EntityAnalysisModelDictionaryKvp>>
            GetApprovedByEntityAnalysisModelDictionaryIdOrderByIdAsync(
                int entityAnalysisModelDictionaryId,
                CancellationToken token = default)
        {
            var current = await dbContext.EntityAnalysisModelDictionaryKvp
                .Where(w =>
                    (w.EntityAnalysisModelDictionary.EntityAnalysisModel.TenantRegistryId == tenantRegistryId ||
                     !tenantRegistryId.HasValue)
                    && (w.EntityAnalysisModelDictionary.EntityAnalysisModel.Deleted == 0 ||
                        w.EntityAnalysisModelDictionary.EntityAnalysisModel.Deleted == null))
                .Where(w =>
                    w.EntityAnalysisModelDictionaryId == entityAnalysisModelDictionaryId
                    && (w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow))
                .OrderBy(o => o.Id)
                .ToListAsync(token).ConfigureAwait(false);

            return await new GetApprovedEntityQuery<EntityAnalysisModelDictionaryKvp,
                    EntityAnalysisModelDictionaryKvpVersion>(dbContext,
                    EntityApprovalKind.EntityAnalysisModelDictionaryKvp,
                    nameof(EntityAnalysisModelDictionaryKvpVersion.EntityAnalysisModelDictionaryKvpId),
                    tenantRegistryId)
                .ExecuteAsync(current, token).ConfigureAwait(false);
        }

        private async Task<EntityAnalysisModelDictionaryKvp> UpdateVersionedAsync(
            EntityAnalysisModelDictionaryKvp model,
            CancellationToken token)
        {
            var existing = await dbContext.EntityAnalysisModelDictionaryKvp
                .FirstOrDefaultAsync(w => w.Id == model.Id
                                          && w.EntityAnalysisModelDictionary.EntityAnalysisModel.TenantRegistryId ==
                                          tenantRegistryId
                                          && (w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow),
                    token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            await OptimisticConcurrency.ClaimAsync<EntityAnalysisModelDictionaryKvp>(dbContext,
                existing.Id, model.Version, existing.Version, token);

            model.Version = existing.Version.GetValueOrDefault() + 1;
            model.Deleted = 0;
            model.DeletedDate = null;
            model.DeletedUser = null;
            model.Guid = existing.Guid;
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;

            try
            {
                await dbContext.UpdateAsync(model, token: token);
            }
            catch (Exception ex) when (GrantInsertion.IsUniqueViolation(ex))
            {
                throw new InvalidOperationException("A live key with this text already exists.", ex);
            }

            var audit = EntityAnalysisModelDictionaryKvpVersionMapper.ToVersion(existing);
            audit.EntityAnalysisModelDictionaryKvpId = existing.Id;

            if (existing.Deleted != 1)
            {
                await dbContext.InsertAsync(audit, token: token);
            }

            return model;
        }

        private async Task DeleteVersionedAsync(int id, CancellationToken token)
        {
            var existing = await dbContext.EntityAnalysisModelDictionaryKvp
                .Where(w =>
                    (w.EntityAnalysisModelDictionary.EntityAnalysisModel.TenantRegistryId == tenantRegistryId ||
                     !tenantRegistryId.HasValue)
                    && w.Id == id)
                .FirstOrDefaultAsync(w =>
                    (w.Deleted == 0 || w.Deleted == null)
                    && (w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            var audit = EntityAnalysisModelDictionaryKvpVersionMapper.ToVersion(existing);
            audit.EntityAnalysisModelDictionaryKvpId = existing.Id;

            await dbContext.InsertAsync(audit, token: token);

            var records = await dbContext.EntityAnalysisModelDictionaryKvp
                .Where(d =>
                    (d.EntityAnalysisModelDictionary.EntityAnalysisModel.TenantRegistryId == tenantRegistryId ||
                     !tenantRegistryId.HasValue)
                    && d.Id == id)
                .Where(d =>
                    (d.Deleted == 0 || d.Deleted == null)
                    && (d.DeleteExpiryDate == null || d.DeleteExpiryDate > DateTime.UtcNow))
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .Set(s => s.Version, (existing.Version ?? 1) + 1)
                .UpdateAsync(token);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }

            var deletedState = EntityAnalysisModelDictionaryKvpVersionMapper.ToVersion(existing);
            deletedState.EntityAnalysisModelDictionaryKvpId = existing.Id;
            deletedState.Deleted = Convert.ToByte(1);
            deletedState.DeletedDate = DateTime.UtcNow;
            deletedState.DeletedUser = userName;
            deletedState.Version = (existing.Version ?? 1) + 1;

            await dbContext.InsertAsync(deletedState, token: token);
        }
    }
}