/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Dto.Options;
using LinqToDB;
using LinqToDB.Async;
using Npgsql;

namespace Jube.Data.Repository
{
    public class CaseDecisionRequestRepository(DbContext dbContext, string userName)
    {
        private readonly int? tenantRegistryId = dbContext.UserInTenant.Where(w => w.User == userName)
            .Select(s => s.TenantRegistryId).FirstOrDefault();

        private IQueryable<CaseDecisionRequest> Visible()
        {
            return dbContext.CaseDecisionRequest.Where(w
                => tenantRegistryId.HasValue
                   && w.TenantRegistryId == tenantRegistryId
                   && dbContext.Case.VisibleInLiveWorkflowTo(dbContext, userName).Any(c => c.Id == w.CaseId));
        }

        public Task<CaseDecisionRequest> GetByIdAsync(long id, CancellationToken token = default)
        {
            return Visible().FirstOrDefaultAsync(w => w.Id == id, token);
        }

        public Task<CaseDecisionRequest> GetByIdTenantRegistryIdAsync(long id, int tenant,
            CancellationToken token = default)
        {
            return dbContext.CaseDecisionRequest.Where(w => w.Id == id && w.TenantRegistryId == tenant)
                .FirstOrDefaultAsync(token);
        }

        public Task<List<CaseDecisionRequest>> ListAsync(int? caseId, short? stateId, short? kindId, int limit,
            CancellationToken token = default)
        {
            return Visible()
                .Where(w => (caseId == null || w.CaseId == caseId)
                            && (stateId == null || w.StateId == stateId)
                            && (kindId == null || w.KindId == kindId))
                .OrderByDescending(o => o.Id)
                .Take(limit)
                .ToListAsync(token);
        }

        public Task<List<CaseDecisionRequest>> GetPendingOrderByCreatedDateAsync(int limit,
            CancellationToken token = default)
        {
            const short pending = (short)CaseDecisionState.Pending;

            return Visible()
                .Where(w => w.StateId == pending)
                .OrderBy(o => o.CreatedDate)
                .Take(limit)
                .ToListAsync(token);
        }

        public async Task<CaseDecisionRequest> InsertPendingAsync(CaseDecisionRequest model,
            CancellationToken token = default)
        {
            model.Guid = Guid.NewGuid();
            model.StateId = (short)CaseDecisionState.Pending;
            model.CreatedDate = DateTime.UtcNow;

            try
            {
                model.Id = await dbContext.InsertWithInt64IdentityAsync(model, token: token).ConfigureAwait(false);
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                return null;
            }

            return model;
        }

        public async Task<bool> TransitionAsync(long id, CaseDecisionState to, string decidedUser, string reason,
            string errorCode, CancellationToken token = default)
        {
            const short pending = (short)CaseDecisionState.Pending;
            var now = DateTime.UtcNow;

            var changed = await dbContext.CaseDecisionRequest
                .Where(w => w.Id == id && w.StateId == pending)
                .Set(s => s.StateId, (short)to)
                .Set(s => s.DecidedUser, decidedUser)
                .Set(s => s.DecidedDate, now)
                .Set(s => s.DecisionReason, reason)
                .Set(s => s.ErrorCode, errorCode)
                .Set(s => s.UpdatedDate, now)
                .UpdateAsync(token).ConfigureAwait(false);

            return changed == 1;
        }

        public Task AttachInstanceAsync(long id, long processInstanceId, CancellationToken token = default)
        {
            return dbContext.CaseDecisionRequest.Where(w => w.Id == id && w.ProcessInstanceId == null)
                .Set(s => s.ProcessInstanceId, processInstanceId)
                .Set(s => s.UpdatedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<CaseDecisionRequest> GetLastByCaseIdKindIdStateIdAsync(int caseId, short kindId, short stateId,
            CancellationToken token = default)
        {
            return dbContext.CaseDecisionRequest
                .Where(w => tenantRegistryId.HasValue && w.TenantRegistryId == tenantRegistryId
                                                      && w.CaseId == caseId && w.StateId == stateId
                                                      && w.KindId == kindId)
                .OrderByDescending(o => o.Id)
                .FirstOrDefaultAsync(token);
        }

        public Task<bool> ExistsByCaseIdStateIdAsync(int caseId, short stateId, CancellationToken token = default)
        {
            return dbContext.CaseDecisionRequest.AnyAsync(w => w.CaseId == caseId && w.StateId == stateId, token);
        }

        public Task<List<CaseDecisionRequest>> GetByStateIdExpiresDateOnOrBeforeOrderByExpiresDateAllTenantsAsync(
            short stateId, DateTime expiresDate, int take, CancellationToken token = default)
        {
            return dbContext.CaseDecisionRequest
                .Where(w => w.StateId == stateId && w.ExpiresDate != null && w.ExpiresDate <= expiresDate)
                .OrderBy(o => o.ExpiresDate)
                .Take(take)
                .ToListAsync(token);
        }

        public Task<CaseDecisionRequest> GetByProcessInstanceIdStateIdAsync(long processInstanceId, short stateId,
            CancellationToken token = default)
        {
            return dbContext.CaseDecisionRequest.FirstOrDefaultAsync(w => w.TenantRegistryId == tenantRegistryId
                                                                          && w.ProcessInstanceId == processInstanceId
                                                                          && w.StateId == stateId, token);
        }
    }
}