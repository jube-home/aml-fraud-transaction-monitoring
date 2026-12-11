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
    public static class AuditUsers
    {
        public static async Task<int> InsertAsync(DatabaseFixture fixture, string name, byte active = 1,
            byte passwordLocked = 0, byte deleted = 0)
        {
            await using var db = fixture.GetDbContext();

            var roleGuid = (await db.UserRegistry.FirstAsync(f => f.Name == fixture.Seed.UserWithPermission))
                .RoleRegistryGuid;

            return await db.InsertWithInt32IdentityAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(),
                RoleRegistryGuid = roleGuid,
                Name = name,
                Email = $"{name}@example.invalid",
                Password = "not-used",
                Active = active,
                PasswordLocked = passwordLocked,
                Deleted = deleted,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
        }

        public static async Task<int> InsertApiKeyAsync(DatabaseFixture fixture, int userRegistryId, string hash)
        {
            await using var db = fixture.GetDbContext();

            return await db.InsertWithInt32IdentityAsync(new UserRegistryApiKey
            {
                Guid = Guid.NewGuid(),
                Name = "ZzTestApiKey",
                UserRegistryId = userRegistryId,
                ApiKey = hash,
                ApiKeyDisplay = "ZzTest",
                ApiKeyVersionId = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix,
                Deleted = 0
            });
        }
    }
}
