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
using Jube.Data.Poco;
using LinqToDB.Async;
using LinqToDB.Data;

namespace Jube.Data.Repository
{
    public class FirstResponderResultRepository(DbContext dbContext)
    {
        public Task BulkCopyAsync(List<FirstResponderResult> models, CancellationToken token = default)
        {
            return dbContext.BulkCopyAsync(models, token);
        }

        public Task<FirstResponderResult> GetByIdAsync(long id, CancellationToken token = default)
        {
            return dbContext.FirstResponderResult.FirstOrDefaultAsync(w => w.Id == id, token);
        }

        public Task<List<FirstResponderResult>> GetByFirstResponderInstanceIdOrderBySeverityIdThenIdAsync(
            long firstResponderInstanceId, short? severityId, short? familyId, int take,
            CancellationToken token = default)
        {
            return dbContext.FirstResponderResult
                .Where(w => w.FirstResponderInstanceId == firstResponderInstanceId
                            && (severityId == null || w.SeverityId == severityId)
                            && (familyId == null || w.FamilyId == familyId))
                .OrderBy(o => o.SeverityId).ThenBy(o => o.Id).Take(take).ToListAsync(token);
        }

        public Task<int> CountByFirstResponderInstanceIdAsync(long firstResponderInstanceId,
            CancellationToken token = default)
        {
            return dbContext.FirstResponderResult.CountAsync(
                w => w.FirstResponderInstanceId == firstResponderInstanceId, token);
        }
    }
}
