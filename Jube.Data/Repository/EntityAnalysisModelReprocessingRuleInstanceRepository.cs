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
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;

namespace Jube.Data.Repository
{
    public class EntityAnalysisModelReprocessingRuleInstanceRepository
    {
        private readonly DbContext dbContext;
        private readonly int? tenantRegistryId;
        private readonly string userName;

        public EntityAnalysisModelReprocessingRuleInstanceRepository(DbContext dbContext, string userName)
        {
            this.dbContext = dbContext;
            this.userName = userName;

            tenantRegistryId = this.dbContext.UserInTenant.Where(w => w.User == this.userName)
                .Select(s => s.TenantRegistryId).FirstOrDefault();
        }

        public EntityAnalysisModelReprocessingRuleInstanceRepository(DbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<IEnumerable<EntityAnalysisModelReprocessingRuleInstance>> GetAsync(
            CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelReprocessingRuleInstance
                .Where(w =>
                    w.EntityAnalysisModelReprocessingRule.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id)
                .ToListAsync(token);
        }

        public async Task<IEnumerable<EntityAnalysisModelReprocessingRuleInstance>>
            GetByEntityAnalysisModelsReprocessingRuleIdAsync(
                int entityAnalysisModelsReprocessingRuleId, CancellationToken token = default)
        {
            return await dbContext.EntityAnalysisModelReprocessingRuleInstance
                .Where(w =>
                    w.EntityAnalysisModelReprocessingRule.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && w.EntityAnalysisModelReprocessingRuleId == entityAnalysisModelsReprocessingRuleId &&
                    (w.Deleted == 0 || w.Deleted == null))
                .OrderByDescending(o => o.Id).ToListAsync(token);
        }

        public Task<EntityAnalysisModelReprocessingRuleInstance> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelReprocessingRuleInstance.FirstOrDefaultAsync(w =>
                w.EntityAnalysisModelReprocessingRule.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                && w.Id == id && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public async Task<EntityAnalysisModelReprocessingRuleInstance> InsertAsync(
            EntityAnalysisModelReprocessingRuleInstance model, CancellationToken token = default)
        {
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;
            model.Version = 1;
            ResetRunState(model);
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        private static void ResetRunState(EntityAnalysisModelReprocessingRuleInstance model)
        {
            model.StatusId = 0;
            model.AvailableCount = 0;
            model.SampledCount = 0;
            model.MatchedCount = 0;
            model.ProcessedCount = 0;
            model.ErrorCount = 0;
            model.StartedDate = null;
            model.CompletedDate = null;
            model.ReferenceDate = null;
            model.UpdatedDate = null;
        }

        public async Task<EntityAnalysisModelReprocessingRuleInstance> InsertByExistingUpdateUncompletedAsync(
            EntityAnalysisModelReprocessingRuleInstance model, CancellationToken token = default)
        {
            await using var transaction =
                await dbContext.BeginTransactionAsync(IsolationLevel.ReadCommitted, token);

            try
            {
                await dbContext.ExecuteAsync("SELECT pg_advisory_xact_lock(@key)", token, new DataParameter("key",
                    0x5250524900000000L + model.EntityAnalysisModelReprocessingRuleId.GetValueOrDefault()));

                var existing = await dbContext.EntityAnalysisModelReprocessingRuleInstance
                    .FirstOrDefaultAsync(w =>
                            w.EntityAnalysisModelReprocessingRule.EntityAnalysisModel.TenantRegistryId ==
                            tenantRegistryId
                            && w.EntityAnalysisModelReprocessingRuleId
                            == model.EntityAnalysisModelReprocessingRuleId
                            && (w.Deleted == 0 || w.Deleted == null)
                            && w.StatusId != 4
                            && w.StatusId != 5
                        , token);

                if (existing != null)
                {
                    throw new KeyNotFoundException();
                }

                model.CreatedUser = userName;
                model.CreatedDate = DateTime.UtcNow;
                model.Version = 1;
                ResetRunState(model);
                model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);
                await transaction.CommitAsync(token);

                return model;
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }

        public async Task UpdateCountsAsync
        (int id, int sampledCount, int matchedCount, int processedCount, int errorCount, DateTime referenceDate,
            CancellationToken token = default)
        {
            var updated = await dbContext.EntityAnalysisModelReprocessingRuleInstance
                .Where(w => w.Id == id && (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.SampledCount, sampledCount)
                .Set(s => s.MatchedCount, matchedCount)
                .Set(s => s.ProcessedCount, processedCount)
                .Set(s => s.ErrorCount, errorCount)
                .Set(s => s.ReferenceDate, referenceDate)
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .Set(s => s.StatusId, (byte)3)
                .UpdateAsync(token).ConfigureAwait(false);

            if (updated == 0)
            {
                throw new KeyNotFoundException();
            }
        }

        public async Task<EntityAnalysisModelReprocessingRuleInstance> UpdateAsync(
            EntityAnalysisModelReprocessingRuleInstance model, CancellationToken token = default)
        {
            var existing = await dbContext.EntityAnalysisModelReprocessingRuleInstance
                .FirstOrDefaultAsync(w => w.Id
                                          == model.Id
                                          && w.EntityAnalysisModelReprocessingRule.EntityAnalysisModel
                                              .TenantRegistryId == tenantRegistryId
                                          && (w.Deleted == 0 || w.Deleted == null), token).ConfigureAwait(false);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            OptimisticConcurrency.Verify(model.Version, existing.Version);

            model.Version = existing.Version + 1;
            model.CreatedUser = userName;
            model.CreatedDate = DateTime.UtcNow;
            model.Id = existing.Id;
            model.StatusId = existing.StatusId is >= 1 and <= 3 ? 0 : existing.StatusId;
            model.AvailableCount = existing.AvailableCount;
            model.SampledCount = existing.SampledCount;
            model.MatchedCount = existing.MatchedCount;
            model.ProcessedCount = existing.ProcessedCount;
            model.ErrorCount = existing.ErrorCount;
            model.StartedDate = existing.StartedDate;
            model.CompletedDate = existing.CompletedDate;
            model.ReferenceDate = existing.ReferenceDate;
            model.UpdatedDate = existing.UpdatedDate;

            var id = await dbContext
                .InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            await DeleteAsync(existing.Id, token).ConfigureAwait(false);

            model.Id = id;

            return model;
        }

        public Task UpdateReferenceDateCountAsync(int id, long availableCount, DateTime referenceDate,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelReprocessingRuleInstance
                .Where(d =>
                    d.Id == id)
                .Set(s => s.AvailableCount, availableCount)
                .Set(s => s.StatusId, (byte)2)
                .Set(s => s.ReferenceDate, referenceDate)
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task UpdateCompletedAsync(int id, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelReprocessingRuleInstance
                .Where(d =>
                    d.Id == id && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.CompletedDate, DateTime.UtcNow)
                .Set(s => s.StatusId, (byte)4)
                .UpdateAsync(token);
        }

        public Task RequeueAsync(int id, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelReprocessingRuleInstance
                .Where(d =>
                    d.Id == id && (d.Deleted == 0 || d.Deleted == null)
                               && (d.StatusId == 1 || d.StatusId == 2 || d.StatusId == 3))
                .Set(s => s.StatusId, (byte)0)
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task UpdateFailedAsync(int id, CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModelReprocessingRuleInstance
                .Where(d =>
                    d.Id == id && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.CompletedDate, DateTime.UtcNow)
                .Set(s => s.StatusId, (byte)5)
                .UpdateAsync(token);
        }

        public async Task DeleteAsync(int id, CancellationToken token = default)
        {
            var records = await dbContext.EntityAnalysisModelReprocessingRuleInstance
                .Where(d =>
                    d.EntityAnalysisModelReprocessingRule.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                    && d.Id == id
                    && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .UpdateAsync(token);

            if (records == 0)
            {
                throw new KeyNotFoundException();
            }
        }
    }
}