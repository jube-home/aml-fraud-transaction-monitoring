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
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class AskJoobyRunRepository(DbContext dbContext)
    {
        public Task<List<AskJoobyRun>> ListByConversationAsync(int askJoobyConversationId,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.AskJoobyConversationId == askJoobyConversationId)
                .OrderBy(o => o.Id)
                .ToListAsync(token);
        }

        public async Task<List<int>> ListLatestRootIdsByConversationAsync(int askJoobyConversationId, int take,
            CancellationToken token = default)
        {
            var ids = await dbContext.AskJoobyRun
                .Where(w => w.AskJoobyConversationId == askJoobyConversationId && w.ParentAskJoobyRunId == null)
                .OrderByDescending(o => o.Id)
                .Take(take)
                .Select(s => s.Id)
                .ToListAsync(token).ConfigureAwait(false);

            ids.Reverse();

            return ids;
        }

        public Task<bool> ExistsFailedByAskJoobyConversationIdAsync(int askJoobyConversationId,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .AnyAsync(w => w.AskJoobyConversationId == askJoobyConversationId
                               && w.StatusId == (byte)AskJoobyRunStatus.Failed, token);
        }

        public Task<AskJoobyRun> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.AskJoobyRun.Where(w => w.Id == id).FirstOrDefaultAsync(token);
        }

        public async Task<AskJoobyRun> InsertAsync(AskJoobyRun model, CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;
            model.StatusId = (byte)AskJoobyRunStatus.Running;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            if (model.ParentAskJoobyRunId is null)
            {
                await HeartbeatAsync(model.Id, token).ConfigureAwait(false);
            }

            return model;
        }

        public Task<AskJoobyRun> GetRootByIdAsync(int id, int? tenantRegistryId, CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.Id == id && w.ParentAskJoobyRunId == null
                                       && (tenantRegistryId == null || w.TenantRegistryId == tenantRegistryId))
                .FirstOrDefaultAsync(token);
        }

        public Task<AskJoobyRun> GetLastRootByAskJoobyConversationIdAsync(int conversationId, int tenantRegistryId,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.AskJoobyConversationId == conversationId && w.ParentAskJoobyRunId == null
                                                                       && w.TenantRegistryId == tenantRegistryId)
                .OrderByDescending(o => o.Id)
                .FirstOrDefaultAsync(token);
        }

        public async Task CloseUnfinishedRootAsync(int id, AskJoobyRunStatus status, string result,
            CancellationToken token = default)
        {
            var started = await dbContext.AskJoobyRun.Where(w => w.Id == id).Select(s => s.CreatedDate)
                .FirstOrDefaultAsync(token).ConfigureAwait(false);

            var elapsed = started is null ? 0L : (long)(DateTime.UtcNow - started.Value).TotalMilliseconds;

            await dbContext.AskJoobyRun
                .Where(w => w.Id == id && w.ParentAskJoobyRunId == null
                                       && (w.StatusId == (byte)AskJoobyRunStatus.Running || w.StatusId == null
                                           || w.StatusId == (byte)AskJoobyRunStatus.Failed))
                .Set(s => s.StatusId, (byte)status)
                .Set(s => s.Result, result)
                .Set(s => s.DurationMs, elapsed)
                .UpdateAsync(token).ConfigureAwait(false);
        }

        public Task CloseUnfinishedChildAsync(int id, AskJoobyRunStatus status, string result,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.Id == id && w.ParentAskJoobyRunId != null
                                       && (w.StatusId == (byte)AskJoobyRunStatus.Running || w.StatusId == null))
                .Set(s => s.StatusId, (byte)status)
                .Set(s => s.Result, result)
                .UpdateAsync(token);
        }

        public Task HeartbeatAsync(int id, CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.Id == id)
                .Set(s => s.LastActivityDate, Sql.CurrentTimestampUtc)
                .UpdateAsync(token);
        }

        public Task<int> RequestStopAsync(int id, string user, CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.Id == id && w.StopRequestedDate == null)
                .Set(s => s.StopRequestedDate, Sql.CurrentTimestampUtc)
                .Set(s => s.StopRequestedUser, user)
                .UpdateAsync(token);
        }

        public Task UpdateHealthFlagsAsync(int id, int flags, CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.Id == id)
                .Set(s => s.HealthFlags, flags)
                .UpdateAsync(token);
        }

        public Task UpdateTurnHealthAsync(int id, byte level, byte effort, byte peakLevel, byte peakEffort,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.Id == id && w.ParentAskJoobyRunId == null)
                .Set(s => s.HealthLevelId, level)
                .Set(s => s.HealthEffortId, effort)
                .Set(s => s.PeakHealthLevelId, peakLevel)
                .Set(s => s.PeakHealthEffortId, peakEffort)
                .UpdateAsync(token);
        }

        public Task SetProcessInstanceAsync(int id, long processInstanceId, CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.Id == id && w.ParentAskJoobyRunId == null)
                .Set(s => s.ProcessInstanceId, processInstanceId)
                .UpdateAsync(token);
        }

        public Task UpdateResumeStateAsync(int id, string planJson, string digest, CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.Id == id && w.ParentAskJoobyRunId == null)
                .Set(s => s.ResumePlanJson, planJson)
                .Set(s => s.ResumeDigest, digest)
                .UpdateAsync(token);
        }

        public Task UpdateResumeFromAsync(int id, int resumeFromRunId, CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.Id == id && w.ParentAskJoobyRunId == null)
                .Set(s => s.ResumeFromRunId, resumeFromRunId)
                .UpdateAsync(token);
        }

        public Task<bool> ExistsByResumeFromRunIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.ResumeFromRunId == id)
                .AnyAsync(token);
        }

        public Task<DateTime> GetDatabaseNowAsync(CancellationToken token = default)
        {
            return dbContext.SelectAsync(() => Sql.CurrentTimestampUtc, token);
        }

        public async Task<int> AbandonStaleAsync(int staleSeconds, byte abandonedStopReasonId,
            CancellationToken token = default)
        {
            var staleBefore = await GetDatabaseNowAsync(token).ConfigureAwait(false);
            staleBefore = staleBefore.AddSeconds(-staleSeconds);

            var roots = await dbContext.AskJoobyRun
                .Where(w => w.ParentAskJoobyRunId == null
                            && (w.StatusId == (byte)AskJoobyRunStatus.Running || w.StatusId == null)
                            && w.StopReasonId == null
                            && (w.LastActivityDate ?? w.CreatedDate) < staleBefore)
                .Select(s => s.Id)
                .ToListAsync(token).ConfigureAwait(false);

            if (roots.Count == 0)
            {
                return 0;
            }

            var closed = 0;

            foreach (var root in roots)
            {
                var rows = await dbContext.AskJoobyRun
                    .Where(w => w.Id == root && (w.StatusId == (byte)AskJoobyRunStatus.Running || w.StatusId == null)
                                             && w.StopReasonId == null &&
                                             (w.LastActivityDate ?? w.CreatedDate) < staleBefore)
                    .Set(s => s.StatusId, (byte)AskJoobyRunStatus.Failed)
                    .Set(s => s.StopReasonId, abandonedStopReasonId)
                    .UpdateAsync(token).ConfigureAwait(false);

                if (rows == 0)
                {
                    continue;
                }

                closed++;

                var tree = new List<int> { root };
                var frontier = new List<int> { root };

                while (frontier.Count > 0)
                {
                    var level = frontier;

                    frontier = await dbContext.AskJoobyRun
                        // codeql[cs/dereferenced-value-may-be-null]
                        .Where(w => level.Contains((int)w.ParentAskJoobyRunId))
                        .Select(s => s.Id)
                        .ToListAsync(token).ConfigureAwait(false);

                    tree.AddRange(frontier);
                }

                await dbContext.AskJoobyRun
                    .Where(w => tree.Contains(w.Id)
                                && (w.StatusId == (byte)AskJoobyRunStatus.Running || w.StatusId == null))
                    .Set(s => s.StatusId, (byte)AskJoobyRunStatus.Failed)
                    .UpdateAsync(token).ConfigureAwait(false);

                await dbContext.AskJoobyToolCall
                    // codeql[cs/dereferenced-value-may-be-null]
                    .Where(w => tree.Contains((int)w.AskJoobyRunId)
                                && w.StatusId == (byte)AskJoobyToolCallStatus.Running)
                    .Set(s => s.StatusId, (byte)AskJoobyToolCallStatus.Failed)
                    .UpdateAsync(token).ConfigureAwait(false);
            }

            return closed;
        }

        public Task UpdateStopReasonAsync(int id, byte stopReasonId, CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.Id == id)
                .Set(s => s.StopReasonId, stopReasonId)
                .UpdateAsync(token);
        }

        public Task UpdatePlanAlignmentAsync(int id, byte planAlignmentId, int? planStepNumber,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.Id == id)
                .Set(s => s.PlanAlignmentId, planAlignmentId)
                .Set(s => s.PlanStepNumber, planStepNumber)
                .UpdateAsync(token);
        }

        public Task CompleteAsync(int id, byte statusId, string result, long durationMs,
            CancellationToken token = default)
        {
            return dbContext.AskJoobyRun
                .Where(w => w.Id == id)
                .Set(s => s.StatusId, statusId)
                .Set(s => s.Result, result)
                .Set(s => s.DurationMs, durationMs)
                .UpdateAsync(token);
        }
    }
}