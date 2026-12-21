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
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class ProcessStepLedgerRepository(DbContext dbContext, int? tenantRegistryId = null)
    {
        public Task<ProcessStepLedger> GetByExternalTaskIdAsync(string externalTaskId,
            CancellationToken token = default)
        {
            return dbContext.ProcessStepLedger
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.ExternalTaskId == externalTaskId)
                .FirstOrDefaultAsync(token);
        }

        public async Task<ProcessStepLedger> TryBeginAsync(ProcessStepLedger model, CancellationToken token = default)
        {
            model.StatusId = (short)ProcessStepStatus.Running;
            model.Attempts = 1;
            model.StartedDate = DateTime.UtcNow;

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

        public Task<int> ResumeAsync(long id, string workerId, CancellationToken token = default)
        {
            const short failed = (short)ProcessStepStatus.Failed;
            const short running = (short)ProcessStepStatus.Running;

            return dbContext.ProcessStepLedger.Where(w => w.TenantRegistryId == tenantRegistryId
                                                          && w.Id == id && w.StatusId == failed)
                .Set(s => s.StatusId, running)
                .Set(s => s.Attempts, s => s.Attempts + 1)
                .Set(s => s.WorkerId, workerId)
                .Set(s => s.StartedDate, DateTime.UtcNow)
                .Set(s => s.FinishedDate, (DateTime?)null)
                .UpdateAsync(token);
        }

        public Task<int> UpdateOutcomeAsync(long id, ProcessStepStatus status, string resultJson, string errorCode,
            string message, CancellationToken token = default)
        {
            var statusId = (short)status;

            return dbContext.ProcessStepLedger.Where(w => w.TenantRegistryId == tenantRegistryId
                                                          && w.Id == id)
                .Set(s => s.StatusId, statusId)
                .Set(s => s.ResultJson, resultJson)
                .Set(s => s.ErrorCode, errorCode)
                .Set(s => s.Message, message)
                .Set(s => s.FinishedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<int> MarkAcknowledgedAsync(long id, CancellationToken token = default)
        {
            return dbContext.ProcessStepLedger.Where(w => w.TenantRegistryId == tenantRegistryId
                                                          && w.Id == id)
                .Set(s => s.AcknowledgedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public async Task<ProcessStepLedgerSummary> GetSummarySinceAsync(DateTime since,
            CancellationToken token = default)
        {
            var recent = await dbContext.ProcessStepLedger
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.StartedDate >= since)
                .GroupBy(g => g.StatusId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(token);

            const short running = (short)ProcessStepStatus.Running;

            var runningCount = await dbContext.ProcessStepLedger
                .CountAsync(w => w.TenantRegistryId == tenantRegistryId && w.StatusId == running, token);

            var unacknowledged = await dbContext.ProcessStepLedger
                .CountAsync(w => w.TenantRegistryId == tenantRegistryId && w.StatusId != running
                                                                        && w.AcknowledgedDate == null, token);

            return new ProcessStepLedgerSummary(recent.ToDictionary(r => r.Key, r => r.Count), runningCount,
                unacknowledged);
        }

        public Task<List<ProcessStepLedger>> GetByProcessInstanceIdOrderByIdDescAsync(string processInstanceId,
            int limit, CancellationToken token = default)
        {
            return dbContext.ProcessStepLedger
                .Where(w => w.TenantRegistryId == tenantRegistryId
                            && (processInstanceId == null || w.ProcessInstanceId == processInstanceId))
                .OrderByDescending(o => o.Id)
                .Take(limit)
                .ToListAsync(token);
        }
    }
}