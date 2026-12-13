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

namespace Jube.Data.Query.GetRolesWithUsersByPermissionSpecificationIdQuery
{
    public class GetRolesWithUsersByPermissionSpecificationIdQuery(DbContext dbContext)
    {
        public async Task<List<GetRolesWithUsersByPermissionSpecificationIdQueryDto>> ExecuteAsync(
            int tenantRegistryId, int permissionSpecificationId, CancellationToken token = default)
        {
            var roles = await (from role in dbContext.RoleRegistry
                    join grant in dbContext.RoleRegistryPermission on role.Id equals grant.RoleRegistryId
                    where role.TenantRegistryId == tenantRegistryId && (role.Deleted == 0 || role.Deleted == null)
                                                                    && role.Active == 1
                                                                    && grant.PermissionSpecificationId ==
                                                                    permissionSpecificationId
                                                                    && (grant.Deleted == 0 || grant.Deleted == null)
                                                                    && grant.Active == 1
                    select new GetRolesWithUsersByPermissionSpecificationIdQueryDto
                    {
                        Id = role.Id,
                        Guid = role.Guid,
                        Name = role.Name
                    })
                .Distinct().ToListAsync(token).ConfigureAwait(false);

            foreach (var role in roles)
            {
                role.PermissionSpecificationIds =
                [
                    .. await dbContext.RoleRegistryPermission
                        .Where(w => w.RoleRegistryId == role.Id && (w.Deleted == 0 || w.Deleted == null) &&
                                    w.Active == 1)
                        .Select(s => s.PermissionSpecificationId).ToListAsync(token).ConfigureAwait(false)
                ];

                role.UserNames = await dbContext.UserRegistry
                    .Where(w => w.RoleRegistryGuid == role.Guid && (w.Deleted == 0 || w.Deleted == null) &&
                                w.Active == 1)
                    .Select(s => s.Name).ToListAsync(token).ConfigureAwait(false);
            }

            return roles;
        }
    }
}