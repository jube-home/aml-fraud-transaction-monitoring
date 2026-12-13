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
using Jube.Data.Query.GetAskJoobyGoldenRunFactsQuery.Models;
using LinqToDB.Async;

namespace Jube.Data.Query.GetAskJoobyGoldenRunFactsQuery
{
    public class GetAskJoobyGoldenRunFactsQuery(DbContext dbContext)
    {
        public async Task<GetAskJoobyGoldenRunFactsQueryDto> ExecuteAsync(int conversationId,
            CancellationToken token = default)
        {
            var dto = new GetAskJoobyGoldenRunFactsQueryDto
            {
                Runs = await dbContext.AskJoobyRun.Where(w => w.AskJoobyConversationId == conversationId)
                    .OrderBy(o => o.Id)
                    .Select(s => new GetAskJoobyGoldenRunFactsRunDto
                    {
                        Id = s.Id, ParentAskJoobyRunId = s.ParentAskJoobyRunId, AgentType = s.AgentType,
                        StopReasonId = s.StopReasonId, HealthLevelId = s.HealthLevelId,
                        HealthEffortId = s.HealthEffortId, PeakHealthLevelId = s.PeakHealthLevelId,
                        PeakHealthEffortId = s.PeakHealthEffortId, SettingsStamp = s.SettingsStamp
                    }).ToListAsync(token).ConfigureAwait(false)
            };

            var runIds = dto.Runs.Select(s => (int?)s.Id).ToList();

            dto.ToolCalls = await dbContext.AskJoobyToolCall.Where(w => runIds.Contains(w.AskJoobyRunId))
                .OrderBy(o => o.Id)
                .Select(s => new GetAskJoobyGoldenRunFactsToolCallDto { ToolName = s.ToolName, StatusId = s.StatusId })
                .ToListAsync(token).ConfigureAwait(false);

            var models = await dbContext.AskJoobyModelCall.Where(w => runIds.Contains(w.AskJoobyRunId))
                .Select(s => new { s.InputTokens, s.OutputTokens, s.DurationMs, s.FirstChunkMs })
                .ToListAsync(token).ConfigureAwait(false);

            dto.ModelCalls = models.Count;
            dto.InputTokens = models.Sum(s => (long)(s.InputTokens ?? 0));
            dto.OutputTokens = models.Sum(s => (long)(s.OutputTokens ?? 0));
            dto.DurationMs = models.Sum(s => s.DurationMs ?? 0);
            dto.FirstChunkMs = models.Sum(s => s.FirstChunkMs ?? 0);

            var allRunIds = dto.Runs.Select(s => s.Id).ToList();

            dto.TurnEventKindIds = await dbContext.AskJoobyTurnEvent.Where(w => allRunIds.Contains(w.AskJoobyRunId))
                .Select(s => s.KindId).ToListAsync(token).ConfigureAwait(false);

            dto.FirstRouting = await dbContext.AskJoobyRouting.Where(w => w.AskJoobyConversationId == conversationId)
                .OrderBy(o => o.Id)
                .Select(s => new GetAskJoobyGoldenRunFactsRoutingDto { Stage = s.Stage, AgentType = s.AgentType })
                .FirstOrDefaultAsync(token).ConfigureAwait(false);

            return dto;
        }
    }
}