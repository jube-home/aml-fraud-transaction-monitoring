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
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Query.AskJoobyRunMonitorListQuery
{
    public class AskJoobyRunMonitorListQuery(DbContext dbContext)
    {
        public const int AskExcerptCharacters = 200;

        public async Task<List<AskJoobyRunMonitorListRootDto>> ExecuteAsync(AskJoobyRunMonitorListFilterDto filter,
            CancellationToken token = default)
        {
            var liveSince = filter.LiveSince;

            var query = dbContext.AskJoobyRun.Where(w => w.ParentAskJoobyRunId == null);

            if (filter.TenantRegistryId is { } tenant)
            {
                query = query.Where(w => w.TenantRegistryId == tenant);
            }

            if (filter.AfterId is { } after)
            {
                query = query.Where(w => w.Id < after);
            }

            if (filter.From is { } from)
            {
                query = query.Where(w => w.CreatedDate >= from);
            }

            if (filter.To is { } to)
            {
                query = query.Where(w => w.CreatedDate < to);
            }

            if (filter.StopReasonId is { } stop)
            {
                query = query.Where(w => w.StopReasonId == stop);
            }

            if (!string.IsNullOrWhiteSpace(filter.AgentType))
            {
                var agent = filter.AgentType;
                query = query.Where(w => w.AgentType == agent);
            }

            if (!string.IsNullOrWhiteSpace(filter.User))
            {
                var user = filter.User;
                query = query.Where(w => w.CreatedUser == user);
            }

            if (filter.MinDurationMs is { } minimum)
            {
                query = query.Where(w => w.DurationMs >= minimum);
            }

            if (filter.State is { } state)
            {
                query = query.Where(StatePredicate(state, liveSince));
            }

            return await (from run in query.OrderByDescending(o => o.Id).Take(filter.Take)
                    from routing in dbContext.AskJoobyRouting.Where(w => w.Id == run.AskJoobyRoutingId)
                        .DefaultIfEmpty()
                    orderby run.Id descending
                    select new AskJoobyRunMonitorListRootDto
                    {
                        RootRunId = run.Id,
                        TenantRegistryId = run.TenantRegistryId,
                        ConversationId = run.AskJoobyConversationId,
                        CreatedUser = run.CreatedUser,
                        CreatedDate = run.CreatedDate,
                        Ask = Sql.Left(run.Task, AskExcerptCharacters),
                        AgentType = run.AgentType,
                        StatusId = run.StatusId,
                        StopReasonId = run.StopReasonId,
                        DurationMs = run.DurationMs,
                        SettingsStamp = run.SettingsStamp,
                        RoutingId = run.AskJoobyRoutingId,
                        RoutingStage = routing.Stage
                    })
                .ToListAsync(token).ConfigureAwait(false);
        }

        public Task<int> CountLiveAsync(int? tenantRegistryId, DateTime liveSince, CancellationToken token = default)
        {
            var query = dbContext.AskJoobyRun.Where(w => w.ParentAskJoobyRunId == null
                                                         && w.StatusId == AskJoobyRunMonitorStates.RunningStatus
                                                         && (w.LastActivityDate ?? w.CreatedDate) >= liveSince);

            if (tenantRegistryId is { } tenant)
            {
                query = query.Where(w => w.TenantRegistryId == tenant);
            }

            return query.CountAsync(token);
        }

        public Task<Dictionary<int, string>> TenantNamesAsync(IEnumerable<int> tenantIds,
            CancellationToken token = default)
        {
            var ids = tenantIds.Distinct().ToList();

            return dbContext.TenantRegistry.Where(w => ids.Contains(w.Id))
                .ToDictionaryAsync(k => k.Id, v => v.Name, token);
        }

        private static Expression<Func<AskJoobyRun, bool>> StatePredicate(AskJoobyRunMonitorState state,
            DateTime liveSince)
        {
            const byte running = AskJoobyRunMonitorStates.RunningStatus;
            const byte completed = AskJoobyRunMonitorStates.CompletedStatus;
            const byte failed = AskJoobyRunMonitorStates.FailedStatus;
            const byte cancelled = AskJoobyRunMonitorStates.CancelledStatus;
            const byte completedStop = AskJoobyRunMonitorStates.CompletedStop;
            const byte errorStop = AskJoobyRunMonitorStates.ErrorStop;
            const byte cancelledStop = AskJoobyRunMonitorStates.CancelledStop;
            const byte userStoppedStop = AskJoobyRunMonitorStates.UserStoppedStop;
            const byte abandonedStop = AskJoobyRunMonitorStates.AbandonedStop;

            return state switch
            {
                AskJoobyRunMonitorState.Stopped => w => w.StopReasonId != abandonedStop
                                                        && (w.StatusId == cancelled || w.StopReasonId == cancelledStop
                                                            || w.StopReasonId == userStoppedStop),
                AskJoobyRunMonitorState.Failed => w => w.StatusId != cancelled && w.StopReasonId != cancelledStop
                                                       && w.StopReasonId != userStoppedStop
                                                       && w.StopReasonId != abandonedStop
                                                       && (w.StatusId == failed || w.StopReasonId == errorStop),
                AskJoobyRunMonitorState.Live => w => (w.StatusId == running || w.StatusId == null)
                                                     && w.StopReasonId != cancelledStop
                                                     && w.StopReasonId != errorStop
                                                     && w.StopReasonId != abandonedStop
                                                     && (w.LastActivityDate ?? w.CreatedDate) >= liveSince,
                AskJoobyRunMonitorState.Abandoned => w => w.StopReasonId == abandonedStop
                                                          || ((w.StatusId == running || w.StatusId == null)
                                                              && w.StopReasonId != cancelledStop
                                                              && w.StopReasonId != errorStop
                                                              && (w.LastActivityDate ?? w.CreatedDate) < liveSince),
                AskJoobyRunMonitorState.Completed => w => w.StatusId == completed && w.StopReasonId != cancelledStop
                                                          && w.StopReasonId != errorStop
                                                          && (w.StopReasonId == null || w.StopReasonId == completedStop),
                _ => w => w.StatusId == completed && w.StopReasonId != null && w.StopReasonId != completedStop
                          && w.StopReasonId != errorStop && w.StopReasonId != cancelledStop
                          && w.StopReasonId != userStoppedStop && w.StopReasonId != abandonedStop
            };
        }
    }
}
