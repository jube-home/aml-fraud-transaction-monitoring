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
    using Dto.Options;
    using LinqToDB;
    using LinqToDB.Async;
    using LinqToDB.Data;
    using Poco;
    using Query.ArchiveKeyLookup;
    using Jube.Data.Repository.Models;

    public class CaseAgentReplayRepository(DbContext dbContext, int? tenantRegistryId = null)
    {
        public Task<int> CountPendingOrRunningAsync(CancellationToken token = default)
        {
            var pending = (short)CaseAgentReplayStatus.Pending;
            var running = (short)CaseAgentReplayStatus.Running;

            return dbContext.CaseAgentReplay.CountAsync(w => w.TenantRegistryId == tenantRegistryId
                                                             && (w.StatusId == pending || w.StatusId == running), token);
        }

        public Task InsertAsync(CaseAgentReplay model, CancellationToken token = default)
        {
            return dbContext.InsertAsync(model, token: token);
        }

        public Task<CaseAgentReplay> GetByGuidAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.CaseAgentReplay.FirstOrDefaultAsync(
                w => w.TenantRegistryId == tenantRegistryId && w.Guid == guid, token);
        }

        public Task<List<CaseAgentReplay>> GetOrderByIdDescAsync(int take, CancellationToken token = default)
        {
            return dbContext.CaseAgentReplay.Where(w => w.TenantRegistryId == tenantRegistryId)
                .OrderByDescending(o => o.Id).Take(take).ToListAsync(token);
        }

        public Task<List<CaseAgentReplay>> GetPendingOrderByIdAllTenantsAsync(int take, CancellationToken token = default)
        {
            var pending = (short)CaseAgentReplayStatus.Pending;

            return dbContext.CaseAgentReplay.Where(w => w.StatusId == pending).OrderBy(o => o.Id).Take(take)
                .ToListAsync(token);
        }

        public async Task<bool> ClaimAsync(Guid guid, CancellationToken token = default)
        {
            var pending = (short)CaseAgentReplayStatus.Pending;
            var running = (short)CaseAgentReplayStatus.Running;

            return await dbContext.CaseAgentReplay.Where(w => w.Guid == guid && w.StatusId == pending)
                .Set(s => s.StatusId, running).Set(s => s.StartedDate, DateTime.UtcNow)
                .UpdateAsync(token).ConfigureAwait(false) == 1;
        }

        public Task CompleteAsync(Guid guid, CaseAgentReplayStatus status, int selected, int scored, string modelName,
            string error, CancellationToken token = default)
        {
            var state = (short)status;

            return dbContext.CaseAgentReplay.Where(w => w.Guid == guid)
                .Set(s => s.StatusId, state).Set(s => s.CasesSelected, selected).Set(s => s.CasesScored, scored)
                .Set(s => s.ModelName, modelName).Set(s => s.Error, error)
                .Set(s => s.CompletedDate, DateTime.UtcNow).UpdateAsync(token);
        }

        public Task InsertResultAsync(CaseAgentReplayResult result, CancellationToken token = default)
        {
            return dbContext.InsertAsync(result, token: token);
        }
    }
}
