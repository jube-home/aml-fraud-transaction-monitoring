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
using Jube.Data.Query.Models;

namespace Jube.Data.Query.GetAskJoobyRunMonitorTurnFactsQuery
{
    public class GetAskJoobyRunMonitorTurnFactsQuery(DbContext dbContext)
    {
        public const int ExcerptCharacters = 400;
        public const int MaximumDepth = 16;

        public async Task<GetAskJoobyRunMonitorTurnFactsQueryDto> ExecuteAsync(IReadOnlyCollection<int> rootRunIds,
            bool full, CancellationToken token = default)
        {
            var facts = new GetAskJoobyRunMonitorTurnFactsQueryDto();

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
                    // codeql[cs/dereferenced-value-may-be-null]
                    .Select(s => new { s.Id, Parent = (int)s.ParentAskJoobyRunId })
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
                .Select(s => new GetAskJoobyRunMonitorTurnFactsQueryModelCallDto
                {
                    Id = s.Id,
                    // codeql[cs/dereferenced-value-may-be-null]
                    RunId = (int)s.AskJoobyRunId,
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
                .Select(s => new GetAskJoobyRunMonitorTurnFactsQueryCostDto
                    // codeql[cs/dereferenced-value-may-be-null]
                    { RunId = (int)s.AskJoobyRunId, TotalCost = s.TotalCost })
                .ToListAsync(token).ConfigureAwait(false);

            var routingIds = facts.Runs.Where(w => w.RoutingId.HasValue).Select(s => s.RoutingId.GetValueOrDefault()).ToList();

            facts.Routings = await dbContext.AskJoobyRouting.Where(w => routingIds.Contains(w.Id))
                .Select(s => new GetAskJoobyRunMonitorTurnFactsQueryRoutingDto
                    { Id = s.Id, Stage = s.Stage, AgentType = s.AgentType })
                .ToListAsync(token).ConfigureAwait(false);

            facts.GuardRejections = await GuardRejectionsAsync(facts.Runs, token).ConfigureAwait(false);

            var rootIds = facts.Runs.Where(w => w.ParentRunId == null).Select(s => s.Id).ToList();

            facts.Events = await dbContext.AskJoobyTurnEvent
                .Where(w => rootIds.Contains(w.AskJoobyRunId) && w.Deleted == 0)
                .OrderBy(o => o.Id)
                .Select(s => new GetAskJoobyRunMonitorTurnFactsQueryEventDto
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

        private async Task<List<GetAskJoobyRunMonitorTurnFactsQueryRunDto>> RunsAsync(
            System.Linq.Expressions.Expression<Func<Poco.AskJoobyRun, bool>> predicate, bool roots, bool full,
            Dictionary<int, int> rootOf, CancellationToken token)
        {
            var query = dbContext.AskJoobyRun.Where(predicate).OrderBy(o => o.Id);

            var rows = full
                ? await query.Select(s => new GetAskJoobyRunMonitorTurnFactsQueryRunDto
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
                    PromptAdditionsHash = s.PromptAdditionsHash,
                    LastActivityDate = s.LastActivityDate,
                    StopRequestedDate = s.StopRequestedDate,
                    PlanAlignmentId = s.PlanAlignmentId,
                    PlanStepNumber = s.PlanStepNumber,
                    PeakHealthLevelId = s.PeakHealthLevelId,
                    PeakHealthEffortId = s.PeakHealthEffortId,
                    ProcessInstanceId = s.ProcessInstanceId,
                    ResumeFromRunId = s.ResumeFromRunId,
                    Task = s.Task,
                    Result = s.Result
                }).ToListAsync(token).ConfigureAwait(false)
                : await query.Select(s => new GetAskJoobyRunMonitorTurnFactsQueryRunDto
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
                    PromptAdditionsHash = s.PromptAdditionsHash,
                    LastActivityDate = s.LastActivityDate,
                    StopRequestedDate = s.StopRequestedDate,
                    PlanAlignmentId = s.PlanAlignmentId,
                    PlanStepNumber = s.PlanStepNumber,
                    PeakHealthLevelId = s.PeakHealthLevelId,
                    PeakHealthEffortId = s.PeakHealthEffortId,
                    ProcessInstanceId = s.ProcessInstanceId,
                    ResumeFromRunId = s.ResumeFromRunId,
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
                    // codeql[cs/dereferenced-value-may-be-null]
                    RunId = (int)s.AskJoobyRunId,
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
                    // codeql[cs/dereferenced-value-may-be-null]
                    RunId = (int)s.AskJoobyRunId,
                    ToolName = s.ToolName,
                    Arguments = s.Arguments,
                    StatusId = s.StatusId,
                    DurationMs = s.DurationMs,
                    CreatedDate = s.CreatedDate
                }).ToListAsync(token).ConfigureAwait(false);
        }

        private async Task<List<GetAskJoobyRunMonitorTurnFactsQueryGuardRejectionDto>> GuardRejectionsAsync(
            List<GetAskJoobyRunMonitorTurnFactsQueryRunDto> runs, CancellationToken token)
        {
            var roots = runs.Where(w => w.ParentRunId == null && w.ConversationId != null && w.CreatedDate != null)
                .ToList();

            if (roots.Count == 0)
            {
                return [];
            }

            var conversations = roots.Select(s => s.ConversationId.GetValueOrDefault()).Distinct().ToList();
            var earliest = roots.Min(m => m.CreatedDate.GetValueOrDefault());

            var rows = await dbContext.AskJoobyAgentGuardRejection
                .Where(w => w.AskJoobyConversationId != null && conversations.Contains(w.AskJoobyConversationId.Value)
                                                             && w.CreatedDate >= earliest)
                .Select(s => new GetAskJoobyRunMonitorTurnFactsQueryGuardRejectionDto
                {
                    // codeql[cs/dereferenced-value-may-be-null]
                    ConversationId = (int)s.AskJoobyConversationId,
                    RuleName = s.RuleName,
                    PipelineName = s.PipelineName,
                    CreatedDate = s.CreatedDate
                })
                .ToListAsync(token).ConfigureAwait(false);

            return rows;
        }
    }
}