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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Repository.Models;
using Jube.Process.Abstractions.Models;
using LinqToDB.Async;

namespace Jube.Data.Query.GetProcessEventRecordedQuery
{
    public class GetProcessEventRecordedQuery(DbContext dbContext)
    {
        public Task<bool> ExecuteAsync(int tenantRegistryId, ProcessEventKind kind, string businessKey,
            Guid correlationId, CancellationToken token = default)
        {
            var eventKindId = (short)kind;
            const short recorded = (short)ProcessEmissionStatus.Recorded;

            return (from emission in dbContext.ProcessEmission
                    join outbox in dbContext.ProcessOutbox on emission.OutboxId equals outbox.Id
                    where emission.TenantRegistryId == tenantRegistryId
                          && emission.BusinessKey == businessKey
                          && emission.EventKindId == eventKindId
                          && emission.StatusId == recorded
                          && outbox.CorrelationId == correlationId
                    select emission.Id)
                .AnyAsync(token);
        }
    }
}
