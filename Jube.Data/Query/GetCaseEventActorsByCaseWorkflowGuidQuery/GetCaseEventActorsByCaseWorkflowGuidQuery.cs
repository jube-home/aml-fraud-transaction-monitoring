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

namespace Jube.Data.Query.GetCaseEventActorsByCaseWorkflowGuidQuery
{
    public class GetCaseEventActorsByCaseWorkflowGuidQuery(DbContext dbContext)
    {
        public Task<List<GetCaseEventActorsByCaseWorkflowGuidQueryDto>> ExecuteAsync(Guid caseWorkflowGuid,
            DateTime fromDate, DateTime toDate, IReadOnlyCollection<int> caseEventTypeIds, CancellationToken token = default)
        {
            var types = caseEventTypeIds.Select(s => (int?)s).ToList();

            return (from e in dbContext.CaseEvent
                    join c in dbContext.Case on e.CaseId equals c.Id
                    where c.CaseWorkflowGuid == caseWorkflowGuid && e.CreatedDate >= fromDate && e.CreatedDate <= toDate
                                                                 && types.Contains(e.CaseEventTypeId)
                    select new GetCaseEventActorsByCaseWorkflowGuidQueryDto
                    {
                        User = e.CreatedUser,
                        CaseEventTypeId = e.CaseEventTypeId ?? 0
                    })
                .ToListAsync(token);
        }
    }
}
