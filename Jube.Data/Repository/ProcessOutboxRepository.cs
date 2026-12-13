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
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class ProcessOutboxRepository(DbContext dbContext, int? tenantRegistryId = null)
    {
        public async Task<long> InsertAsync(ProcessOutbox model, CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;
            model.NextAttemptDate = model.CreatedDate;
            model.StatusId = (short)ProcessOutboxStatus.Pending;
            model.Attempts = 0;
            model.Id = await dbContext.InsertWithInt64IdentityAsync(model, token: token);

            return model.Id;
        }

        public async Task<List<ProcessOutbox>> ClaimBatchAsync(int limit, TimeSpan lease,
            CancellationToken token = default)
        {
            var now = DateTime.UtcNow;
            const short pending = (short)ProcessOutboxStatus.Pending;
            const short processing = (short)ProcessOutboxStatus.Processing;

            var candidates = await dbContext.ProcessOutbox
                .Where(w => (w.StatusId == pending && w.NextAttemptDate <= now)
                            || (w.StatusId == processing && w.LockedUntilDate < now))
                .OrderBy(o => o.Id)
                .Take(limit)
                .Select(s => new { s.Id, s.StatusId })
                .ToListAsync(token);

            var claimed = new List<long>();
            var lockedUntil = now.Add(lease);

            foreach (var candidate in candidates)
            {
                var id = candidate.Id;
                var from = candidate.StatusId;

                var updated = await dbContext.ProcessOutbox
                    .Where(w => w.Id == id && w.StatusId == from
                                           && (w.StatusId == pending || w.LockedUntilDate < now))
                    .Set(s => s.StatusId, processing)
                    .Set(s => s.LockedUntilDate, lockedUntil)
                    .UpdateAsync(token);

                if (updated == 1)
                {
                    claimed.Add(id);
                }
            }

            if (claimed.Count == 0)
            {
                return [];
            }

            return await dbContext.ProcessOutbox.Where(w => claimed.Contains(w.Id)).OrderBy(o => o.Id)
                .ToListAsync(token);
        }

        public Task<int> CompleteAsync(long id, DateTime? lockedUntil, int hooksMatched, int hooksFired,
            CancellationToken token = default)
        {
            const short done = (short)ProcessOutboxStatus.Done;
            const short processing = (short)ProcessOutboxStatus.Processing;

            return dbContext.ProcessOutbox
                .Where(w => w.Id == id && w.StatusId == processing && w.LockedUntilDate == lockedUntil)
                .Set(s => s.StatusId, done)
                .Set(s => s.LockedUntilDate, (DateTime?)null)
                .Set(s => s.CompletedDate, DateTime.UtcNow)
                .Set(s => s.HooksMatched, hooksMatched)
                .Set(s => s.HooksFired, hooksFired)
                .Set(s => s.ReasonCode, (string)null)
                .UpdateAsync(token);
        }

        public Task<int> RetryAsync(long id, DateTime? lockedUntil, int attempts, DateTime nextAttempt,
            string reasonCode, CancellationToken token = default)
        {
            const short pending = (short)ProcessOutboxStatus.Pending;
            const short processing = (short)ProcessOutboxStatus.Processing;

            return dbContext.ProcessOutbox
                .Where(w => w.Id == id && w.StatusId == processing && w.LockedUntilDate == lockedUntil)
                .Set(s => s.StatusId, pending)
                .Set(s => s.Attempts, attempts)
                .Set(s => s.NextAttemptDate, nextAttempt)
                .Set(s => s.LockedUntilDate, (DateTime?)null)
                .Set(s => s.ReasonCode, reasonCode)
                .UpdateAsync(token);
        }

        public Task<int> KillAsync(long id, DateTime? lockedUntil, int attempts, string reasonCode,
            CancellationToken token = default)
        {
            const short dead = (short)ProcessOutboxStatus.Dead;
            const short processing = (short)ProcessOutboxStatus.Processing;

            return dbContext.ProcessOutbox
                .Where(w => w.Id == id && w.StatusId == processing && w.LockedUntilDate == lockedUntil)
                .Set(s => s.StatusId, dead)
                .Set(s => s.Attempts, attempts)
                .Set(s => s.LockedUntilDate, (DateTime?)null)
                .Set(s => s.CompletedDate, DateTime.UtcNow)
                .Set(s => s.ReasonCode, reasonCode)
                .UpdateAsync(token);
        }

        public Task<int> RequeueDeadAsync(long id, CancellationToken token = default)
        {
            const short dead = (short)ProcessOutboxStatus.Dead;
            const short pending = (short)ProcessOutboxStatus.Pending;

            return dbContext.ProcessOutbox
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId && w.StatusId == dead)
                .Set(s => s.StatusId, pending)
                .Set(s => s.Attempts, 0)
                .Set(s => s.NextAttemptDate, DateTime.UtcNow)
                .Set(s => s.CompletedDate, (DateTime?)null)
                .UpdateAsync(token);
        }

        public async Task<Dictionary<short, int>> CountByStatusAsync(CancellationToken token = default)
        {
            var rows = await dbContext.ProcessOutbox.Where(w => w.TenantRegistryId == tenantRegistryId)
                .GroupBy(g => g.StatusId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(token);

            return rows.ToDictionary(r => r.Key, r => r.Count);
        }

        public Task<DateTime?> GetOldestPendingCreatedDateAsync(CancellationToken token = default)
        {
            const short pending = (short)ProcessOutboxStatus.Pending;

            return dbContext.ProcessOutbox.Where(w => w.TenantRegistryId == tenantRegistryId && w.StatusId == pending)
                .OrderBy(o => o.CreatedDate).Select(s => (DateTime?)s.CreatedDate).FirstOrDefaultAsync(token);
        }

        public Task<List<ProcessOutbox>> GetByStatusIdOrderByIdDescAsync(short? statusId, int limit,
            CancellationToken token = default)
        {
            return dbContext.ProcessOutbox
                .Where(w => w.TenantRegistryId == tenantRegistryId && (statusId == null || w.StatusId == statusId))
                .OrderByDescending(o => o.Id)
                .Take(limit)
                .ToListAsync(token);
        }
    }
}