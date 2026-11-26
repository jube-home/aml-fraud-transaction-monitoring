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

namespace Jube.Data.Query.GetProcessVisibleCasesByIdsQuery
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Helpers;
    using LinqToDB.Async;

    public class GetProcessVisibleCasesByIdsQuery(DbContext dbContext, int tenantRegistryId, string userName)
    {
        public Task<List<GetProcessVisibleCasesByIdsQueryDto>> ExecuteAsync(IReadOnlyCollection<int> caseIds,
            CancellationToken token = default)
        {
            if (caseIds.Count == 0)
            {
                return Task.FromResult(new List<GetProcessVisibleCasesByIdsQueryDto>());
            }

            var list = caseIds.ToList();

            return (from c in ProcessCaseScope.VisibleCases(dbContext, tenantRegistryId, userName)
                    where list.Contains(c.Id)
                    select new GetProcessVisibleCasesByIdsQueryDto { Id = c.Id, CaseKeyValue = c.CaseKeyValue })
                .ToListAsync(token);
        }
    }
}
