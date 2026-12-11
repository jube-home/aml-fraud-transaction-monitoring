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

using Jube.Data.Repository.Models;

namespace Jube.Data.Query.GetEntityApprovalSubjectsByOverrideScopeQuery
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using EntityApproval;
    using LinqToDB.Async;
    using Models;

    public sealed class GetEntityApprovalSubjectsByOverrideScopeQuery(DbContext dbContext, int tenantRegistryId)
    {
        public async Task<List<EntityApprovalSubject>> ExecuteAsync(string overrideKey, string overrideKeyValue,
            CancellationToken token = default)
        {
            var projection = new EntityApprovalSubjectProjection(dbContext, tenantRegistryId);

            var subjects = new List<EntityApprovalSubject>();

            foreach (var kind in new[]
                     {
                         EntityApprovalKind.EntityAnalysisModelOverride,
                         EntityApprovalKind.EntityAnalysisModelActivationRuleOverride
                     })
            {
                var query = projection.SubjectsOf(kind).Where(w => w.ScopeKey == overrideKey);

                if (!string.IsNullOrEmpty(overrideKeyValue))
                {
                    query = query.Where(w => w.ScopeValue == overrideKeyValue);
                }

                subjects.AddRange(await query.ToListAsync(token).ConfigureAwait(false));
            }

            return subjects;
        }
    }
}
