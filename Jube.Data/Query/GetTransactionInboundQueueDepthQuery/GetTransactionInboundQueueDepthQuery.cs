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
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;

namespace Jube.Data.Query.GetTransactionInboundQueueDepthQuery
{
    public class GetTransactionInboundQueueDepthQuery(DbContext dbContext, int tenantRegistryId)
    {
        public async Task<InboundQueueDepth> ExecuteAsync(CancellationToken token = default)
        {
            var rows = await (from q in dbContext.TransactionInboundQueue
                              join m in dbContext.EntityAnalysisModel on q.EntityAnalysisModelGuid equals m.Guid
                              where m.TenantRegistryId == tenantRegistryId && (m.Deleted == 0 || m.Deleted == null)
                              group q by q.StatusId
                    into g
                              select new { Status = g.Key, Count = g.Count() }).ToListAsync(token).ConfigureAwait(false);

            int Count(TransactionInboundQueueStatus status) =>
                rows.FirstOrDefault(r => r.Status == (short)status)?.Count ?? 0;

            return new InboundQueueDepth(Count(TransactionInboundQueueStatus.Pending),
                Count(TransactionInboundQueueStatus.Processing), Count(TransactionInboundQueueStatus.Dead));
        }
    }
}
