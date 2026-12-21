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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Service.Query.VisualisationDashboard;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using ForbiddenException = Jube.Service.Exceptions.Repository.VisualisationRegistry.ForbiddenException;
using NotAuthenticatedException = Jube.Service.Exceptions.Repository.VisualisationRegistry.NotAuthenticatedException;

namespace Jube.Test.Service.Query.VisualisationDashboard
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class VisualisationDashboardServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const int DirectoryPermissionSpecification = 28;

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> createdRegistryIds = [];
        private readonly List<Guid> createdRegistryGuids = [];
        private readonly List<int> createdRoleRegistryIds = [];
        private readonly List<string> createdUserNames = [];
        private int tenantAId;
        private int tenantBId;
        private string userA = string.Empty;
        private string userB = string.Empty;
        private Guid roleA;
        private Guid roleB;

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            tenantAId = await dbContext.UserInTenant.Where(w => w.User == fx.Seed.UserWithPermission)
                .Select(w => w.TenantRegistryId).FirstAsync();
            tenantBId = await dbContext.UserInTenant.Where(w => w.User == fx.Seed.UserTenantB)
                .Select(w => w.TenantRegistryId).FirstAsync();

            (userA, roleA) = await SeedActorAsync(dbContext, tenantAId, "DashA");
            (userB, roleB) = await SeedActorAsync(dbContext, tenantBId, "DashB");
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.GetTable<Data.Poco.VisualisationRegistryRole>()
                .Where(w => createdRegistryGuids.Contains(w.VisualisationRegistryGuid)).DeleteAsync();
            await dbContext.VisualisationRegistryParameter
                .Where(w => w.VisualisationRegistryId != null &&
                            createdRegistryIds.Contains(w.VisualisationRegistryId.Value)).DeleteAsync();
            await dbContext.VisualisationRegistryDatasource
                .Where(w => w.VisualisationRegistryId != null &&
                            createdRegistryIds.Contains(w.VisualisationRegistryId.Value)).DeleteAsync();
            await dbContext.VisualisationRegistry.Where(w => createdRegistryIds.Contains(w.Id)).DeleteAsync();
            await dbContext.UserInTenant.Where(w => createdUserNames.Contains(w.User)).DeleteAsync();
            await dbContext.UserRegistry.Where(w => createdUserNames.Contains(w.Name)).DeleteAsync();
            await dbContext.RoleRegistryPermission
                .Where(w => w.RoleRegistryId != null && createdRoleRegistryIds.Contains(w.RoleRegistryId.Value))
                .DeleteAsync();
            await dbContext.RoleRegistry.Where(w => createdRoleRegistryIds.Contains(w.Id)).DeleteAsync();
        }

        [Fact]
        public async Task GetAllReturnsEachVisibleRegistryWithItsParametersAndTilesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var registry = await SeedRegistryAsync(dbContext, tenantAId, roleA);
            var parameterId = await SeedParameterAsync(dbContext, registry);
            var tileId = await SeedTileAsync(dbContext, registry);
            var service = await BuildServiceAsync(dbContext, userA);

            var dashboards = await service.GetAllAsync();

            var dashboard = dashboards.Should().ContainSingle(w => w.Registry.Id == registry).Subject;
            dashboard.Parameters.Should().ContainSingle(w => w.Id == parameterId);
            dashboard.Tiles.Should().ContainSingle(w => w.Id == tileId);
        }

        [Fact]
        public async Task GetAllLeavesOutInactiveAndDeletedRowsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var registry = await SeedRegistryAsync(dbContext, tenantAId, roleA);
            var inactive = await SeedRegistryAsync(dbContext, tenantAId, roleA, active: 0);
            var deleted = await SeedRegistryAsync(dbContext, tenantAId, roleA, deleted: 1);
            await SeedParameterAsync(dbContext, registry, active: 0);
            await SeedParameterAsync(dbContext, registry, deleted: 1);
            await SeedTileAsync(dbContext, registry, active: 0);
            await SeedTileAsync(dbContext, registry, deleted: 1);
            var service = await BuildServiceAsync(dbContext, userA);

            var dashboards = await service.GetAllAsync();

            dashboards.Should().NotContain(w => w.Registry.Id == inactive || w.Registry.Id == deleted);
            var dashboard = dashboards.Should().ContainSingle(w => w.Registry.Id == registry).Subject;
            dashboard.Parameters.Should().BeEmpty();
            dashboard.Tiles.Should().BeEmpty();
        }

        [Fact]
        public async Task GetAllIsScopedToTheCallersTenantAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var registryA = await SeedRegistryAsync(dbContext, tenantAId, roleA);
            var registryB = await SeedRegistryAsync(dbContext, tenantBId, roleB);
            var service = await BuildServiceAsync(dbContext, userB);

            var dashboards = await service.GetAllAsync();

            dashboards.Should().Contain(w => w.Registry.Id == registryB)
                .And.NotContain(w => w.Registry.Id == registryA);
        }

        [Fact]
        public async Task GetAllLeavesOutARegistryNoRoleOfTheCallerIsGrantedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var ungranted = await SeedRegistryAsync(dbContext, tenantAId, null);
            var service = await BuildServiceAsync(dbContext, userA);

            var dashboards = await service.GetAllAsync();

            dashboards.Should().NotContain(w => w.Registry.Id == ungranted);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync(string? userName)
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() => BuildServiceAsync(dbContext, userName));
        }

        [Fact]
        public async Task GetAllWithoutPermissionThrowsForbiddenAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithoutPermission);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.GetAllAsync());
        }

        private static Task<VisualisationDashboardService> BuildServiceAsync(DbContext dbContext, string? userName)
        {
            var dynamicEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>());

            return VisualisationDashboardService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), dynamicEnvironment);
        }

        private async Task<(string UserName, Guid RoleGuid)> SeedActorAsync(DbContext dbContext,
            int tenantRegistryId, string label)
        {
            var suffix = Guid.NewGuid().ToString("N")[..8];
            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.RoleRegistry
            {
                Guid = roleGuid,
                Name = $"{DatabaseFixture.Prefix}Role{label}{suffix}",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                TenantRegistryId = tenantRegistryId,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            createdRoleRegistryIds.Add(roleId);

            await dbContext.InsertAsync(new Data.Poco.RoleRegistryPermission
            {
                Guid = Guid.NewGuid(),
                PermissionSpecificationId = DirectoryPermissionSpecification,
                RoleRegistryId = roleId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            var userName = $"{DatabaseFixture.Prefix}User{label}{suffix}";

            await dbContext.InsertAsync(new Data.Poco.UserRegistry
            {
                Guid = Guid.NewGuid(),
                RoleRegistryGuid = roleGuid,
                Name = userName,
                Email = $"{userName}@example.invalid",
                Password = "not-used-by-permission-checks",
                Active = 1,
                PasswordLocked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertAsync(new Data.Poco.UserInTenant
            {
                User = userName,
                TenantRegistryId = tenantRegistryId
            });
            createdUserNames.Add(userName);

            return (userName, roleGuid);
        }

        private async Task<int> SeedRegistryAsync(DbContext dbContext, int tenantRegistryId, Guid? grantedRole,
            byte active = 1, byte deleted = 0)
        {
            var guid = Guid.NewGuid();

            var id = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.VisualisationRegistry
            {
                Guid = guid,
                Name = $"{DatabaseFixture.Prefix}Dash{Guid.NewGuid():N}"[..40],
                TenantRegistryId = tenantRegistryId,
                Active = active,
                Locked = 0,
                Deleted = deleted,
                Columns = 6,
                ColumnWidth = 300,
                RowHeight = 300,
                ContextKindId = 2,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            createdRegistryIds.Add(id);
            createdRegistryGuids.Add(guid);

            if (grantedRole.HasValue)
            {
                await dbContext.InsertAsync(new Data.Poco.VisualisationRegistryRole
                {
                    Guid = Guid.NewGuid(),
                    VisualisationRegistryGuid = guid,
                    RoleRegistryGuid = grantedRole.Value,
                    Deleted = 0,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            return id;
        }

        private static Task<int> SeedParameterAsync(DbContext dbContext, int registryId, byte active = 1,
            byte deleted = 0)
        {
            return dbContext.InsertWithInt32IdentityAsync(new Data.Poco.VisualisationRegistryParameter
            {
                Guid = Guid.NewGuid(),
                VisualisationRegistryId = registryId,
                Name = $"{DatabaseFixture.Prefix}Param{Guid.NewGuid():N}"[..40],
                DataTypeId = 1,
                Required = 0,
                Active = active,
                Locked = 0,
                Deleted = deleted,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
        }

        private static Task<int> SeedTileAsync(DbContext dbContext, int registryId, byte active = 1,
            byte deleted = 0)
        {
            return dbContext.InsertWithInt32IdentityAsync(new Data.Poco.VisualisationRegistryDatasource
            {
                Guid = Guid.NewGuid(),
                VisualisationRegistryId = registryId,
                Name = $"{DatabaseFixture.Prefix}Tile{Guid.NewGuid():N}"[..40],
                Command = "SELECT 1",
                ColumnSpan = 1,
                RowSpan = 1,
                Priority = 1,
                Active = active,
                Locked = 0,
                Deleted = deleted,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
        }
    }
}