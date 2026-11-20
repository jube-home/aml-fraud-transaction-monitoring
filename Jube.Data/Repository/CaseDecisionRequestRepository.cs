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
                   && (w.Case.CaseWorkflow.Deleted == 0 || w.Case.CaseWorkflow.Deleted == null)
                   && (w.Case.CaseWorkflowStatus.Deleted == 0 || w.Case.CaseWorkflowStatus.Deleted == null)
                   && dbContext.CaseWorkflowRole
                       .Where(r => r.CaseWorkflowGuid == w.Case.CaseWorkflow.Guid
                                   && (r.Deleted == 0 || r.Deleted == null))
                       .Any(r => dbContext.RoleRegistry
                           .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                           .Any(rr => dbContext.UserRegistry
                               .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                   && dbContext.CaseWorkflowStatusRole
                       .Where(r => r.CaseWorkflowStatusGuid == w.Case.CaseWorkflowStatus.Guid
                                   && (r.Deleted == 0 || r.Deleted == null))
                       .Any(r => dbContext.RoleRegistry
                           .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                           .Any(rr => dbContext.UserRegistry
                               .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName))));
        }

        public Task<CaseDecisionRequest> GetByIdAsync(long id, CancellationToken token = default)
        {
            return Visible().FirstOrDefaultAsync(w => w.Id == id, token);
        }

        public Task<CaseDecisionRequest> GetForTenantAsync(long id, int tenant, CancellationToken token = default)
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

        public Task<List<CaseDecisionRequest>> ListPendingAsync(int limit, CancellationToken token = default)
        {
            var pending = (short)CaseDecisionState.Pending;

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
            var pending = (short)CaseDecisionState.Pending;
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
    }
}
