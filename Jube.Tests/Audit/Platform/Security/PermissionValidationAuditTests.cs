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

using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using DataPermissionValidation = Jube.Data.Security.PermissionValidation;

namespace Jube.Test.Audit.Platform.Security
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PermissionValidationAuditTests(DatabaseFixture fixture)
    {
        [Fact]
        public async Task ADeletedRolePermissionAndAnInactiveRoleEachShrinkTheSetAsync()
        {
            var role = await AuditRoles.InsertAsync(fixture, [1, 44]);
            var validation = new DataPermissionValidation();

            await using (var db = fixture.GetDbContext())
            {
                var first = await validation.GetPermissionsAsync(db, role.UserName, TestLog.NoOp);

                first.Permissions.Should().BeEquivalentTo([1, 44]);
                first.Landlord.Should().BeFalse();

                await db.RoleRegistryPermission
                    .Where(w => w.RoleRegistryId == role.RoleId && w.PermissionSpecificationId == 44)
                    .Set(s => s.Deleted, (byte?)1).UpdateAsync();
            }

            await using (var db = fixture.GetDbContext())
            {
                (await validation.GetPermissionsAsync(db, role.UserName, TestLog.NoOp)).Permissions
                    .Should().BeEquivalentTo([1]);

                await db.RoleRegistry.Where(w => w.Id == role.RoleId).Set(s => s.Active, (byte?)0).UpdateAsync();
            }

            await using (var db = fixture.GetDbContext())
            {
                var last = await validation.GetPermissionsAsync(db, role.UserName, TestLog.NoOp);

                last.Permissions.Should().BeEmpty();
                last.Landlord.Should().BeFalse();
            }
        }

        [Fact]
        public async Task ALandlordHoldsEverySpecificationInTheDatabaseAsync()
        {
            await using var db = fixture.GetDbContext();
            var all = await db.PermissionSpecification.Select(s => s.Id).ToListAsync();

            var landlord = await new DataPermissionValidation().GetPermissionsAsync(db, fixture.Seed.LandlordUser,
                TestLog.NoOp);

            landlord.Landlord.Should().BeTrue();
            landlord.Permissions.Should().BeEquivalentTo(all);
            all.Should().NotBeEmpty();
        }

        [Fact]
        public async Task ABlockedUserHoldsNoPermissionAtAllAsync()
        {
            var role = await AuditRoles.InsertAsync(fixture, [1, 44]);

            await using var db = fixture.GetDbContext();
            await db.UserRegistry.Where(w => w.Name == role.UserName).Set(s => s.PasswordLocked, (byte?)1)
                .UpdateAsync();

            (await new DataPermissionValidation().GetPermissionsAsync(db, role.UserName, TestLog.NoOp)).Permissions
                .Should().BeEmpty();
        }
    }
}