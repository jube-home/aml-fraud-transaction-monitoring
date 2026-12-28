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
using LinqToDB.Async;

namespace Jube.Data.Query.GetAskJoobyRecentToolCallsQuery
{
    public class GetAskJoobyRecentToolCallsQuery(DbContext dbContext)
    {
        public const int ResultStartLength = 80;

        public Task<List<GetAskJoobyRecentToolCallsQueryDto>> ExecuteAsync(int conversationId, int tenantRegistryId,
            string userName, DateTime since, CancellationToken token = default)
        {
            var owner = (userName ?? string.Empty).ToLowerInvariant();

            return (from call in dbContext.AskJoobyToolCall
                join run in dbContext.AskJoobyRun on call.AskJoobyRunId equals run.Id
                where run.AskJoobyConversationId == conversationId
                      && run.TenantRegistryId == tenantRegistryId
                      && run.CreatedUser != null && run.CreatedUser.ToLower() == owner
                      && call.CreatedDate >= since
                orderby call.Id
                select new GetAskJoobyRecentToolCallsQueryDto
                {
                    Id = call.Id,
                    ToolName = call.ToolName,
                    Arguments = call.Arguments,
                    ResultStart = call.Result == null ? null : call.Result.Substring(0, ResultStartLength),
                    // codeql[cs/dereferenced-value-may-be-null]
                    CreatedDate = (DateTime)call.CreatedDate
                }).ToListAsync(token);
        }
    }
}