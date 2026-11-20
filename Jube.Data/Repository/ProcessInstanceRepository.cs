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
using Jube.Data.Concurrency;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class ProcessInstanceRepository(DbContext dbContext, int tenantRegistryId)
    {
        public Task<ProcessInstance> GetByIdAsync(long id, CancellationToken token = default)
        {
            return dbContext.ProcessInstance
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId)
                .FirstOrDefaultAsync(token);
        }

        public Task<ProcessInstance> GetByEngineInstanceIdAsync(string engineInstanceId,
            CancellationToken token = default)
        {
            return dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.EngineInstanceId == engineInstanceId)
                .FirstOrDefaultAsync(token);
        }

        public Task<ProcessInstance> GetByDedupKeyAsync(string dedupKey, CancellationToken token = default)
        {
            return dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.DedupKey == dedupKey)
                .FirstOrDefaultAsync(token);
        }

        public async Task<ProcessInstance> TryInsertAsync(ProcessInstance model, CancellationToken token = default)
        {
            model.Guid = Guid.NewGuid();
            model.TenantRegistryId = tenantRegistryId;
            model.CreatedDate = DateTime.UtcNow;
            model.StateId = 1;
            model.WaitingOnKindId = 5;
            model.LastChangeDate = model.CreatedDate;
            model.MirroredDate = model.CreatedDate;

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

        public Task<int> SetEngineInstanceIdAsync(long id, string engineInstanceId, CancellationToken token = default)
        {
            return dbContext.ProcessInstance
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId)
                .Set(s => s.EngineInstanceId, engineInstanceId)
                .UpdateAsync(token);
        }

        public Task<int> AbandonUnconfirmedAsync(long id, string note, CancellationToken token = default)
        {
            return dbContext.ProcessInstance
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId && w.EngineInstanceId == null)
                .Set(s => s.DedupKey, s => s.DedupKey + ":abandoned:" + s.Id)
                .Set(s => s.StateId, (short)4)
                .Set(s => s.EndedDate, DateTime.UtcNow)
                .Set(s => s.EndedUser, s => s.StartedUser)
                .Set(s => s.EndedNote, note)
                .UpdateAsync(token);
        }

        public Task<List<ProcessInstance>> ListAsync(string businessKey, string definitionKey, int limit,
            CancellationToken token = default)
        {
            return dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenantRegistryId
                            && (businessKey == null || w.BusinessKey == businessKey)
                            && (definitionKey == null || w.DefinitionKey == definitionKey))
                .OrderByDescending(o => o.Id)
                .Take(limit)
                .ToListAsync(token);
        }

        public async Task<List<(string DefinitionKey, int Count, DateTime Last)>> SummariesAsync(
            CancellationToken token = default)
        {
            var rows = await dbContext.ProcessInstance.Where(w => w.TenantRegistryId == tenantRegistryId)
                .GroupBy(g => g.DefinitionKey)
                .Select(g => new { g.Key, Count = g.Count(), Last = g.Max(m => m.CreatedDate) })
                .ToListAsync(token);

            return [.. rows.Select(r => (r.Key, r.Count, r.Last))];
        }

        public Task<List<RunningInstancePolicy>> ListRunningWithPolicyAsync(
            string businessKey, CancellationToken token = default)
        {
            return (from i in dbContext.ProcessInstance
                    join h in dbContext.ProcessHook on i.HookId equals h.Id
                    from b in dbContext.ProcessBinding.Where(x => x.Id == h.BindingId).DefaultIfEmpty()
                    where i.TenantRegistryId == tenantRegistryId && i.BusinessKey == businessKey && i.StateId == 1
                          && i.EngineInstanceId != null && h.CompletionPolicyId != 0
                    select new RunningInstancePolicy
                    {
                        InstanceId = i.Id,
                        DefinitionKey = i.DefinitionKey,
                        BusinessKey = i.BusinessKey,
                        EngineInstanceId = i.EngineInstanceId,
                        Policy = h.CompletionPolicyId,
                        StatusGuid = b != null && b.EntityKindId == 3 ? b.EntityGuid : (Guid?)null
                    }).ToListAsync(token);
        }

        public async Task<Dictionary<string, string>> ListRunningForBusinessKeyAsync(
            string businessKey, CancellationToken token = default)
        {
            var rows = await dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.BusinessKey == businessKey && w.StateId == 1
                            && w.EngineInstanceId != null)
                .Select(s => new { s.EngineInstanceId, s.DefinitionKey })
                .ToListAsync(token);

            return rows.GroupBy(g => g.EngineInstanceId, StringComparer.Ordinal)
                .ToDictionary(k => k.Key, v => v.First().DefinitionKey, StringComparer.Ordinal);
        }

        public Task<int> MarkEndedAsync(long id, short state, string endedUser, string note,
            CancellationToken token = default)
        {
            return dbContext.ProcessInstance
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId && w.StateId == 1)
                .Set(s => s.StateId, state)
                .Set(s => s.EndedDate, DateTime.UtcNow)
                .Set(s => s.EndedUser, endedUser)
                .Set(s => s.EndedNote, note)
                .UpdateAsync(token);
        }

        public Task<List<ProcessInstance>> ListRunningForMirrorAsync(int limit, CancellationToken token = default)
        {
            return dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.StateId == 1 && w.EngineInstanceId != null)
                .OrderBy(o => o.MirroredDate == null ? 0 : 1)
                .ThenBy(o => o.MirroredDate)
                .Take(limit)
                .ToListAsync(token);
        }

        public Task<int> ApplyMirrorAsync(long id, ProcessInstanceMirrorValues values,
            CancellationToken token = default)
        {
            return dbContext.ProcessInstance
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId && w.StateId == 1)
                .Set(s => s.CurrentStepKey, values.CurrentStepKey)
                .Set(s => s.CurrentStepName, values.CurrentStepName)
                .Set(s => s.WaitingOnKindId, values.WaitingOnKindId)
                .Set(s => s.WaitingOnName, values.WaitingOnName)
                .Set(s => s.WaitingSince, values.WaitingSince)
                .Set(s => s.DueDate, values.DueDate)
                .Set(s => s.Overdue, values.Overdue)
                .Set(s => s.HasIncident, values.HasIncident)
                .Set(s => s.LastChangeDate, values.LastChangeDate)
                .Set(s => s.MirroredDate, values.MirroredDate)
                .UpdateAsync(token);
        }

        public Task<int> TouchMirroredAsync(IReadOnlyCollection<long> ids, DateTime mirroredDate,
            CancellationToken token = default)
        {
            return dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenantRegistryId && ids.Contains(w.Id))
                .Set(s => s.MirroredDate, mirroredDate)
                .UpdateAsync(token);
        }

        public Task<int> MarkEndedByEngineAsync(long id, short state, string outcome, DateTime endedDate,
            CancellationToken token = default)
        {
            return dbContext.ProcessInstance
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId && w.StateId == 1)
                .Set(s => s.StateId, state)
                .Set(s => s.EndedDate, endedDate)
                .Set(s => s.Outcome, outcome)
                .Set(s => s.WaitingOnKindId, (short?)5)
                .Set(s => s.WaitingOnName, (string)null)
                .Set(s => s.WaitingSince, (DateTime?)null)
                .Set(s => s.DueDate, (DateTime?)null)
                .Set(s => s.Overdue, false)
                .Set(s => s.LastChangeDate, endedDate)
                .Set(s => s.MirroredDate, endedDate)
                .UpdateAsync(token);
        }

        public async Task<HashSet<string>> ListFailedStepInstancesAsync(IReadOnlyCollection<string> engineInstanceIds,
            CancellationToken token = default)
        {
            var found = await dbContext.ProcessStepLedger
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.StatusId == 4
                                                                   && engineInstanceIds.Contains(w.ProcessInstanceId))
                .Select(s => s.ProcessInstanceId).Distinct().ToListAsync(token);

            return [.. found];
        }

        public Task<int> CountStartedSinceAsync(int hookId, DateTime since, CancellationToken token = default)
        {
            return dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.HookId == hookId && w.CreatedDate >= since)
                .CountAsync(token);
        }

        public Task<int> CountManualStartedSinceAsync(string definitionKey, DateTime since,
            CancellationToken token = default)
        {
            return dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.HookId == null
                                                                   && w.DefinitionKey == definitionKey
                                                                   && w.CreatedDate >= since)
                .CountAsync(token);
        }

        public Task<int> CountRunningAsync(string definitionKey, CancellationToken token = default)
        {
            return dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.DefinitionKey == definitionKey
                                                                   && w.StateId == 1)
                .CountAsync(token);
        }
    }
}
