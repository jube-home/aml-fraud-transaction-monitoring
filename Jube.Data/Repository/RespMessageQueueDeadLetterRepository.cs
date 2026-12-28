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
    using LinqToDB;
    using LinqToDB.Async;
    using LinqToDB.Data;
    using Poco;

    public class RespMessageQueueDeadLetterRepository(DbContext dbContext)
    {
        public Task BulkCopyAsync(List<RespMessageQueueDeadLetter> models, CancellationToken token = default)
        {
            return dbContext.BulkCopyAsync(models, token);
        }

        public Task<List<Guid>> ListDeadLetterGuidsAsync(int tenantRegistryId, Guid? entityAnalysisModelGuid,
            short queueId, short? reasonId, DateTime from, DateTime to, CancellationToken token = default)
        {
            var query = dbContext.GetTable<RespMessageQueueDeadLetter>()
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.QueueId == queueId &&
                            w.CreatedDate >= from && w.CreatedDate <= to && w.DeadLetterGuid != null &&
                            w.ReplayedDate == null);

            query = entityAnalysisModelGuid.HasValue
                // codeql[cs/dereferenced-value-may-be-null]
                ? query.Where(w => w.EntityAnalysisModelGuid == entityAnalysisModelGuid.Value)
                : query.Where(w => w.EntityAnalysisModelGuid == null);

            if (reasonId is { } reasonIdValue)
            {
                query = query.Where(w => w.ReasonId == reasonIdValue);
            }

            return query.OrderBy(o => o.CreatedDate).ThenBy(o => o.DeadLetterGuid)
                // codeql[cs/dereferenced-value-may-be-null]
                .Select(s => s.DeadLetterGuid.Value)
                .ToListAsync(token);
        }

        public Task<List<RespMessageQueueDeadLetter>> ListByDeadLetterGuidsAsync(Guid[] deadLetterGuids,
            CancellationToken token = default)
        {
            return dbContext.GetTable<RespMessageQueueDeadLetter>()
                // codeql[cs/dereferenced-value-may-be-null]
                .Where(w => deadLetterGuids.Contains(w.DeadLetterGuid.Value))
                .OrderBy(o => o.CreatedDate).ThenBy(o => o.DeadLetterGuid)
                .ToListAsync(token);
        }

        public Task<int> MarkReplayedAsync(Guid[] deadLetterGuids, DateTime replayedDate,
            CancellationToken token = default)
        {
            return dbContext.GetTable<RespMessageQueueDeadLetter>()
                // codeql[cs/dereferenced-value-may-be-null]
                .Where(w => deadLetterGuids.Contains(w.DeadLetterGuid.Value) && w.ReplayedDate == null)
                .Set(s => s.ReplayedDate, replayedDate)
                .UpdateAsync(token);
        }
    }
}