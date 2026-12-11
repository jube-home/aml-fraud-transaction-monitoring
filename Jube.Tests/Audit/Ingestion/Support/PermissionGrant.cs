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


using System;
using System.Threading.Tasks;
using Jube.Data.Poco;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Test.Audit.Ingestion.Support
{
    public static class PermissionGrant
    {
        public static async Task GrantAsync(DatabaseFixture database, ModelScaffold scaffold, int permission)
        {
            await using var dbContext = database.GetDbContext();

            var granted = await dbContext.RoleRegistryPermission.AnyAsync(w =>
                w.RoleRegistryId == scaffold.RoleRegistryId && w.PermissionSpecificationId == permission);

            if (granted)
            {
                return;
            }

            await dbContext.InsertWithInt32IdentityAsync(new RoleRegistryPermission
            {
                Guid = Guid.NewGuid(),
                RoleRegistryId = scaffold.RoleRegistryId,
                PermissionSpecificationId = permission,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
        }
    }
}
