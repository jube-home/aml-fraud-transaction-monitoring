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
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Query.AskJoobyRunMonitorTurnFactsQuery
{
    public class AskJoobyRunMonitorTurnFactsQuery(DbContext dbContext)
    {
        public const int ExcerptCharacters = 400;
        public const int MaximumDepth = 16;

        public async Task<AskJoobyRunMonitorTurnFactsDto> ExecuteAsync(IReadOnlyCollection<int> rootRunIds,
            bool full, CancellationToken token = default)
        {
            var facts = new AskJoobyRunMonitorTurnFactsDto();

            if (rootRunIds.Count == 0)
            {
                return facts;
            }

            var rootOf = new Dictionary<int, int>();
            var current = rootRunIds.Distinct().ToList();

            foreach (var id in current)
            {
                rootOf[id] = id;
            }

            for (var level = 0; current.Count > 0 && level < MaximumDepth; level++)
            {
                var ids = current;

                var rows = await RunsAsync(w => ids.Contains(w.Id), level == 0, full, rootOf, token)
                    .ConfigureAwait(false);

                facts.Runs.AddRange(rows);

                var parents = rows.Select(r => r.Id).ToList();

                var children = await dbContext.AskJoobyRun
                    .Where(w => w.ParentAskJoobyRunId != null && parents.Contains(w.ParentAskJoobyRunId.Value))
                    .Select(s => new { s.Id, Parent = s.ParentAskJoobyRunId.Value })
                    .ToListAsync(token).ConfigureAwait(false);

                foreach (var child in children)
                {
                    rootOf[child.Id] = rootOf[child.Parent];
                }

                current = [.. children.Select(s => s.Id)];
            }

            var runIds = facts.Runs.Select(s => s.Id).ToList();

            facts.ToolCalls = await ToolCallsAsync(runIds, full, token).ConfigureAwait(false);

            facts.ModelCalls = await dbContext.AskJoobyModelCall
                .Where(w => w.AskJoobyRunId != null && runIds.Contains(w.AskJoobyRunId.Value))
                .OrderBy(o => o.Id)
                .Select(s => new AskJoobyRunMonitorTurnModelCallDto
                {
                    Id = s.Id,
                    RunId = s.AskJoobyRunId.Value,
                    InputTokens = s.InputTokens,
                    OutputTokens = s.OutputTokens,
                    CachedInputTokens = s.CachedInputTokens,
                    FinishReasonId = s.FinishReasonId,
                    DurationMs = s.DurationMs,
                    FirstChunkMs = s.FirstChunkMs,
                    CreatedDate = s.CreatedDate
                })
                .ToListAsync(token).ConfigureAwait(false);

            facts.Costs = await dbContext.AskJoobyTurnCost
                .Where(w => w.AskJoobyRunId != null && runIds.Contains(w.AskJoobyRunId.Value))
                .Select(s => new AskJoobyRunMonitorTurnCostDto { RunId = s.AskJoobyRunId.Value, TotalCost = s.TotalCost })
                .ToListAsync(token).ConfigureAwait(false);

            var routingIds = facts.Runs.Where(w => w.RoutingId != null).Select(s => s.RoutingId.Value).ToList();

            facts.Routings = await dbContext.AskJoobyRouting.Where(w => routingIds.Contains(w.Id))
                .Select(s => new AskJoobyRunMonitorTurnRoutingDto { Id = s.Id, Stage = s.Stage, AgentType = s.AgentType })
                .ToListAsync(token).ConfigureAwait(false);

            facts.GuardRejections = await GuardRejectionsAsync(facts.Runs, token).ConfigureAwait(false);

            var rootIds = facts.Runs.Where(w => w.ParentRunId == null).Select(s => s.Id).ToList();

            facts.Events = await dbContext.AskJoobyTurnEvent
                .Where(w => rootIds.Contains(w.AskJoobyRunId) && w.Deleted == 0)
                .OrderBy(o => o.Id)
                .Select(s => new AskJoobyRunMonitorTurnEventDto
                {
                    Id = s.Id,
                    RootRunId = s.AskJoobyRunId,
                    KindId = s.KindId,
                    DetailJson = s.DetailJson,
                    CreatedUser = s.CreatedUser,
                    CreatedDate = s.CreatedDate
                })
                .ToListAsync(token).ConfigureAwait(false);

            return facts;
        }

        public async Task<AskJoobyRunMonitorTurnToolCallDto> ToolCallAsync(int toolCallId,
            CancellationToken token = default)
        {
            return await dbContext.AskJoobyToolCall.Where(w => w.Id == toolCallId && w.AskJoobyRunId != null)
                .Select(s => new AskJoobyRunMonitorTurnToolCallDto
                {
                    Id = s.Id,
                    RunId = s.AskJoobyRunId.Value,
                    ToolName = s.ToolName,
                    Arguments = s.Arguments,
                    Result = s.Result,
                    StatusId = s.StatusId,
                    DurationMs = s.DurationMs,
                    CreatedDate = s.CreatedDate
                })
                .FirstOrDefaultAsync(token).ConfigureAwait(false);
        }

        private async Task<List<AskJoobyRunMonitorTurnRunDto>> RunsAsync(
            System.Linq.Expressions.Expression<Func<Poco.AskJoobyRun, bool>> predicate, bool roots, bool full,
            Dictionary<int, int> rootOf, CancellationToken token)
        {
            var query = dbContext.AskJoobyRun.Where(predicate).OrderBy(o => o.Id);

            var rows = full
                ? await query.Select(s => new AskJoobyRunMonitorTurnRunDto
                {
                    Id = s.Id,
                    ParentRunId = s.ParentAskJoobyRunId,
                    ConversationId = s.AskJoobyConversationId,
                    TenantRegistryId = s.TenantRegistryId,
                    AgentType = s.AgentType,
                    Depth = s.Depth,
                    StatusId = s.StatusId,
                    DurationMs = s.DurationMs,
                    CreatedDate = s.CreatedDate,
                    CreatedUser = s.CreatedUser,
                    StopReasonId = s.StopReasonId,
                    RoutingId = s.AskJoobyRoutingId,
                    SettingsStamp = s.SettingsStamp,
                    LastActivityDate = s.LastActivityDate,
                    StopRequestedDate = s.StopRequestedDate,
                    PlanAlignmentId = s.PlanAlignmentId,
                    PlanStepNumber = s.PlanStepNumber,
                    PeakHealthLevelId = s.PeakHealthLevelId,
                    PeakHealthEffortId = s.PeakHealthEffortId,
                    ProcessInstanceId = s.ProcessInstanceId,
                    Task = s.Task,
                    Result = s.Result
                }).ToListAsync(token).ConfigureAwait(false)
                : await query.Select(s => new AskJoobyRunMonitorTurnRunDto
                {
                    Id = s.Id,
                    ParentRunId = s.ParentAskJoobyRunId,
                    ConversationId = s.AskJoobyConversationId,
                    TenantRegistryId = s.TenantRegistryId,
                    AgentType = s.AgentType,
                    Depth = s.Depth,
                    StatusId = s.StatusId,
                    DurationMs = s.DurationMs,
                    CreatedDate = s.CreatedDate,
                    CreatedUser = s.CreatedUser,
                    StopReasonId = s.StopReasonId,
                    RoutingId = s.AskJoobyRoutingId,
                    SettingsStamp = s.SettingsStamp,
                    LastActivityDate = s.LastActivityDate,
                    StopRequestedDate = s.StopRequestedDate,
                    PlanAlignmentId = s.PlanAlignmentId,
                    PlanStepNumber = s.PlanStepNumber,
                    PeakHealthLevelId = s.PeakHealthLevelId,
                    PeakHealthEffortId = s.PeakHealthEffortId,
                    ProcessInstanceId = s.ProcessInstanceId,
                    Task = Sql.Left(s.Task, ExcerptCharacters),
                    Result = Sql.Left(s.Result, ExcerptCharacters)
                }).ToListAsync(token).ConfigureAwait(false);

            foreach (var row in rows)
            {
                row.RootRunId = roots ? row.Id : rootOf[row.ParentRunId!.Value];
                rootOf[row.Id] = row.RootRunId;
            }

            return rows;
        }

        private async Task<List<AskJoobyRunMonitorTurnToolCallDto>> ToolCallsAsync(IReadOnlyCollection<int> runIds,
            bool full, CancellationToken token)
        {
            var query = dbContext.AskJoobyToolCall
                .Where(w => w.AskJoobyRunId != null && runIds.Contains(w.AskJoobyRunId.Value))
                .OrderBy(o => o.Id);

            return full
                ? await query.Select(s => new AskJoobyRunMonitorTurnToolCallDto
                {
                    Id = s.Id,
                    RunId = s.AskJoobyRunId.Value,
                    ToolName = s.ToolName,
                    Arguments = s.Arguments,
                    Result = s.Result,
                    StatusId = s.StatusId,
                    DurationMs = s.DurationMs,
                    CreatedDate = s.CreatedDate
                }).ToListAsync(token).ConfigureAwait(false)
                : await query.Select(s => new AskJoobyRunMonitorTurnToolCallDto
                {
                    Id = s.Id,
                    RunId = s.AskJoobyRunId.Value,
                    ToolName = s.ToolName,
                    Arguments = s.Arguments,
                    StatusId = s.StatusId,
                    DurationMs = s.DurationMs,
                    CreatedDate = s.CreatedDate
                }).ToListAsync(token).ConfigureAwait(false);
        }

        private async Task<List<AskJoobyRunMonitorTurnGuardRejectionDto>> GuardRejectionsAsync(
            List<AskJoobyRunMonitorTurnRunDto> runs, CancellationToken token)
        {
            var roots = runs.Where(w => w.ParentRunId == null && w.ConversationId != null && w.CreatedDate != null)
                .ToList();

            if (roots.Count == 0)
            {
                return [];
            }

            var conversations = roots.Select(s => s.ConversationId.Value).Distinct().ToList();
            var earliest = roots.Min(m => m.CreatedDate.Value);

            var rows = await dbContext.AskJoobyAgentGuardRejection
                .Where(w => w.AskJoobyConversationId != null && conversations.Contains(w.AskJoobyConversationId.Value)
                                                              && w.CreatedDate >= earliest)
                .Select(s => new AskJoobyRunMonitorTurnGuardRejectionDto
                {
                    ConversationId = s.AskJoobyConversationId.Value,
                    RuleName = s.RuleName,
                    PipelineName = s.PipelineName,
                    CreatedDate = s.CreatedDate
                })
                .ToListAsync(token).ConfigureAwait(false);

            return rows;
        }
    }
}
