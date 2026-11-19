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

namespace Jube.Data.Query.GetProcessBacktestCaseSampleQuery
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Async;
    using Models;

    public class GetProcessBacktestCaseSampleQuery(DbContext dbContext, int tenantRegistryId)
    {
        public const int MaximumSample = 500;

        public async Task<List<ProcessBacktestCaseRow>> ExecuteAsync(Guid roleRegistryGuid, Guid? caseWorkflowGuid,
            Guid? caseWorkflowStatusGuid, DateTime? fromDate, DateTime? toDate, int limit, CancellationToken token = default)
        {
            var take = Math.Clamp(limit, 1, MaximumSample);

            var rows = await (from c in dbContext.Case
                              join w in dbContext.CaseWorkflow on c.CaseWorkflowGuid equals w.Guid
                              from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId).DefaultIfEmpty()
                              where (w.Deleted == 0 || w.Deleted == null)
                                    && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                                    && (caseWorkflowGuid == null || c.CaseWorkflowGuid == caseWorkflowGuid)
                                    && (caseWorkflowStatusGuid == null || c.CaseWorkflowStatusGuid == caseWorkflowStatusGuid)
                                    && (fromDate == null || c.CreatedDate >= fromDate)
                                    && (toDate == null || c.CreatedDate <= toDate)
                                    && dbContext.CaseWorkflowRole.Any(r => r.CaseWorkflowGuid == w.Guid
                                                                           && r.RoleRegistryGuid == roleRegistryGuid
                                                                           && (r.Deleted == 0 || r.Deleted == null))
                                    && dbContext.CaseWorkflowStatusRole.Any(r => r.CaseWorkflowStatusGuid == c.CaseWorkflowStatusGuid
                                                                                 && r.RoleRegistryGuid == roleRegistryGuid
                                                                                 && (r.Deleted == 0 || r.Deleted == null))
                              orderby c.CreatedDate descending, c.Id descending
                              select new { c.Id, c.CaseKeyValue, WorkflowId = w.Id, c.CaseWorkflowStatusGuid, c.CreatedDate })
                .Take(take)
                .ToListAsync(token)
                .ConfigureAwait(false);

            var guids = rows.Select(r => r.CaseWorkflowStatusGuid).Distinct().ToList();

            var statuses = (await dbContext.CaseWorkflowStatus
                    .Where(s => guids.Contains(s.Guid) && (s.Deleted == 0 || s.Deleted == null))
                    .OrderBy(s => s.Id)
                    .Select(s => new { s.Guid, s.Name, s.Priority })
                    .ToListAsync(token)
                    .ConfigureAwait(false))
                .GroupBy(s => s.Guid)
                .ToDictionary(g => g.Key, g => g.Last());

            return rows.Select(r =>
                {
                    var status = statuses.GetValueOrDefault(r.CaseWorkflowStatusGuid);

                    return new ProcessBacktestCaseRow(r.Id, r.CaseKeyValue, r.WorkflowId, r.CaseWorkflowStatusGuid,
                        status?.Name ?? string.Empty, status?.Priority, r.CreatedDate);
                })
                .ToList();
        }
    }
}
