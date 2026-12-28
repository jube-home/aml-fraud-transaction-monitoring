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
using System;
using Jube.Data.Context;
using LinqToDB.Async;

namespace Jube.Data.Query.GetCarriedPermissionsByRoleRegistryGuidQuery
{
    public class GetCarriedPermissionsByRoleRegistryGuidQuery(DbContext dbContext, int tenantRegistryId)
    {
        public async Task<HashSet<int>> ExecuteAsync(Guid roleRegistryGuid, CancellationToken token = default)
        {
            var landlord = await (from rr in dbContext.RoleRegistry
                    join tr in dbContext.TenantRegistry on rr.TenantRegistryId equals tr.Id
                    where rr.Guid == roleRegistryGuid
                          && rr.TenantRegistryId == tenantRegistryId
                          && (rr.Deleted == 0 || rr.Deleted == null)
                    select tr.Landlord)
                .FirstOrDefaultAsync(token).ConfigureAwait(false);

            if (landlord == 1)
            {
                var all = await dbContext.PermissionSpecification.Select(s => s.Id).ToListAsync(token)
                    .ConfigureAwait(false);

                return [.. all];
            }

            var carried = await (from rrp in dbContext.RoleRegistryPermission
                    join rr in dbContext.RoleRegistry on rrp.RoleRegistryId equals rr.Id
                    where rr.Guid == roleRegistryGuid
                          && rr.TenantRegistryId == tenantRegistryId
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