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

using Jube.Data.Context;
using LinqToDB.Data;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Jube.Data.Query.GetCaseWorkflowSupervisorUserNamesQuery
{
    public class GetCaseWorkflowSupervisorUserNamesQuery(DbContext dbContext)
    {
        public Task<List<string>> ExecuteAsync(int tenantRegistryId, Guid caseWorkflowGuid,
            int supervisionPermission, CancellationToken token = default)
        {
            const string sql = """
                               SELECT DISTINCT u."Name"
                               FROM "UserRegistry" u
                               JOIN "UserInTenant" t ON t."User" = u."Name" AND t."TenantRegistryId" = @tenant
                               JOIN "RoleRegistry" rr ON rr."Guid" = u."RoleRegistryGuid" AND (rr."Deleted" IS NULL OR rr."Deleted" = 0)
                               JOIN "RoleRegistryPermission" p ON p."RoleRegistryId" = rr."Id"
                                   AND p."PermissionSpecificationId" = @permission
                                   AND (p."Deleted" IS NULL OR p."Deleted" = 0)
                               JOIN "CaseWorkflowRole" cr ON cr."RoleRegistryGuid" = rr."Guid" AND cr."CaseWorkflowGuid" = @workflow
                                   AND (cr."Deleted" IS NULL OR cr."Deleted" = 0)
                               WHERE (u."Deleted" IS NULL OR u."Deleted" = 0) AND (u."Active" IS NULL OR u."Active" = 1)
                               """;

            return dbContext.QueryToListAsync<string>(sql, token,
                new DataParameter("tenant", tenantRegistryId),
                new DataParameter("permission", supervisionPermission),
                new DataParameter("workflow", caseWorkflowGuid));
        }
    }
}