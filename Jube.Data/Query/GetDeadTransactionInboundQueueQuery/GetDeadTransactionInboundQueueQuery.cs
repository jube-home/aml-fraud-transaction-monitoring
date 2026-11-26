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

namespace Jube.Data.Query.GetDeadTransactionInboundQueueQuery
{
    public class GetDeadTransactionInboundQueueQuery(DbContext dbContext, int tenantRegistryId)
    {
        public Task<List<TransactionInboundQueue>> ExecuteAsync(int take,
            CancellationToken token = default)
        {
            var dead = (short)TransactionInboundQueueStatus.Dead;

            return (from q in dbContext.TransactionInboundQueue
                    join m in dbContext.EntityAnalysisModel on q.EntityAnalysisModelGuid equals m.Guid
                    where q.StatusId == dead && m.TenantRegistryId == tenantRegistryId
                                             && (m.Deleted == 0 || m.Deleted == null)
                    orderby q.Id
                    select new TransactionInboundQueue
                    {
                        Id = q.Id,
                        EntityAnalysisModelGuid = q.EntityAnalysisModelGuid,
                        StatusId = q.StatusId,
                        Attempts = q.Attempts,
                        LastError = q.LastError,
                        EnqueuedBy = q.EnqueuedBy,
                        CreatedDate = q.CreatedDate,
                        AvailableDate = q.AvailableDate
                    }).Take(take).ToListAsync(token);
        }
    }
}
