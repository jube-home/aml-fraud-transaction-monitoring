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
using Jube.Data.Helpers;
using Jube.Data.Query.GetCaseNarrativeCandidatesQuery;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Query.GetCaseTriageCandidatesQuery
{
    public class GetCaseTriageCandidatesQuery(DbContext dbContext, int tenantRegistryId, string userName)
    {
        public Task<List<GetCaseNarrativeCandidatesQueryDto>> ExecuteAsync(IReadOnlyCollection<Guid> workflowGuids,
            int take, CancellationToken token = default)
        {
            return (from c in dbContext.Case.VisibleTo(dbContext, userName)
                from w in dbContext.CaseWorkflow.InnerJoin(w => w.Guid == c.CaseWorkflowGuid)
                from m in dbContext.EntityAnalysisModel.InnerJoin(m => m.Id == w.EntityAnalysisModelId)
                where c.ClosedStatusId == 0 || c.ClosedStatusId == 1
                where c.CaseKey != null && c.CaseKeyValue != null
                      && workflowGuids.Contains(w.Guid)
                where w.Deleted == 0 || w.Deleted == null
                where m.Deleted == 0 || m.Deleted == null
                where m.TenantRegistryId == tenantRegistryId
                orderby dbContext.CaseAgentRun.Where(r => r.CaseId == c.Id).Max(r => (DateTime?)r.CreatedDate)
                        ?? DateTime.MinValue, c.Id
                select new GetCaseNarrativeCandidatesQueryDto
                {
                    CaseId = c.Id,
                    CaseKey = c.CaseKey,
                    CaseKeyValue = c.CaseKeyValue,
                    CaseWorkflowGuid = c.CaseWorkflowGuid,
                    CaseWorkflowStatusGuid = c.CaseWorkflowStatusGuid,
                    EntityAnalysisModelId = m.Id,
                    TenantRegistryId = m.TenantRegistryId.GetValueOrDefault()
                }).Take(take).ToListAsync(token);
        }
    }
}