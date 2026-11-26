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
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Query.GetCasesWithStatusByIdsQuery
{
    public class GetCasesWithStatusByIdsQuery(DbContext dbContext)
    {
        public Task<List<GetCasesWithStatusByIdsQueryDto>> ExecuteAsync(IReadOnlyCollection<int> ids,
            Guid caseWorkflowGuid, CancellationToken token = default)
        {
            var list = ids.ToList();

            return (from c in dbContext.Case
                    from s in dbContext.CaseWorkflowStatus.Where(s =>
                        s.Guid == c.CaseWorkflowStatusGuid && (s.Deleted == null || s.Deleted == 0))
                    where list.Contains(c.Id) && c.CaseWorkflowGuid == caseWorkflowGuid
                    select new GetCasesWithStatusByIdsQueryDto
                    {
                        Id = c.Id,
                        CaseKey = c.CaseKey,
                        CaseKeyValue = c.CaseKeyValue,
                        ClosedStatusId = c.ClosedStatusId,
                        ClosedDate = c.ClosedDate,
                        CreatedDate = c.CreatedDate,
                        Status = s.Name,
                        OutcomeId = s.OutcomeId
                    })
                .ToListAsync(token);
        }
    }
}
