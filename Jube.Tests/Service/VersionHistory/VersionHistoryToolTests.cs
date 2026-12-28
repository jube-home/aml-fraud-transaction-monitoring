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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Service.Exceptions.Query.EntityVersionHistory;
using Jube.Service.Query.TenantRegistryVersionHistory;
using Jube.Service.Query.UserRegistryVersionHistory;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.VersionHistory
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class VersionHistoryToolTests(DatabaseFixture fx)
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        [Fact]
        public async Task TheTenantVersionsComeBackNewestFirstAsNamedFieldsAndAreForTheLandlordOnlyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var repository = new TenantRegistryRepository(dbContext, fx.Seed.UserWithPermission);

            var tenant = await repository.InsertAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}Tenant{Guid.NewGuid():N}"[..40], Active = 1, Locked = 0, Deleted = 0,
                Landlord = 0
            });

            tenant.Name = $"{DatabaseFixture.Prefix}TenantOnce{Guid.NewGuid():N}"[..40];
            await repository.UpdateAsync(tenant);
            tenant.Name = $"{DatabaseFixture.Prefix}TenantTwice{Guid.NewGuid():N}"[..40];
            await repository.UpdateAsync(tenant);

            var service = await TenantRegistryVersionHistoryService.CreateAsync(dbContext, fx.Seed.LandlordUser,
                TestLog.NoOp, localizers);

            var versions = await service.ListVersionsAsync(tenant.Id);

            versions.Should().HaveCount(2);
            ((int)versions[0]["Id"]!).Should().BeGreaterThan((int)versions[1]["Id"]!);
            ((string)versions[0]["Name"]!).Should().Contain("TenantOnce");
            ((string)versions[1]["Name"]!).Should().NotContain("TenantOnce");
            versions[0].Should().ContainKey("CreatedUser");

            await using var ownDb = fx.GetDbContext();

            var ownService = await TenantRegistryVersionHistoryService.CreateAsync(ownDb,
                fx.Seed.UserWithPermission, TestLog.NoOp, localizers);

            await Assert.ThrowsAsync<ForbiddenException>(() => ownService.ListVersionsAsync(tenant.Id));
        }

        [Fact]
        public async Task TheVersionsOfAUserNeverCarryThePasswordAndAnotherTenantsUserIsEmptyAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var user = await dbContext.GetTable<UserRegistry>()
                .FirstAsync(u => u.Name == fx.Seed.UserWithPermission);

            await dbContext.InsertAsync(new UserRegistryVersion
            {
                UserRegistryId = user.Id, RoleRegistryGuid = user.RoleRegistryGuid, Name = user.Name,
                Email = user.Email, Password = "PASSWORD-HASH-MUST-NOT-LEAK", Version = 9, Active = 1, Deleted = 0,
                CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });

            var service = await UserRegistryVersionHistoryService.CreateAsync(dbContext, fx.Seed.UserWithPermission,
                TestLog.NoOp, localizers);

            var versions = await service.ListVersionsAsync(user.Id);

            versions.Should().NotBeEmpty();
            versions.Should().OnlyContain(v => !v.ContainsKey("Password"));
            versions.SelectMany(v => v.Values).Should().NotContain("PASSWORD-HASH-MUST-NOT-LEAK");
            // codeql[cs/inefficient-containskey]
            versions.Should().Contain(v => v.ContainsKey("Name") && (string?)v["Name"] == user.Name);

            await using var otherDb = fx.GetDbContext();

            var otherTenant = await UserRegistryVersionHistoryService.CreateAsync(otherDb, fx.Seed.UserTenantB,
                TestLog.NoOp, localizers);

            (await otherTenant.ListVersionsAsync(user.Id)).Should().BeEmpty();
        }

        [Fact]
        public async Task AUserWithoutThePermissionIsRefusedTheVersionsAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var user = await dbContext.GetTable<UserRegistry>()
                .FirstAsync(u => u.Name == fx.Seed.UserWithPermission);

            var service = await UserRegistryVersionHistoryService.CreateAsync(dbContext,
                fx.Seed.UserWithoutPermission, TestLog.NoOp, localizers);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.ListVersionsAsync(user.Id));
        }
    }
}