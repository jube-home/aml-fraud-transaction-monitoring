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
using Jube.Dto.Options;
using LinqToDB.Async;

namespace Jube.Data.Query.GetCaseSuppressionOriginsQuery
{
    public class GetCaseSuppressionOriginsQuery(DbContext dbContext)
    {
        public async Task<List<CaseSuppressionOrigin>> ExecuteAsync(IReadOnlyCollection<int> overrideIds,
            CancellationToken token = default)
        {
            if (overrideIds.Count == 0)
            {
                return [];
            }

            const int approved = (int)CaseSuppressionState.Approved;

            var rows = await (from t in dbContext.CaseSuppressionTarget
                    join s in dbContext.CaseSuppression on t.CaseSuppressionId equals s.Id
                    where t.AppliedOverrideId != null && overrideIds.Contains(t.AppliedOverrideId.Value)
                                                      && s.StateId == approved
                    // codeql[cs/dereferenced-value-may-be-null]
                    select new { OverrideId = (int)t.AppliedOverrideId, t.RuleName, s.CaseId })
                .ToListAsync(token).ConfigureAwait(false);

            return
            [
                .. rows
                    .Select(r => new CaseSuppressionOrigin(r.OverrideId, !string.IsNullOrEmpty(r.RuleName), r.CaseId))
            ];
        }
    }
}