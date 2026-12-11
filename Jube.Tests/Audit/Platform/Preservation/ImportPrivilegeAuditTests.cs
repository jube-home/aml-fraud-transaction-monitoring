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
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Preservation;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Audit.Platform.Preservation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ImportPrivilegeAuditTests(DatabaseFixture fixture)
    {
        private readonly PreservationHarness harness = new(fixture);

        [Fact]
        public async Task APackageCarryingARoleWithAPermissionTheImporterLacksIsRefusedAndWritesNoRoleAsync()
        {
            var source = await harness.CreateTenantAsync("AuditPeS");
            var target = await harness.CreateTenantAsync("AuditPeT");

            await using (var db = fixture.GetDbContext())
            {
                var roleId = (await db.RoleRegistry.FirstAsync(f => f.Guid == source.RoleGuid)).Id;

                await db.InsertAsync(new RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(), PermissionSpecificationId = 44, RoleRegistryId = roleId, Active = 1,
                    Locked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            var bytes = await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(advancedAnalytics: false, roles: true));

            await using var before = fixture.GetDbContext();
            var rolesBefore = await before.RoleRegistry.CountAsync(w => w.TenantRegistryId == target.Id);

            var act = () => harness.ImportAsync(target, bytes);

            (await act.Should().ThrowAsync<Exception>()).Which.GetType().Name.Should().Be("ForbiddenException");

            await using var after = fixture.GetDbContext();
            (await after.RoleRegistry.CountAsync(w => w.TenantRegistryId == target.Id)).Should().Be(rolesBefore);
        }
    }
}
