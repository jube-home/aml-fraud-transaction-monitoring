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

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Repository.Models;
using LinqToDB.Async;

namespace Jube.Data.Query.GetAccessibleCaseWorkflowsQuery
{
    public class GetAccessibleCaseWorkflowsQuery(DbContext dbContext, string userName, int tenantRegistryId)
    {
        public async Task<List<AccessibleCaseWorkflow>> ExecuteAsync(CancellationToken token = default)
        {
            var callerRole = dbContext.UserRegistry
                .Where(w => w.Name == userName && (w.Deleted == 0 || w.Deleted == null))
                .Select(s => s.RoleRegistryGuid);

            var rows = await dbContext.CaseWorkflow
                .Where(w => w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && w.Active == 1
                            && (w.Deleted == 0 || w.Deleted == null)
                            && (w.EntityAnalysisModel.Deleted == 0 || w.EntityAnalysisModel.Deleted == null)
                            && dbContext.CaseWorkflowRole.Any(r => r.CaseWorkflowGuid == w.Guid
                                                                   && (r.Deleted == 0 || r.Deleted == null)
                                                                   && callerRole.Contains(r.RoleRegistryGuid)))
                .OrderBy(o => o.EntityAnalysisModel.Name).ThenBy(o => o.Name)
                .Select(s => new
                {
                    s.Guid, s.Name, ModelName = s.EntityAnalysisModel.Name, ModelGuid = s.EntityAnalysisModel.Guid
                })
                .ToListAsync(token).ConfigureAwait(false);

            return [.. rows.Select(r => new AccessibleCaseWorkflow(r.Guid, r.Name, r.ModelName, r.ModelGuid))];
        }
    }
}