/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Query.GetProcessInstancesWithFailedStepQuery
{
    public class GetProcessInstancesWithFailedStepQuery(DbContext dbContext, int tenantRegistryId)
    {
        public async Task<HashSet<string>> ExecuteAsync(IReadOnlyCollection<string> engineInstanceIds,
            CancellationToken token = default)
        {
            var found = await dbContext.ProcessStepLedger
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.StatusId == 4
                                                                   && engineInstanceIds.Contains(w.ProcessInstanceId))
                .Select(s => s.ProcessInstanceId).Distinct().ToListAsync(token);

            return [.. found];
        }
    }
}
