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
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB.Data;

namespace Jube.Data.Query.GetUserNamesByTenantRegistryIdAndPermissionSpecificationIdQuery
{
    public class GetUserNamesByTenantRegistryIdAndPermissionSpecificationIdQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT DISTINCT u."Name"
                                   FROM "UserRegistry" u
                                   JOIN "UserInTenant" t ON t."User" = u."Name" AND t."TenantRegistryId" = @tenant
                                   JOIN "RoleRegistry" rr ON rr."Guid" = u."RoleRegistryGuid" AND (rr."Deleted" IS NULL OR rr."Deleted" = 0)
                                   JOIN "RoleRegistryPermission" p ON p."RoleRegistryId" = rr."Id"
                                       AND p."PermissionSpecificationId" = @permission AND (p."Deleted" IS NULL OR p."Deleted" = 0)
                                   WHERE (u."Deleted" IS NULL OR u."Deleted" = 0) AND (u."Active" IS NULL OR u."Active" = 1)
                                   """;

        public Task<List<string>> ExecuteAsync(int tenantRegistryId, int permissionSpecificationId,
            CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<string>(Sql, token,
                new DataParameter("tenant", tenantRegistryId),
                new DataParameter("permission", permissionSpecificationId));
        }
    }
}