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
    public class EntityAnalysisModelInlineFunctionRepository :
        VersionedApprovalRepository<EntityAnalysisModelInlineFunction, EntityAnalysisModelInlineFunctionVersion>
    {
        private readonly DbContext dbContext;
        private readonly int? tenantRegistryId;
        private readonly string userName;

        public EntityAnalysisModelInlineFunctionRepository(DbContext dbContext, string userName) : this(dbContext,
            dbContext.UserInTenant.Where(w => w.User == userName).Select(s => s.TenantRegistryId).FirstOrDefault(),
            userName)
        {
        }

        public EntityAnalysisModelInlineFunctionRepository(DbContext dbContext, int tenantRegistryId) : this(
            dbContext, tenantRegistryId, null)
        {
        }

        public EntityAnalysisModelInlineFunctionRepository(DbContext dbContext) : this(dbContext, null, null)
        {
        }

        private EntityAnalysisModelInlineFunctionRepository(DbContext dbContext, int? tenantRegistryId,
            string userName) : base(dbContext, EntityApprovalKind.EntityAnalysisModelInlineFunction,
            nameof(EntityAnalysisModelInlineFunctionVersion.EntityAnalysisModelInlineFunctionId), tenantRegistryId,
            userName)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
            this.userName = userName;
        }

        protected override Task<EntityAnalysisModelInlineFunction> LoadForMutationAsync(int id,
            CancellationToken token)
        {
            return GetByIdAsync(id, token);
        }

        public Task<EntityAnalysisModelInlineFunction> GetByNameEntityAnalysisModelIdAsync(string name,
            int entityAnalysisModelId, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelInlineFunction
                .FirstOrDefaultAsync(f =>
                    f.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && f.EntityAnalysisModelId == entityAnalysisModelId
                    && (f.Deleted == 0 || f.Deleted == null)
                    && f.Name.ToLower() == name.ToLower(), token);
        }

        public async Task<IEnumerable<EntityAnalysisModelInlineFunction>> GetAsync(CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelInlineFunction
                .Where(w => (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                            && (w.Deleted == 0 || w.Deleted == null))
                .ToListAsync(token);
        }

        public async Task<IEnumerable<EntityAnalysisModelInlineFunction>> GetByEntityAnalysisModelIdOrderByIdAsync(
            int entityAnalysisModelId, bool includeDeleted = false, CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelInlineFunction
                .Where(w => (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                            && w.EntityAnalysisModelId == entityAnalysisModelId &&
                            (includeDeleted || w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync(token).ConfigureAwait(false);
        }

        public async Task<IEnumerable<EntityAnalysisModelInlineFunction>> GetByEntityAnalysisModelIdOrderByNameAsync(
            int entityAnalysisModelId, CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelInlineFunction
                .Where(w => (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                            && w.EntityAnalysisModelId == entityAnalysisModelId &&
                            (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Name).ToListAsync(token).ConfigureAwait(false);
        }

        public Task<EntityAnalysisModelInlineFunction> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelInlineFunction.FirstOrDefaultAsync(w =>
                (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                && w.Id == id, token);
        }

        public Task<EntityAnalysisModelInlineFunction> GetByGuidAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelInlineFunction.FirstOrDefaultAsync(w =>
                (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                && w.Guid == guid && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public async Task<EntityAnalysisModelInlineFunction> InsertAsync(EntityAnalysisModelInlineFunction model,
            CancellationToken token = default)
        {
            model.CreatedUser = userName ?? model.CreatedUser;
            model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
            model.CreatedDate = DateTime.UtcNow;
            model.Version = 1;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<EntityAnalysisModelInlineFunction> UpdateAsync(EntityAnalysisModelInlineFunction model,
            CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(() => UpdateVersionedAsync(model, token), token);
        }

        public Task DeleteAsync(int id, CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(() => DeleteVersionedAsync(id, token), token);
        }

        public Task UpdateCompileStatusAsync(int id, bool compiled, string compileError,
            CancellationToken token = default)
        {
            var compiledValue = Convert.ToByte(compiled ? 1 : 0);

            var query = dbContext.EntityAnalysisModelInlineFunction
                .Where(d => (d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                            && d.Id == id);

            query = compileError == null
                ? query.Where(d => d.Compiled == null || d.Compiled != compiledValue || d.CompileError != null)
                : query.Where(d => d.Compiled == null || d.Compiled != compiledValue || d.CompileError == null
                                   || d.CompileError != compileError);

            return query
                .Set(s => s.Compiled, compiledValue)
                .Set(s => s.CompileError, compileError)
                .UpdateAsync(token);
        }

        public Task DeleteByTenantRegistryIdOutsideOfInstanceAsync(int tenantRegistryIdOutsideOfInstance, int importId,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelInlineFunction
                .Where(d => d.EntityAnalysisModel.TenantRegistryId == tenantRegistryIdOutsideOfInstance
                            && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.ImportId, importId)
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        private async Task<EntityAnalysisModelInlineFunction> UpdateVersionedAsync(
            EntityAnalysisModelInlineFunction model,
            CancellationToken token)
        {
            var existing = await dbContext.EntityAnalysisModelInlineFunction
                .FirstOrDefaultAsync(w => (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId ||
                                           !tenantRegistryId.HasValue)
                                          && w.Id == model.Id
                                          && (w.Locked == 0 || w.Locked == null), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            await OptimisticConcurrency.ClaimAsync<EntityAnalysisModelInlineFunction>(dbContext,
                existing.Id, model.Version, existing.Version, token);

            model.Version = existing.Version.GetValueOrDefault() + 1;
            model.Deleted = 0;
            model.DeletedDate = null;
            model.DeletedUser = null;
            model.Guid = existing.Guid;
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;

            await dbContext.UpdateAsync(model, token: token);

            var audit = EntityAnalysisModelInlineFunctionVersionMapper.ToVersion(existing);
            audit.EntityAnalysisModelInlineFunctionId = existing.Id;

            if (existing.Deleted != 1)
            {
                await dbContext.InsertAsync(audit, token: token);
            }

            return model;
        }

        private async Task DeleteVersionedAsync(int id, CancellationToken token)
        {
            var existing = await dbContext.EntityAnalysisModelInlineFunction
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.Id == id)
                .FirstOrDefaultAsync(w =>
                    (w.Locked == 0 || w.Locked == null)
                    && (w.Deleted == 0 || w.Deleted == null), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            var audit = EntityAnalysisModelInlineFunctionVersionMapper.ToVersion(existing);
            audit.EntityAnalysisModelInlineFunctionId = existing.Id;

            await dbContext.InsertAsync(audit, token: token);

            var records = await dbContext.EntityAnalysisModelInlineFunction
                .Where(d => (d.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                            && d.Id == id)
                .Where(d => (d.Locked == 0 || d.Locked == null)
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

            var deletedState = EntityAnalysisModelInlineFunctionVersionMapper.ToVersion(existing);
            deletedState.EntityAnalysisModelInlineFunctionId = existing.Id;
            deletedState.Deleted = Convert.ToByte(1);
            deletedState.DeletedDate = DateTime.UtcNow;
            deletedState.DeletedUser = userName;
            deletedState.Version = (existing.Version ?? 1) + 1;

            await dbContext.InsertAsync(deletedState, token: token);
        }

        public async Task<IEnumerable<EntityAnalysisModelInlineFunction>>
            GetApprovedByEntityAnalysisModelIdOrderByIdAsync(
                int entityAnalysisModelId,
                CancellationToken token = default)
        {
            var current = await dbContext.EntityAnalysisModelInlineFunction
                .Where(w =>
                    (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                    && w.EntityAnalysisModelId == entityAnalysisModelId)
                .OrderBy(o => o.Id)
                .ToListAsync(token).ConfigureAwait(false);

            return await new GetApprovedEntityQuery<EntityAnalysisModelInlineFunction,
                    EntityAnalysisModelInlineFunctionVersion>(dbContext,
                    EntityApprovalKind.EntityAnalysisModelInlineFunction,
                    nameof(EntityAnalysisModelInlineFunctionVersion.EntityAnalysisModelInlineFunctionId),
                    tenantRegistryId)
                .ExecuteAsync(current, token).ConfigureAwait(false);
        }

        public Task<List<int?>> ListEntityAnalysisModelIdByNameReportTableOrderByIdActiveOnlyAsync(string name,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelInlineFunction
                .Where(w => (w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId || !tenantRegistryId.HasValue)
                            && w.Name == name)
                .Where(w => w.ReportTable == 1 && w.Active == 1)
                .Where(w => (w.Deleted == null || w.Deleted == 0)
                            && (w.EntityAnalysisModel.Deleted == null || w.EntityAnalysisModel.Deleted == 0))
                .OrderBy(o => o.Id).Select(s => s.EntityAnalysisModelId)
                .ToListAsync(token);
        }
    }
}