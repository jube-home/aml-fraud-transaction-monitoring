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
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Test.Audit.Platform.Support
{
    public sealed record AuditRole(string UserName, int RoleId, int TenantId);

    public static class AuditRoles
    {
        public static async Task<AuditRole> InsertAsync(DatabaseFixture fixture, int[] permissions)
        {
            await using var db = fixture.GetDbContext();

            var tenantId = (await db.UserInTenant.FirstAsync(f => f.User == fixture.Seed.UserWithPermission))
                .TenantRegistryId;

            var guid = Guid.NewGuid();
            var name = $"ZzTestRoleUser{Guid.NewGuid():N}";

            var roleId = await db.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = guid, Name = name, Active = 1, Locked = 0, Deleted = 0, TenantRegistryId = tenantId,
                Version = 1, CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });

            foreach (var permission in permissions)
            {
                await db.InsertAsync(new RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(), PermissionSpecificationId = permission, RoleRegistryId = roleId, Active = 1,
                    Locked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            await db.InsertWithInt32IdentityAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(), RoleRegistryGuid = guid, Name = name, Email = $"{name}@example.invalid",
                Password = "not-used", Active = 1, PasswordLocked = 0, Deleted = 0, Version = 1,
                CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });

            await db.InsertAsync(new UserInTenant { User = name, TenantRegistryId = tenantId });

            return new AuditRole(name, roleId, tenantId);
        }
    }
}
