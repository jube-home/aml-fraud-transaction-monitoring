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
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Migrations.Branches.CaseTakeOver;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseTakeOverMigrationTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const int Permission = GrantCaseSupervisionToAdministrators.PermissionSpecificationId;
        private readonly List<int> roles = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var db = fx.GetDbContext();
            await db.RoleRegistryPermission.Where(w => roles.Contains(w.RoleRegistryId!.Value)).DeleteAsync();
            await db.RoleRegistry.Where(w => roles.Contains(w.Id)).DeleteAsync();

            await db.GetTable<PermissionSpecification>().Where(w => w.Id == 42)
                .Set(s => s.Name, "Deleted - no effect (OpenTelemetry Log Counter is landlord only)").UpdateAsync();
            await db.GetTable<PermissionSpecification>().Where(w => w.Id == 43)
                .Set(s => s.Name, "Deleted - no effect (OpenTelemetry Exclude is landlord only)").UpdateAsync();
        }

        private async Task<int> RoleAsync(string name, byte deleted = 0)
        {
            await using var db = fx.GetDbContext();
            var tenantId = await db.UserInTenant.Where(w => w.User == fx.Seed.UserWithPermission)
                .Select(s => s.TenantRegistryId).FirstAsync();

            var id = await db.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = Guid.NewGuid(), Name = name, Active = 1, Locked = 0, Deleted = deleted, TenantRegistryId = tenantId,
                Version = 1, CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });

            roles.Add(id);

            return id;
        }

        private async Task GrantAsync(int roleId, byte deleted)
        {
            await using var db = fx.GetDbContext();

            await db.InsertAsync(new RoleRegistryPermission
            {
                Guid = Guid.NewGuid(), RoleRegistryId = roleId, PermissionSpecificationId = Permission, Active = 1,
                Locked = 0, Deleted = deleted, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
        }

        private async Task RunAsync(string sql)
        {
            await using var db = fx.GetDbContext();
            await db.ExecuteAsync(sql);
        }

        private async Task<List<RoleRegistryPermission>> GrantsAsync(int roleId)
        {
            await using var db = fx.GetDbContext();

            return await db.RoleRegistryPermission
                .Where(w => w.RoleRegistryId == roleId && w.PermissionSpecificationId == Permission).ToListAsync();
        }

        [Fact]
        public async Task AnAdministratorRoleWithoutPermission18IsGrantedItOnceAndARepeatChangesNothingAsync()
        {
            var role = await RoleAsync("Administrator");

            await RunAsync(GrantCaseSupervisionToAdministrators.Sql);

            var granted = (await GrantsAsync(role)).Should().ContainSingle().Which;
            granted.Active.Should().Be(1);
            granted.CreatedUser.Should().Be("Administrator");
            granted.Guid.Should().NotBe(Guid.Empty);
            granted.Version.Should().Be(1);

            await RunAsync(GrantCaseSupervisionToAdministrators.Sql);

            (await GrantsAsync(role)).Should().ContainSingle().Which.Id.Should().Be(granted.Id);
        }

        [Fact]
        public async Task AnExistingActiveGrantIsLeftAloneAndADeletedGrantIsNeverRevivedOrDuplicatedAsync()
        {
            var active = await RoleAsync("Administrator");
            await GrantAsync(active, 0);
            var deleted = await RoleAsync("Administrator");
            await GrantAsync(deleted, 1);

            await RunAsync(GrantCaseSupervisionToAdministrators.Sql);

            (await GrantsAsync(active)).Should().ContainSingle().Which.Deleted.Should().Be(0);
            (await GrantsAsync(deleted)).Should().ContainSingle().Which.Deleted.Should().Be(1);
        }

        [Fact]
        public async Task ADeletedAdministratorRoleAndAnyOtherRoleAreNotGrantedAnythingAsync()
        {
            var deletedAdministrator = await RoleAsync("Administrator", 1);
            var analyst = await RoleAsync($"{DatabaseFixture.Prefix}Analyst");

            await RunAsync(GrantCaseSupervisionToAdministrators.Sql);

            (await GrantsAsync(deletedAdministrator)).Should().BeEmpty();
            (await GrantsAsync(analyst)).Should().BeEmpty();
        }

        [Fact]
        public async Task TheTelemetryPermissionsAreRenamedFromRetiredToDeletedAndARepeatOrACustomNameIsLeftAloneAsync()
        {
            await using var db = fx.GetDbContext();
            await db.GetTable<PermissionSpecification>().Where(w => w.Id == 42)
                .Set(s => s.Name, "Retired - no effect (OpenTelemetry Log Counter is landlord only)").UpdateAsync();
            await db.GetTable<PermissionSpecification>().Where(w => w.Id == 43)
                .Set(s => s.Name, "A name an administrator chose").UpdateAsync();

            await RunAsync(NameDeletedPermissionsAsDeleted.Sql);
            await RunAsync(NameDeletedPermissionsAsDeleted.Sql);

            (await db.GetTable<PermissionSpecification>().FirstAsync(w => w.Id == 42)).Name.Should()
                .Be("Deleted - no effect (OpenTelemetry Log Counter is landlord only)");
            (await db.GetTable<PermissionSpecification>().FirstAsync(w => w.Id == 43)).Name.Should()
                .Be("A name an administrator chose");
            (await db.GetTable<PermissionSpecification>().Where(w => w.Name.StartsWith("Retired")).CountAsync())
                .Should().Be(0);
        }
    }
}
