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

namespace Jube.Data.Query.GetProcessHiddenCaseIdsQuery
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Helpers;
    using LinqToDB.Async;

    public class GetProcessHiddenCaseIdsQuery(DbContext dbContext, int tenantRegistryId, string userName)
    {
        public async Task<List<int>> ExecuteAsync(IReadOnlyCollection<int> caseIds,
            CancellationToken token = default)
        {
            if (caseIds.Count == 0)
            {
                return [];
            }

            var list = caseIds.ToList();

            var existing = await ProcessCaseScope.TenantCases(dbContext, tenantRegistryId)
                .Where(c => list.Contains(c.Id)).Select(c => c.Id).ToListAsync(token).ConfigureAwait(false);

            var visible = await ProcessCaseScope.VisibleCases(dbContext, tenantRegistryId, userName)
                .Where(c => list.Contains(c.Id)).Select(c => c.Id).ToListAsync(token).ConfigureAwait(false);

            return [.. existing.Where(id => !visible.Contains(id))];
        }
    }
}
