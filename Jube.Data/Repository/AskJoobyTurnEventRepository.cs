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
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class AskJoobyTurnEventRepository(DbContext dbContext)
    {
        public async Task InsertAsync(int? tenantRegistryId, int rootRunId, AskJoobyTurnEventKind kind,
            string detailJson, string createdUser, CancellationToken token = default)
        {
            await dbContext.InsertAsync(new AskJoobyTurnEvent
            {
                TenantRegistryId = tenantRegistryId,
                AskJoobyRunId = rootRunId,
                KindId = (short)kind,
                DetailJson = detailJson,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = createdUser,
                Deleted = 0
            }, token: token).ConfigureAwait(false);
        }

        public Task<List<AskJoobyTurnEvent>> ListByRunsAsync(IReadOnlyCollection<int> rootRunIds,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyTurnEvent
                .Where(w => rootRunIds.Contains(w.AskJoobyRunId) && w.Deleted == 0)
                .OrderBy(o => o.Id)
                .ToListAsync(token);
        }
    }
}
