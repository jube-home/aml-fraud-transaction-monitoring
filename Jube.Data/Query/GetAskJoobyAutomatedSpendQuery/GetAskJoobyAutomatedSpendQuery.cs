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
using LinqToDB.Async;

namespace Jube.Data.Query.GetAskJoobyAutomatedSpendQuery
{
    public class GetAskJoobyAutomatedSpendQuery(DbContext dbContext)
    {
        public async Task<GetAskJoobyAutomatedSpendQueryDto> ExecuteAsync(int tenantRegistryId, byte originId,
            DateTime since, CancellationToken token = default)
        {
            var tokens = await (from call in dbContext.AskJoobyModelCall
                    join run in dbContext.AskJoobyRun on call.AskJoobyRunId equals run.Id
                    join conversation in dbContext.AskJoobyConversation
                        on run.AskJoobyConversationId equals conversation.Id
                    where conversation.TenantRegistryId == tenantRegistryId
                          && conversation.OriginId == originId
                          && call.CreatedDate >= since
                    group call by 1
                    into totals
                    select new
                    {
                        Input = totals.Sum(s => (long?)s.InputTokens),
                        Cached = totals.Sum(s => (long?)s.CachedInputTokens),
                        Output = totals.Sum(s => (long?)s.OutputTokens)
                    }).FirstOrDefaultAsync(token).ConfigureAwait(false);

            var costs = await (from cost in dbContext.AskJoobyTurnCost
                    join run in dbContext.AskJoobyRun on cost.AskJoobyRunId equals run.Id
                    join conversation in dbContext.AskJoobyConversation
                        on run.AskJoobyConversationId equals conversation.Id
                    where conversation.TenantRegistryId == tenantRegistryId
                          && conversation.OriginId == originId
                          && cost.CreatedDate >= since
                          && cost.TotalCost != null
                    group cost by 1
                    into totals
                    select new
                    {
                        Cost = totals.Sum(s => s.TotalCost),
                        Turns = totals.Count()
                    }).FirstOrDefaultAsync(token).ConfigureAwait(false);

            return new GetAskJoobyAutomatedSpendQueryDto
            {
                InputTokens = tokens?.Input ?? 0,
                CachedInputTokens = tokens?.Cached ?? 0,
                OutputTokens = tokens?.Output ?? 0,
                Cost = costs?.Cost ?? 0,
                CostedTurns = costs?.Turns ?? 0
            };
        }
    }
}
