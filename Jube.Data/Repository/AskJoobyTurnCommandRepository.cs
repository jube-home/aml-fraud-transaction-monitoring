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
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class AskJoobyTurnCommandRepository(DbContext dbContext)
    {
        public async Task<AskJoobyTurnCommand> InsertAsync(AskJoobyTurnCommand model,
            CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;
            model.Deleted = 0;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task<List<AskJoobyTurnCommand>> GetByAskJoobyConversationIdOrderByIdPendingOnlyAsync(int conversationId,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyTurnCommand
                .Where(w => w.AskJoobyConversationId == conversationId && w.ConsumedDate == null && w.Deleted == 0)
                .OrderBy(o => o.Id)
                .ToListAsync(token);
        }

        public async Task<bool> TryConsumeAsync(int id, CancellationToken token = default)
        {
            var rows = await dbContext.AskJoobyTurnCommand
                .Where(w => w.Id == id && w.ConsumedDate == null)
                .Set(s => s.ConsumedDate, Sql.CurrentTimestampUtc)
                .UpdateAsync(token).ConfigureAwait(false);

            return rows == 1;
        }

        public Task<int> ConsumePendingAsync(int conversationId, CancellationToken token = default)
        {
            return dbContext.AskJoobyTurnCommand
                .Where(w => w.AskJoobyConversationId == conversationId && w.ConsumedDate == null)
                .Set(s => s.ConsumedDate, Sql.CurrentTimestampUtc)
                .UpdateAsync(token);
        }
    }
}