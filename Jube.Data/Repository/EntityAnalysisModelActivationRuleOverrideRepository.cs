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
    using Context;
    using Extensions;
    using LinqToDB;
    using LinqToDB.Async;
    using Models;
    using Poco;
    using Query.GetApprovedEntityQuery;

    public class EntityAnalysisModelActivationRuleOverrideRepository :
        VersionedApprovalRepository<EntityAnalysisModelActivationRuleOverride,
            EntityAnalysisModelActivationRuleOverrideVersion>
    {
        private readonly DbContext dbContext;
        private readonly int? tenantRegistryId;
        private readonly string userName;

        public EntityAnalysisModelActivationRuleOverrideRepository(DbContext dbContext, string userName) : this(
            dbContext,
            dbContext.UserInTenant.Where(w => w.User == userName).Select(s => s.TenantRegistryId)
                .FirstOrDefault(), userName)
        {
        }

        public EntityAnalysisModelActivationRuleOverrideRepository(DbContext dbContext, int tenantRegistryId) :
            this(dbContext, tenantRegistryId, null)
        {
        }

        public EntityAnalysisModelActivationRuleOverrideRepository(DbContext dbContext) : this(dbContext, null,
            null)
        {
        }

        private EntityAnalysisModelActivationRuleOverrideRepository(DbContext dbContext, int? tenantRegistryId,
            string userName) : base(dbContext, EntityApprovalKind.EntityAnalysisModelActivationRuleOverride,
            nameof(EntityAnalysisModelActivationRuleOverrideVersion.EntityAnalysisModelActivationRuleOverrideId),
            tenantRegistryId, userName)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
            this.userName = userName;
        }

        protected override Task<EntityAnalysisModelActivationRuleOverride> LoadForMutationAsync(int id,
            CancellationToken token)
        {
            return dbContext.EntityAnalysisModelActivationRuleOverride.FirstOrDefaultAsync(w =>
                (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                && w.Id == id, token);
        }

        public async Task<IEnumerable<EntityAnalysisModelActivationRuleOverride>>
            GetApprovedByEntityAnalysisModelGuidOrderByIdAsync(Guid entityAnalysisModelGuid,
                CancellationToken token = default)
        {
            var current = await dbContext.EntityAnalysisModelActivationRuleOverride
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelGuid == entityAnalysisModelGuid)
                .OrderBy(o => o.Id)
                .ToListAsync(token).ConfigureAwait(false);

            var now = DateTime.UtcNow;

            var approved = await new GetApprovedEntityQuery<EntityAnalysisModelActivationRuleOverride,
                    EntityAnalysisModelActivationRuleOverrideVersion>(dbContext,
                    EntityApprovalKind.EntityAnalysisModelActivationRuleOverride,
                    nameof(EntityAnalysisModelActivationRuleOverrideVersion
                        .EntityAnalysisModelActivationRuleOverrideId), tenantRegistryId)
                .ExecuteAsync(current, token).ConfigureAwait(false);

            return
            [
                .. approved
                    .Where(w => w.DeleteExpiryDate == null || w.DeleteExpiryDate > now)
                    .OrderBy(o => o.Id)
            ];
        }

        public async Task<IEnumerable<EntityAnalysisModelActivationRuleOverride>> GetAsync(
            CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelActivationRuleOverride
                .Where(w =>
                    w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue
                ).ToListAsync(token);
        }

        public async Task<IEnumerable<EntityAnalysisModelActivationRuleOverride>>
            GetByEntityAnalysisModelGuidOrderByIdAsync(
                Guid entityAnalysisModelGuid, CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelActivationRuleOverride
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelGuid == entityAnalysisModelGuid)
                .Where(w =>
                    (w.Deleted == 0 || w.Deleted == null)
                    && (w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow))
                .OrderBy(o => o.Id).ToListAsync(token).ConfigureAwait(false);
        }

        public Task<EntityAnalysisModelActivationRuleOverride> GetByIdAsync(int id,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelActivationRuleOverride
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.Id == id)
                .FirstOrDefaultAsync(w =>
                    (w.Deleted == 0 || w.Deleted == null)
                    && (w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow), token);
        }

        public async Task<List<EntityAnalysisModelActivationRuleOverride>> GetPendingRemovalAsync(
            Guid entityAnalysisModelGuid, string overrideKey, string overrideKeyValue,
            CancellationToken token = default)
        {
            var removed = await dbContext.EntityAnalysisModelActivationRuleOverride
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelGuid == entityAnalysisModelGuid)
                .Where(w =>
                    w.OverrideKey == overrideKey
                    && w.OverrideKeyValue == overrideKeyValue
                    && w.Deleted == 1)
                .ToListAsync(token).ConfigureAwait(false);

            var now = DateTime.UtcNow;

            var stillLive = await new GetApprovedEntityQuery<EntityAnalysisModelActivationRuleOverride,
                    EntityAnalysisModelActivationRuleOverrideVersion>(dbContext,
                    EntityApprovalKind.EntityAnalysisModelActivationRuleOverride,
                    nameof(EntityAnalysisModelActivationRuleOverrideVersion
                        .EntityAnalysisModelActivationRuleOverrideId), tenantRegistryId)
                .ExecuteAsync(removed, token).ConfigureAwait(false);

            return [.. stillLive.Where(w => w.DeleteExpiryDate == null || w.DeleteExpiryDate > now)];
        }

        public async Task<bool> ExistsUnresolvedDeletionAsync(Guid entityAnalysisModelGuid, string overrideKey,
            string overrideKeyValue, string entityAnalysisModelActivationRuleName, CancellationToken token = default)
        {
            var pending = await GetPendingRemovalAsync(entityAnalysisModelGuid, overrideKey, overrideKeyValue, token)
                .ConfigureAwait(false);

            return pending.Any(a => a.EntityAnalysisModelActivationRuleName == entityAnalysisModelActivationRuleName);
        }

        public Task<EntityAnalysisModelActivationRuleOverride> GetByIdIncludingRemovedAsync(int id,
            CancellationToken token = default)
        {
            return LoadForMutationAsync(id, token);
        }

        public async Task<EntityAnalysisModelActivationRuleOverride> InsertAsync(
            EntityAnalysisModelActivationRuleOverride model, CancellationToken token = default)
        {
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;
            model.Version = 1;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public async Task<EntityAnalysisModelActivationRuleOverride> UpdateAsync(
            EntityAnalysisModelActivationRuleOverride model, CancellationToken token = default)
        {
            EntityAnalysisModelActivationRuleOverride existing;

            // codeql[cs/missed-ternary-operator]
            if (model.Id != 0)
            {
                existing = await dbContext.EntityAnalysisModelActivationRuleOverride
                    .Where(w =>
                        (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                        && w.Id == model.Id)
                    .FirstOrDefaultAsync(w =>
                        (w.Deleted == 0 || w.Deleted == null)
                        && (w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow), token);
            }
            else
            {
                existing = await dbContext.EntityAnalysisModelActivationRuleOverride
                    .Where(w =>
                        (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                        && w.OverrideKey == model.OverrideKey
                        && w.OverrideKeyValue == model.OverrideKeyValue)
                    .Where(w =>
                        w.EntityAnalysisModelGuid == model.EntityAnalysisModelGuid
                        && w.EntityAnalysisModelActivationRuleName ==
                        model.EntityAnalysisModelActivationRuleName)
                    .FirstOrDefaultAsync(w =>
                        (w.Deleted == 0 || w.Deleted == null)
                        && (w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow), token);
            }

            if (existing == null && model.Id != 0)
            {
                throw new KeyNotFoundException();
            }

            if (existing != null)
            {
                await DeleteAsync(existing.Id, token);
                model.Id = existing.Id;
            }
            else
            {
                model.CreatedUser = userName;
                model.CreatedDate = DateTime.UtcNow;
                model.Version = 1;
                var id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);
                model.Id = id;
            }

            return model;
        }

        public async Task DeleteAsync(int id, CancellationToken token = default)
        {
            var existing = await dbContext.EntityAnalysisModelActivationRuleOverride
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.Id == id)
                .FirstOrDefaultAsync(w =>
                    (w.Deleted == 0 || w.Deleted == null)
                    && (w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            await dbContext.InTransactionAsync(async () =>
            {
                await InsertVersionAsync(existing, token);

                await dbContext.EntityAnalysisModelActivationRuleOverride
                    .Where(d => d.Id == id)
                    .Set(s => s.Deleted, Convert.ToByte(1))
                    .Set(s => s.DeletedDate, DateTime.UtcNow)
                    .Set(s => s.DeletedUser, userName)
                    .Set(s => s.Version, (existing.Version ?? 1) + 1)
                    .UpdateAsync(token);
            }, token);
        }

        public Task<bool> IsActiveForceAsync(Guid entityAnalysisModelGuid, string overrideKey,
            string overrideKeyValue, string entityAnalysisModelActivationRuleName, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelActivationRuleOverride
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.OverrideKey == overrideKey
                    && w.OverrideKeyValue == overrideKeyValue)
                .Where(w =>
                    w.EntityAnalysisModelGuid == entityAnalysisModelGuid
                    && w.EntityAnalysisModelActivationRuleName == entityAnalysisModelActivationRuleName
                    && w.OverrideKind == 1)
                .AnyAsync(w =>
                    (w.Deleted == 0 || w.Deleted == null)
                    && (w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow), token);
        }

        public async Task<EntityAnalysisModelActivationRuleOverride> UpdateDeleteExpiryDateAsync(
            Guid entityAnalysisModelGuid, string overrideKey, string overrideKeyValue,
            string entityAnalysisModelActivationRuleName, DateTime? deleteExpiryDate, CancellationToken token = default)
        {
            var existing = await dbContext.EntityAnalysisModelActivationRuleOverride
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.OverrideKey == overrideKey
                    && w.OverrideKeyValue == overrideKeyValue)
                .Where(w =>
                    w.EntityAnalysisModelGuid == entityAnalysisModelGuid
                    && w.EntityAnalysisModelActivationRuleName == entityAnalysisModelActivationRuleName)
                .FirstOrDefaultAsync(w =>
                    (w.Deleted == 0 || w.Deleted == null)
                    && (w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            var version = (existing.Version ?? 0) + 1;

            await InsertVersionAsync(existing, token);

            var update = dbContext.EntityAnalysisModelActivationRuleOverride
                .Where(w => w.Id == existing.Id)
                .Set(s => s.DeleteExpiryDate, deleteExpiryDate)
                .Set(s => s.Version, version);

            var createdDate = DateTime.UtcNow;

            await update
                .Set(s => s.CreatedUser, userName)
                .Set(s => s.CreatedDate, createdDate)
                .UpdateAsync(token);

            existing.CreatedUser = userName;
            existing.CreatedDate = createdDate;

            existing.DeleteExpiryDate = deleteExpiryDate;
            existing.Version = version;

            return existing;
        }

        public async Task<EntityAnalysisModelActivationRuleOverride> UpdateOverrideKindAsync(
            Guid entityAnalysisModelGuid, string overrideKey, string overrideKeyValue,
            string entityAnalysisModelActivationRuleName, byte overrideKind, CancellationToken token = default)
        {
            var existing = await dbContext.EntityAnalysisModelActivationRuleOverride
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.OverrideKey == overrideKey
                    && w.OverrideKeyValue == overrideKeyValue)
                .Where(w =>
                    w.EntityAnalysisModelGuid == entityAnalysisModelGuid
                    && w.EntityAnalysisModelActivationRuleName == entityAnalysisModelActivationRuleName)
                .FirstOrDefaultAsync(w =>
                    (w.Deleted == 0 || w.Deleted == null)
                    && (w.DeleteExpiryDate == null || w.DeleteExpiryDate > DateTime.UtcNow), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            var version = (existing.Version ?? 0) + 1;

            await InsertVersionAsync(existing, token);

            var update = dbContext.EntityAnalysisModelActivationRuleOverride
                .Where(w => w.Id == existing.Id)
                .Set(s => s.OverrideKind, overrideKind)
                .Set(s => s.Version, version);

            var createdDate = DateTime.UtcNow;

            await update
                .Set(s => s.CreatedUser, userName)
                .Set(s => s.CreatedDate, createdDate)
                .UpdateAsync(token);

            existing.CreatedUser = userName;
            existing.CreatedDate = createdDate;

            existing.OverrideKind = overrideKind;
            existing.Version = version;

            return existing;
        }

        private Task<int> InsertVersionAsync(EntityAnalysisModelActivationRuleOverride existing,
            CancellationToken token)
        {
            var audit = EntityAnalysisModelActivationRuleOverrideVersionMapper.ToVersion(existing);
            audit.EntityAnalysisModelActivationRuleOverrideId = existing.Id;

            return dbContext.InsertAsync(audit, token: token);
        }
    }
}