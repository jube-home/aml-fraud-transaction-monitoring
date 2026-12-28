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

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Query.Models;
using LinqToDB.Async;

namespace Jube.Data.Query.GetAskJoobyRunMonitorToolCallQuery
{
    public class GetAskJoobyRunMonitorToolCallQuery(DbContext dbContext)
    {
        public Task<AskJoobyRunMonitorTurnToolCallDto> ExecuteAsync(int toolCallId,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyToolCall.Where(w => w.Id == toolCallId && w.AskJoobyRunId != null)
                .Select(s => new AskJoobyRunMonitorTurnToolCallDto
                {
                    Id = s.Id,
                    // codeql[cs/dereferenced-value-may-be-null]
                    RunId = (int)s.AskJoobyRunId,
                    ToolName = s.ToolName,
                    Arguments = s.Arguments,
                    Result = s.Result,
                    StatusId = s.StatusId,
                    DurationMs = s.DurationMs,
                    CreatedDate = s.CreatedDate
                })
                .FirstOrDefaultAsync(token);
        }
    }
}