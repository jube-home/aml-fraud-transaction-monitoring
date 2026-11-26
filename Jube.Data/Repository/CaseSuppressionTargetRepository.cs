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

namespace Jube.Data.Repository
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Async;
    using Poco;

    public class CaseSuppressionTargetRepository(DbContext dbContext)
    {
        public Task<List<CaseSuppressionTarget>> GetByCaseSuppressionIdsOrderByIdAsync(
            IReadOnlyCollection<int> caseSuppressionIds, CancellationToken token = default)
        {
            return dbContext.CaseSuppressionTarget.Where(w => caseSuppressionIds.Contains(w.CaseSuppressionId))
                .OrderBy(o => o.Id)
                .ToListAsync(token);
        }

        public async Task<CaseSuppressionTarget> InsertAsync(CaseSuppressionTarget model,
            CancellationToken token = default)
        {
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task<int> MarkAppliedAsync(int id, int overrideId, CancellationToken token = default)
        {
            var now = DateTime.UtcNow;

            return dbContext.CaseSuppressionTarget.Where(w => w.Id == id)
                .Set(s => s.AppliedOverrideId, overrideId)
                .Set(s => s.AppliedDate, now)
                .UpdateAsync(token);
        }
    }
}
