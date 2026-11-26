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

namespace Jube.Data.Query.GetProcessDefinitionVersionPermissionsQuery
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Async;

    public class GetProcessDefinitionVersionPermissionsQuery(DbContext dbContext, int tenantRegistryId)
    {
        public Task<List<GetProcessDefinitionVersionPermissionsQueryDto>> ExecuteAsync(
            CancellationToken token = default)
        {
            return (from v in dbContext.ProcessDefinitionVersion
                    join d in dbContext.ProcessDefinition on v.ProcessDefinitionId equals d.Id
                    where d.TenantRegistryId == tenantRegistryId && d.Deleted == 0 && v.Deleted == 0
                    select new GetProcessDefinitionVersionPermissionsQueryDto
                    {
                        Id = v.Id, RequiredPermissionsJson = v.RequiredPermissionsJson
                    })
                .ToListAsync(token);
        }
    }
}
