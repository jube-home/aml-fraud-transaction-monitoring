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

namespace Jube.Data.Query.GetCarriedPermissionsByUserRegistryIdQuery
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using System.Threading;
    using System;
    using Jube.Data.Context;
    using Jube.Data.Query.GetCarriedPermissionsByRoleRegistryGuidQuery;
    using LinqToDB.Async;
    using LinqToDB;

    public class GetCarriedPermissionsByUserRegistryIdQuery(DbContext dbContext, int tenantRegistryId)
    {
        public async Task<HashSet<int>> ExecuteAsync(int userRegistryId, CancellationToken token = default)
        {
            var roleRegistryGuid = await (from ur in dbContext.UserRegistry
                    join rr in dbContext.RoleRegistry on ur.RoleRegistryGuid equals rr.Guid
                    where ur.Id == userRegistryId
                          && rr.TenantRegistryId == tenantRegistryId
                          && (rr.Deleted == 0 || rr.Deleted == null)
                          && (ur.Deleted == 0 || ur.Deleted == null)
                    select (Guid?)rr.Guid)
                .FirstOrDefaultAsync(token).ConfigureAwait(false);

            if (roleRegistryGuid is null)
            {
                return [];
            }

            return await new GetCarriedPermissionsByRoleRegistryGuidQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(roleRegistryGuid.Value, token).ConfigureAwait(false);
        }
    }
}
