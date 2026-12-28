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

namespace Jube.Data.Query.GetProcessInstanceStatisticsQuery
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Async;

    public class GetProcessInstanceStatisticsQuery(DbContext dbContext, int tenantRegistryId)
    {
        private const short RunningState = 1;
        private const short CompletedState = 2;

        public async Task<GetProcessInstanceStatisticsQueryDto> ExecuteAsync(
            IReadOnlyCollection<int> definitionVersionIds, DateTime completedSince,
            CancellationToken token = default)
        {
            var visible = definitionVersionIds.ToList();

            var tenant = dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenantRegistryId && visible.Contains(w.DefinitionVersionId));

            var steps = await tenant.Where(w => w.StateId == RunningState)
                .GroupBy(g => new { g.DefinitionKey, g.CurrentStepKey, g.CurrentStepName })
                .Select(s => new GetProcessInstanceStatisticsQueryStepDto
                {
                    DefinitionKey = s.Key.DefinitionKey,
                    CurrentStepKey = s.Key.CurrentStepKey,
                    CurrentStepName = s.Key.CurrentStepName,
                    Running = s.Count(),
                    Overdue = s.Count(c => c.Overdue),
                    Incidents = s.Count(c => c.HasIncident)
                }).ToListAsync(token).ConfigureAwait(false);

            var completed = await tenant.Where(w => w.StateId == CompletedState && w.EndedDate >= completedSince)
                .GroupBy(g => g.DefinitionKey)
                .Select(s => new GetProcessInstanceStatisticsQueryCompletedDto
                {
                    DefinitionKey = s.Key, Count = s.Count()
                })
                .ToListAsync(token).ConfigureAwait(false);

            var durations = await dbContext.ProcessStepLedger
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.FinishedDate != null
                                                                   && w.ActivityId != null)
                .GroupBy(g => new { g.DefinitionKey, g.ActivityId })
                .Select(s => new GetProcessInstanceStatisticsQueryDurationDto
                {
                    DefinitionKey = s.Key.DefinitionKey,
                    ActivityId = s.Key.ActivityId,
                    Seconds = s.Average(a =>
                        // codeql[cs/dereferenced-value-may-be-null]
                        Sql.DateDiff(Sql.DateParts.Second, a.StartedDate, (DateTime)a.FinishedDate))
                }).ToListAsync(token).ConfigureAwait(false);

            return new GetProcessInstanceStatisticsQueryDto
            {
                Steps = steps, Completed = completed, Durations = durations
            };
        }
    }
}