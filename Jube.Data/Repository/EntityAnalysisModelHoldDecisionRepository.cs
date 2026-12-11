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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Extensions;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class EntityAnalysisModelHoldDecisionRepository(
        DbContext dbContext,
        int tenantRegistryId,
        string userName)
        : VersionedApprovalRepository<EntityAnalysisModelHoldDecision, EntityAnalysisModelHoldDecisionVersion>(
            dbContext, EntityApprovalKind.EntityAnalysisModelHoldDecision,
            nameof(EntityAnalysisModelHoldDecisionVersion.EntityAnalysisModelHoldDecisionId), tenantRegistryId,
            userName)
    {
        private IQueryable<EntityAnalysisModelHoldDecision> Open()
        {
            return DbContext.EntityAnalysisModelHoldDecision.Where(w =>
                w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId && w.Deleted == 0);
        }

        protected override Task<EntityAnalysisModelHoldDecision> LoadForMutationAsync(int id, CancellationToken token)
        {
            return GetByIdAsync(id, token);
        }

        public Task<EntityAnalysisModelHoldDecision> GetByIdAsync(int id, CancellationToken token = default)
        {
            return Open().FirstOrDefaultAsync(w => w.Id == id, token);
        }

        public Task<List<EntityAnalysisModelHoldDecision>> GetByEntryGuidsAsync(int entityAnalysisModelId,
            List<Guid> entityAnalysisModelInstanceEntryGuids, CancellationToken token = default)
        {
            return Open().Where(w => w.EntityAnalysisModelId == entityAnalysisModelId
                                     && entityAnalysisModelInstanceEntryGuids.Contains(
                                         w.EntityAnalysisModelInstanceEntryGuid))
                .ToListAsync(token);
        }

        public async Task<EntityAnalysisModelHoldDecision> InsertAsync(EntityAnalysisModelHoldDecision model,
            CancellationToken token = default)
        {
            model.CreatedUser = UserName;
            model.Guid = Guid.NewGuid();
            model.CreatedDate = DateTime.UtcNow;
            model.Version = 1;
            model.Deleted = 0;
            model.Id = await DbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task DeleteAsync(int id, CancellationToken token = default)
        {
            return DbContext.InTransactionAsync(async () =>
            {
                var existing = await GetByIdAsync(id, token).ConfigureAwait(false) ??
                               throw new KeyNotFoundException();

                await ArchiveAsync(existing, token).ConfigureAwait(false);

                await DbContext.EntityAnalysisModelHoldDecision
                    .Where(d => d.Id == id)
                    .Set(s => s.Deleted, Convert.ToByte(1))
                    .Set(s => s.DeletedDate, DateTime.UtcNow)
                    .Set(s => s.DeletedUser, UserName)
                    .UpdateAsync(token).ConfigureAwait(false);
            }, token);
        }
    }
}
