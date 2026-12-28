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
using System.Threading.Tasks;
using System.Threading;
using Jube.Data.Context;
using LinqToDB.Async;

namespace Jube.Data.Query.GetCarriedPermissionsByTenantRegistryIdQuery
{
    public class GetCarriedPermissionsByTenantRegistryIdQuery(DbContext dbContext, int tenantRegistryId)
    {
        public async Task<HashSet<int>> ExecuteAsync(CancellationToken token = default)
        {
            var carried = await (from rrp in dbContext.RoleRegistryPermission
                    join rr in dbContext.RoleRegistry on rrp.RoleRegistryId equals rr.Id
                    where rr.TenantRegistryId == tenantRegistryId
                          && (rr.Deleted == 0 || rr.Deleted == null)
                          && rrp.Active == 1
                          && (rrp.Deleted == 0 || rrp.Deleted == null)
                          && rrp.PermissionSpecificationId != null
                    // codeql[cs/dereferenced-value-may-be-null]
                    select (int)rrp.PermissionSpecificationId)
                .ToListAsync(token).ConfigureAwait(false);

            return [.. carried];
        }
    }
}