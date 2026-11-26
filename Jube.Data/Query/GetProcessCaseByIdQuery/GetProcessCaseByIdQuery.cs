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

namespace Jube.Data.Query.GetProcessCaseByIdQuery
{
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Async;

    public class GetProcessCaseByIdQuery(DbContext dbContext, int tenantRegistryId)
    {
        public Task<GetProcessCaseByIdQueryDto> ExecuteAsync(int caseId, CancellationToken token = default)
        {
            return (from c in dbContext.Case
                    join w in dbContext.CaseWorkflow on c.CaseWorkflowGuid equals w.Guid
                    from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                        .DefaultIfEmpty()
                    where c.Id == caseId && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                                         && (w.Deleted == 0 || w.Deleted == null)
                    select new GetProcessCaseByIdQueryDto
                    {
                        CaseKey = c.CaseKey,
                        CaseKeyValue = c.CaseKeyValue,
                        CaseWorkflowGuid = c.CaseWorkflowGuid,
                        CaseWorkflowStatusGuid = c.CaseWorkflowStatusGuid,
                        ClosedStatusId = c.ClosedStatusId,
                        Locked = c.Locked,
                        LockedUser = c.LockedUser
                    }).FirstOrDefaultAsync(token);
        }
    }
}
