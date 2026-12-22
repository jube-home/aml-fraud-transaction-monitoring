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
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class AskJoobyToolCallRepository(DbContext dbContext)
    {
        public async Task<AskJoobyToolCall> InsertAsync(AskJoobyToolCall model, CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task CompleteAsync(int id, string result, byte statusId, long durationMs,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyToolCall
                .Where(w => w.Id == id)
                .Set(s => s.Result, result)
                .Set(s => s.StatusId, statusId)
                .Set(s => s.DurationMs, durationMs)
                .UpdateAsync(token);
        }

        public Task<List<AskJoobyToolCall>> ListByRunIdsAsync(IReadOnlyCollection<int> runIds,
            CancellationToken token = default)
        {
            if (runIds.Count == 0)
            {
                return Task.FromResult(new List<AskJoobyToolCall>());
            }

            return dbContext.AskJoobyToolCall
                .Where(w => w.AskJoobyRunId.HasValue && runIds.Contains(w.AskJoobyRunId.Value))
                .OrderBy(o => o.Id)
                .ToListAsync(token);
        }
    }
}