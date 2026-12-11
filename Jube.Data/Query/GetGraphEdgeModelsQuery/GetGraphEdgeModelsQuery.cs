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
using LinqToDB.Async;

namespace Jube.Data.Query.GetGraphEdgeModelsQuery
{
    public class GetGraphEdgeModelsQuery(DbContext dbContext)
    {
        public Task<List<GetGraphEdgeModelsQueryDto>> ExecuteAsync(int tenantRegistryId,
            CancellationToken token = default)
        {
            return dbContext.EntityAnalysisModel
                .Where(m => m.TenantRegistryId == tenantRegistryId && (m.Deleted == null || m.Deleted == 0))
                .OrderBy(m => m.Name)
                .Select(m => new GetGraphEdgeModelsQueryDto
                {
                    Guid = m.Guid,
                    Name = m.Name,
                    ArchiveKeyFields = dbContext.EntityAnalysisModelRequestXpath
                        .Count(x => x.EntityAnalysisModelId == m.Id && x.Active == 1 && x.ReportTable == 1 &&
                                    (x.Deleted == null || x.Deleted == 0))
                })
                .ToListAsync(token);
        }
    }
}
