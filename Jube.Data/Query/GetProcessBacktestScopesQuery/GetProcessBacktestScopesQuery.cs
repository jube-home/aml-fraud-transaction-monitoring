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

namespace Jube.Data.Query.GetProcessBacktestScopesQuery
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

    public class GetProcessBacktestScopesQuery(DbContext dbContext, int tenantRegistryId)
    {
        public const int MaximumRows = 2000;

        public async Task<List<ProcessBacktestScopeRow>> ExecuteAsync(
            Guid roleRegistryGuid, CancellationToken token = default)
        {
            var rows = await (from w in dbContext.CaseWorkflow
                              from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId).DefaultIfEmpty()
                              join s in dbContext.CaseWorkflowStatus on w.Id equals s.CaseWorkflowId
                              where (w.Deleted == 0 || w.Deleted == null)
                                    && (s.Deleted == 0 || s.Deleted == null)
                                    && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                                    && dbContext.CaseWorkflowRole.Any(r => r.CaseWorkflowGuid == w.Guid
                                                                           && r.RoleRegistryGuid == roleRegistryGuid
                                                                           && (r.Deleted == 0 || r.Deleted == null))
                                    && dbContext.CaseWorkflowStatusRole.Any(r => r.CaseWorkflowStatusGuid == s.Guid
                                                                                 && r.RoleRegistryGuid == roleRegistryGuid
                                                                                 && (r.Deleted == 0 || r.Deleted == null))
                              orderby w.Name, s.Name, s.Id
                              select new { WorkflowGuid = w.Guid, WorkflowName = w.Name, StatusGuid = s.Guid, StatusName = s.Name })
                .Take(MaximumRows)
                .ToListAsync(token)
                .ConfigureAwait(false);

            return rows.Select(r => new ProcessBacktestScopeRow(r.WorkflowGuid, r.WorkflowName ?? string.Empty,
                    r.StatusGuid, r.StatusName ?? string.Empty))
                .ToList();
        }
    }
}
