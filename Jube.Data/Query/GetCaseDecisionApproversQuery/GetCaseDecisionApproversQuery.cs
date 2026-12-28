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

namespace Jube.Data.Query.GetCaseDecisionApproversQuery
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Async;

    public class GetCaseDecisionApproversQuery(DbContext dbContext, int tenantRegistryId)
    {
        public Task<List<string>> ExecuteAsync(
            string roleName, IReadOnlyCollection<int> requiredPermissions, CancellationToken token = default)
        {
            var permissions = requiredPermissions.Distinct().ToList();

            var roles = dbContext.RoleRegistry.Where(r => r.TenantRegistryId == tenantRegistryId
                                                          && r.Name == roleName && r.Active == 1
                                                          && (r.Deleted == 0 || r.Deleted == null));

            return (from u in dbContext.UserRegistry
                    join r in roles on u.RoleRegistryGuid equals r.Guid
                    where u.Active == 1 && (u.Deleted == 0 || u.Deleted == null)
                                        && (u.PasswordLocked == 0 || u.PasswordLocked == null)
                                        && dbContext.UserInTenant.Any(t =>
                                            t.User == u.Name && t.TenantRegistryId == tenantRegistryId)
                                        && dbContext.RoleRegistryPermission
                                            .Where(rp => rp.RoleRegistryId == r.Id && rp.Active == 1
                                                && (rp.Deleted == 0 || rp.Deleted == null)
                                                // codeql[cs/dereferenced-value-may-be-null]
                                                && permissions.Contains((int)rp.PermissionSpecificationId))
                                            .Select(rp => rp.PermissionSpecificationId).Distinct().Count() ==
                                        permissions.Count
                    orderby u.Name
                    select u.Name)
                .Distinct()
                .ToListAsync(token);
        }
    }
}