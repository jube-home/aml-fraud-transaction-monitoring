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

namespace Jube.Data.Query.GetProcessCaseFormsQuery
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Async;

    public class GetProcessCaseFormsQuery(DbContext dbContext, int tenantRegistryId)
    {
        public Task<List<GetProcessCaseFormsQueryDto>> ExecuteAsync(int limit, CancellationToken token = default)
        {
            return (from f in dbContext.CaseWorkflowForm
                    join w in dbContext.CaseWorkflow on f.CaseWorkflowId equals w.Id
                    from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                        .DefaultIfEmpty()
                    where (f.Deleted == 0 || f.Deleted == null) && f.Active == 1
                                                                && (w.Deleted == 0 || w.Deleted == null)
                                                                && (w.TenantRegistryId ?? m.TenantRegistryId) ==
                                                                tenantRegistryId
                    orderby w.Name, f.Name, f.Id
                    select new GetProcessCaseFormsQueryDto
                    {
                        Guid = f.Guid,
                        Name = f.Name,
                        WorkflowName = w.Name,
                        Html = f.Html,
                        Sql = f.Sql,
                        TemplateDialectId = f.TemplateDialectId
                    })
                .Take(limit).ToListAsync(token);
        }
    }
}
