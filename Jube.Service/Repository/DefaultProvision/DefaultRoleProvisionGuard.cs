/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Service.Exceptions.Repository.DefaultProvision;
using Jube.Service.Security;

namespace Jube.Service.Repository.DefaultProvision
{
    public static class DefaultRoleProvisionGuard
    {
        public static readonly IReadOnlyList<int> RetiredPermissionIds = [27, 41, 42, 43];

        public static async Task<IReadOnlyList<int>> CarriedPermissionsAsync(DbContext dbContext,
            CancellationToken token)
        {
            var templates = await new DefaultRoleRegistryRepository(dbContext).GetAsync(token).ConfigureAwait(false);
            var grants = await new DefaultRoleRegistryPermissionRepository(dbContext).GetAsync(token)
                .ConfigureAwait(false);
            var carried = new HashSet<int>(grants.Select(s => s.PermissionSpecificationId));

            if (templates.All(a => a.EveryPermission != 1))
            {
                return [.. carried.Order()];
            }

            var catalogue = await new PermissionSpecificationRepository(dbContext).GetAsync(token)
                .ConfigureAwait(false);

            foreach (var specification in catalogue.Where(w => !RetiredPermissionIds.Contains(w.Id)
                                                               && !w.Name.StartsWith("Deleted - ",
                                                                   StringComparison.Ordinal)))
            {
                carried.Add(specification.Id);
            }

            return [.. carried.Order()];
        }

        public static async Task EnsureAsync(DbContext dbContext, int tenantRegistryId,
            PermissionValidation permissionValidation, CancellationToken token)
        {
            if (permissionValidation.Landlord)
            {
                return;
            }

            var carried = await CarriedPermissionsAsync(dbContext, token).ConfigureAwait(false);
            var missing = carried.Where(w => !permissionValidation.Holds(w)).ToArray();

            if (missing.Length > 0)
            {
                throw new ForbiddenException(string.Empty, missing);
            }
        }
    }
}