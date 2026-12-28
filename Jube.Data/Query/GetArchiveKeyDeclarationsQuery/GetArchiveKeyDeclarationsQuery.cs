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

namespace Jube.Data.Query.GetArchiveKeyDeclarationsQuery
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Async;

    public class GetArchiveKeyDeclarationsQuery(DbContext dbContext)
    {
        public Task<List<GetArchiveKeyDeclarationsQueryDto>> ExecuteAsync(DateTime now,
            CancellationToken token = default)
        {
            var cutoff = EngineInstanceLiveness.CutoffFrom(now);

            var live = dbContext.EntityAnalysisModelSynchronisationNodeStatusEntry
                .Where(w => w.Deleted == 0 && w.HeartbeatDate > cutoff && w.TenantRegistryId != null
                            && w.Instance != null)
                // codeql[cs/dereferenced-value-may-be-null]
                .Select(s => new { s.Instance, TenantRegistryId = (int)s.TenantRegistryId });

            return (from snapshot in dbContext.EntityAnalysisModelEngineSnapshot
                    join node in live on new { snapshot.Instance, snapshot.TenantRegistryId }
                        equals new { node.Instance, node.TenantRegistryId }
                    where snapshot.Deleted == 0
                    select new GetArchiveKeyDeclarationsQueryDto
                    {
                        TenantRegistryId = snapshot.TenantRegistryId,
                        EntityAnalysisModelId = snapshot.EntityAnalysisModelId,
                        Instance = snapshot.Instance,
                        Json = snapshot.Json
                    })
                .ToListAsync(token);
        }
    }
}