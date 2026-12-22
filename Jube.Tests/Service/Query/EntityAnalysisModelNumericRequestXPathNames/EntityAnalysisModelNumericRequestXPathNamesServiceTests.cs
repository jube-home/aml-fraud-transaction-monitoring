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
using Jube.Data.Context;
using Jube.Service.Agent.ServiceToolCatalogue;
using Jube.Service.Exceptions.Query.EntityAnalysisModelNumericRequestXPathNames;
using Jube.Service.Query.EntityAnalysisModelNumericRequestXPathNames;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Query.EntityAnalysisModelNumericRequestXPathNames
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EntityAnalysisModelNumericRequestXPathNamesServiceTests(
        DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> modelIds = [];
        private readonly List<int> xpathIds = [];
        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.EntityAnalysisModelRequestXpath.Where(w => xpathIds.Contains(w.Id)).DeleteAsync();
            await dbContext.EntityAnalysisModel.Where(w => modelIds.Contains(w.Id)).DeleteAsync();
            var roleIdsNullable = createdRoleIds.Select(id => (int?)id).ToList();
            await dbContext.RoleRegistryPermission.Where(w => roleIdsNullable.Contains(w.RoleRegistryId)).DeleteAsync();
            await dbContext.UserInTenant.Where(w => createdUserNames.Contains(w.User)).DeleteAsync();
            await dbContext.UserRegistry.Where(w => createdUserNames.Contains(w.Name)).DeleteAsync();
            await dbContext.RoleRegistry.Where(w => createdRoleIds.Contains(w.Id)).DeleteAsync();
            await dbContext.TenantRegistry.Where(w => createdTenantIds.Contains(w.Id)).DeleteAsync();
        }

        private static Task<EntityAnalysisModelNumericRequestXPathNamesService>
            BuildServiceAsync(
                DbContext dbContext, string? userName, ILog? log = null, ILog? auditLog = null,
                IServiceChangeBus? serviceChangeBus = null)
        {
            return EntityAnalysisModelNumericRequestXPathNamesService.CreateAsync(dbContext,
                userName, log ?? TestLog.NoOp, localizers,
                serviceChangeBus ?? new NullServiceChangeBus(), auditLog ?? TestLog.NoOp);
        }

        private static Task<int> TenantOfAsync(DbContext dbContext, string userName)
        {
            return dbContext.UserInTenant.Where(w => w.User == userName)
                .Select(s => s.TenantRegistryId).FirstAsync();
        }

        private async Task<int> CreateModelAsync(DbContext dbContext, int tenantRegistryId)
        {
            var id = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}Model{Guid.NewGuid():N}"[..40],
                Guid = Guid.NewGuid(),
                TenantRegistryId = tenantRegistryId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            modelIds.Add(id);

            return id;
        }

        private async Task AddXpathAsync(DbContext dbContext, int modelId, string name, int dataTypeId,
            byte searchKey, byte deleted = 0)
        {
            xpathIds.Add(await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.EntityAnalysisModelRequestXpath
            {
                EntityAnalysisModelId = modelId,
                Name = name,
                DataTypeId = dataTypeId,
                XPath = "$." + name,
                SearchKey = searchKey,
                Active = 1,
                Locked = 0,
                Deleted = deleted,
                Version = 1,
                Guid = Guid.NewGuid(),
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            }));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync(string? userName)
        {
            await using var dbContext = fx.GetDbContext();
            var log = new TestLog();

            var ex = await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                EntityAnalysisModelNumericRequestXPathNamesService.CreateAsync(dbContext,
                    userName, log, localizers,
                    new NullServiceChangeBus(), TestLog.NoOp));

            ex.Code.Should().Be("NotAuthenticated");
            log.Entries.Should().Contain(e => e.Level == "WARN");
            log.Entries.Should().NotContain(e => e.Level == "ERROR");
        }

        [Fact]
        public async Task CreateWithUserHavingNoTenantThrowsNotAuthenticatedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                BuildServiceAsync(dbContext, fx.Seed.UserNoTenant));
        }

        [Fact]
        public async Task CreateWithUnknownUserThrowsNotAuthenticatedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                BuildServiceAsync(dbContext, fx.Seed.UnknownUser));
        }

        [Fact]
        public async Task GetAsyncThrowsForbiddenWhenPermissionMissingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithoutPermission);

            var ex = await Assert.ThrowsAsync<ForbiddenException>(() => service.GetAsync(1));

            ex.Code.Should().Be("PermissionDenied");
            ex.RequiredSpecifications.Should().BeEquivalentTo([11, 17, 4, 12]);
        }

        [Theory]
        [InlineData(11)]
        [InlineData(17)]
        [InlineData(4)]
        [InlineData(12)]
        public async Task AnyOneOfTheFourPermissionsSufficesAsync(int spec)
        {
            await using var dbContext = fx.GetDbContext();
            var userName = await CreateUserWithExactPermissionAsync(dbContext, spec);
            var service = await BuildServiceAsync(dbContext, userName);

            var result = await service.GetAsync(-1);

            result.Should().BeEmpty();
        }

        [Fact]
        public async Task UnrelatedPermissionAloneIsForbiddenAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var userName = await CreateUserWithExactPermissionAsync(dbContext, 36);
            var service = await BuildServiceAsync(dbContext, userName);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.GetAsync(-1));
        }

        private readonly List<int> createdRoleIds = [];
        private readonly List<int> createdTenantIds = [];
        private readonly List<string> createdUserNames = [];

        private async Task<string> CreateUserWithExactPermissionAsync(DbContext dbContext,
            int permissionSpecificationId)
        {
            var suffix = Guid.NewGuid().ToString("N")[..8];

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}XnTenant{suffix}", Active = 1, Locked = 0, Deleted = 0,
                Landlord = 0, Version = 1, CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });
            createdTenantIds.Add(tenantId);
            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.RoleRegistry
            {
                Guid = roleGuid, Name = $"{DatabaseFixture.Prefix}XnRole{suffix}", Active = 1, Locked = 0,
                Deleted = 0, TenantRegistryId = tenantId, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            createdRoleIds.Add(roleId);

            await dbContext.InsertAsync(new Data.Poco.RoleRegistryPermission
            {
                Guid = Guid.NewGuid(), PermissionSpecificationId = permissionSpecificationId,
                RoleRegistryId = roleId, Active = 1, Locked = 0, Deleted = 0, Version = 1,
                CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });

            var userName = $"{DatabaseFixture.Prefix}XnUser{suffix}";

            await dbContext.InsertAsync(new Data.Poco.UserRegistry
            {
                Guid = Guid.NewGuid(), RoleRegistryGuid = roleGuid, Name = userName,
                Email = $"{userName}@example.invalid", Password = "not-used-by-permission-checks", Active = 1,
                PasswordLocked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            createdUserNames.Add(userName);
            await dbContext.InsertAsync(new Data.Poco.UserInTenant { User = userName, TenantRegistryId = tenantId });

            return userName;
        }

        [Fact]
        public async Task OnlyActiveIntegerAndFloatFieldsOfTheModelAreListedByNameAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenantId = await TenantOfAsync(dbContext, fx.Seed.UserWithPermission);
            var modelId = await CreateModelAsync(dbContext, tenantId);
            var otherModelId = await CreateModelAsync(dbContext, tenantId);
            await AddXpathAsync(dbContext, modelId, "XpFloat", 3, 0);
            await AddXpathAsync(dbContext, modelId, "XpInteger", 2, 0);
            await AddXpathAsync(dbContext, modelId, "XpStringExcluded", 1, 0);
            await AddXpathAsync(dbContext, modelId, "XpDeletedExcluded", 2, 0, 1);
            await AddXpathAsync(dbContext, otherModelId, "XpOtherModel", 2, 0);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var result = await service.GetAsync(modelId);

            result.Select(r => (r.Name, r.DataTypeId)).Should().Equal(("XpFloat", 3), ("XpInteger", 2));
        }

        [Fact]
        public async Task AnotherTenantsModelYieldsNothingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenantB = await TenantOfAsync(dbContext, fx.Seed.UserTenantB);
            var modelB = await CreateModelAsync(dbContext, tenantB);
            await AddXpathAsync(dbContext, modelB, "XpOnlyB", 2, 0);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            (await service.GetAsync(modelB)).Should().BeEmpty();
        }

        [Fact]
        public void CatalogueRegistersTheOperation()
        {
            ServiceToolCatalogue.All.Select(tool => tool.Name).Should()
                .Contain("EntityAnalysisModelNumericRequestXPathNamesGet");
        }
    }
}