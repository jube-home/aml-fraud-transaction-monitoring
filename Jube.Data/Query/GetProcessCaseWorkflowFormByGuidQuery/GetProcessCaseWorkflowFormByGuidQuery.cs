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

namespace Jube.Data.Query.GetProcessCaseWorkflowFormByGuidQuery
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Async;

    public class GetProcessCaseWorkflowFormByGuidQuery(DbContext dbContext, int tenantRegistryId)
    {
        public Task<GetProcessCaseWorkflowFormByGuidQueryDto> ExecuteAsync(Guid guid,
            CancellationToken token = default)
        {
            return (from f in dbContext.CaseWorkflowForm
                    join w in dbContext.CaseWorkflow on f.CaseWorkflowId equals w.Id
                    from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                        .DefaultIfEmpty()
                    where f.Guid == guid && (f.Deleted == 0 || f.Deleted == null)
                                         && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                    orderby f.Id descending
                    select new GetProcessCaseWorkflowFormByGuidQueryDto { Id = f.Id, Name = f.Name })
                .FirstOrDefaultAsync(token);
        }
    }
}
