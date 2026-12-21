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
using Jube.Data.Helpers;
using Jube.Data.Context;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class ProcessDecisionLogRepository(DbContext dbContext, int tenantRegistryId)
    {
        public async Task<ProcessDecisionLog> TryInsertAsync(ProcessDecisionLog model,
            CancellationToken token = default)
        {
            model.TenantRegistryId = tenantRegistryId;
            model.CreatedDate = DateTime.UtcNow;

            try
            {
                model.Id = await dbContext.InsertWithInt64IdentityAsync(model, token: token);

                return model;
            }
            catch (Exception ex) when (UniqueViolationCheck.Is(ex))
            {
                return null;
            }
        }

        public Task<ProcessDecisionLog> GetByEngineDecisionInstanceIdAsync(string engineDecisionInstanceId,
            CancellationToken token = default)
        {
            return dbContext.ProcessDecisionLog
                .Where(w => w.TenantRegistryId == tenantRegistryId
                            && w.EngineDecisionInstanceId == engineDecisionInstanceId
                            && (w.Deleted == 0 || w.Deleted == null))
                .FirstOrDefaultAsync(token);
        }

        public Task<List<ProcessDecisionLog>> ListByCaseIdAsync(int caseId, long? processInstanceId,
            string decisionKey, int limit, CancellationToken token = default)
        {
            return dbContext.ProcessDecisionLog
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.CaseId == caseId
                                                                   && (w.Deleted == 0 || w.Deleted == null)
                                                                   && (processInstanceId == null ||
                                                                       w.ProcessInstanceId == processInstanceId)
                                                                   && (decisionKey == null ||
                                                                       w.DecisionKey == decisionKey))
                .OrderByDescending(o => o.EvaluatedDate).ThenByDescending(o => o.Id)
                .Take(limit)
                .ToListAsync(token);
        }

        public Task<int> MarkEngineDeletedAsync(long id, CancellationToken token = default)
        {
            return dbContext.ProcessDecisionLog
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId &&
                            (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.EngineDeletedDate, DateTime.UtcNow)
                .Set(s => s.EngineDeleteReason, (string)null)
                .UpdateAsync(token);
        }

        public Task<int> RecordEngineDeleteFailureAsync(long id, int attempts, string reason,
            CancellationToken token = default)
        {
            return dbContext.ProcessDecisionLog
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId &&
                            (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.EngineDeleteAttempts, attempts)
                .Set(s => s.EngineDeleteReason, reason)
                .Set(s => s.EngineDeleteLastAttemptDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<int> CountOutstandingAsync(CancellationToken token = default)
        {
            return dbContext.ProcessDecisionLog
                .Where(w => w.TenantRegistryId == tenantRegistryId && (w.Deleted == 0 || w.Deleted == null)
                                                                   && w.EngineDecisionInstanceId != null &&
                                                                   w.EngineDeletedDate == null)
                .CountAsync(token);
        }

        public Task<int> CountExhaustedAsync(int maximumAttempts, CancellationToken token = default)
        {
            return dbContext.ProcessDecisionLog
                .Where(w => w.TenantRegistryId == tenantRegistryId && (w.Deleted == 0 || w.Deleted == null)
                                                                   && w.EngineDecisionInstanceId != null &&
                                                                   w.EngineDeletedDate == null
                                                                   && w.EngineDeleteAttempts >= maximumAttempts)
                .CountAsync(token);
        }
    }
}