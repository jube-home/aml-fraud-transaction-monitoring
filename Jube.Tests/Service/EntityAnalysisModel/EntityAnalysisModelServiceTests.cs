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
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Dto.EntityAnalysisModel;
using Jube.Service.Agent.ServiceToolCatalogue;
using Jube.Service.EntityAnalysisModel;
using Jube.Service.Exceptions.EntityAnalysisModel;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Service.Observability;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Reactivity.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.EntityAnalysisModel
{
    using EntityAnalysisModelService = EntityAnalysisModelService;

    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EntityAnalysisModelServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> createdIds = [];
        private readonly List<int> createdRoleRegistryIds = [];
        private readonly List<string> createdUserNames = [];
        private int tenantRegistryId;

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            tenantRegistryId = await dbContext.UserInTenant
                .Where(w => w.User == fx.Seed.UserWithPermission)
                .Select(s => s.TenantRegistryId)
                .FirstAsync();
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var roleIds = createdRoleRegistryIds.Select(id => (int?)id).ToList();
            await dbContext.RoleRegistryPermission.Where(w => roleIds.Contains(w.RoleRegistryId)).DeleteAsync();
            await dbContext.UserInTenant.Where(w => createdUserNames.Contains(w.User)).DeleteAsync();
            await dbContext.UserRegistry.Where(w => createdUserNames.Contains(w.Name)).DeleteAsync();
            await dbContext.RoleRegistry.Where(w => createdRoleRegistryIds.Contains(w.Id)).DeleteAsync();

            await dbContext.EntityApproval.Where(w => createdIds.Contains(w.EntityId ?? 0)
                                                      && w.EntityApprovalKindId ==
                                                      (int)EntityApprovalKind.EntityAnalysisModel).DeleteAsync();

            foreach (var id in createdIds)
            {
                await dbContext.GetTable<EntityAnalysisModelVersion>().Where(w => w.EntityAnalysisModelId == id)
                    .DeleteAsync();

                await dbContext.EntityAnalysisModel.Where(w => w.Id == id).DeleteAsync();
            }
        }

        private static Task<EntityAnalysisModelService> BuildServiceAsync(
            DbContext dbContext, string? userName, ILog? log = null, ILog? auditLog = null,
            IServiceChangeBus? serviceChangeBus = null)
        {
            return EntityAnalysisModelService.CreateAsync(
                dbContext, userName, log ?? TestLog.NoOp, localizers, serviceChangeBus ?? new NullServiceChangeBus(),
                auditLog ?? TestLog.NoOp);
        }

        private async Task<string> CreateUserWithExactPermissionAsync(DbContext dbContext, int specification)
        {
            var suffix = Guid.NewGuid().ToString("N")[..8];
            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = roleGuid, Name = $"{DatabaseFixture.Prefix}EamRole{suffix}", Active = 1, Locked = 0,
                Deleted = 0, TenantRegistryId = tenantRegistryId, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            createdRoleRegistryIds.Add(roleId);

            await dbContext.InsertAsync(new RoleRegistryPermission
            {
                Guid = Guid.NewGuid(), PermissionSpecificationId = specification, RoleRegistryId = roleId,
                Active = 1, Locked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            var userName = $"{DatabaseFixture.Prefix}EamUser{suffix}";

            await dbContext.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(), RoleRegistryGuid = roleGuid, Name = userName,
                Email = $"{userName}@example.invalid", Password = "not-used", Active = 1, PasswordLocked = 0,
                Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });
            createdUserNames.Add(userName);

            await dbContext.InsertAsync(new UserInTenant
                { User = userName, TenantRegistryId = tenantRegistryId });

            return userName;
        }

        private static EntityAnalysisModelDto NewDto(string name, string entryXPath = "$.TxnId",
            string referenceDateXPath = "$.TxnDateTime")
        {
            return new EntityAnalysisModelDto
            {
                Name = name,
                EntryName = "TxnId",
                EntryXPath = entryXPath,
                ReferenceDateName = "TxnDateTime",
                ReferenceDateXPath = referenceDateXPath,
                ReferenceDatePayloadLocationTypeId = 1,
                CacheTtlInterval = 'h',
                CacheFetchLimit = 100,
                CacheTtlIntervalValue = 1,
                MaxResponseElevation = 10,
                MaxResponseElevationInterval = 'd',
                MaxActivationWatcherInterval = 'd',
                ActivationWatcherSample = 1
            };
        }

        private static string UniqueName(string label)
        {
            return $"{DatabaseFixture.Prefix}{label}{Guid.NewGuid():N}"[..40];
        }

        [Fact]
        public async Task InsertPersistsAndReturnsVersionOneAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(UniqueName("Insert")));
            createdIds.Add(saved.Id);

            saved.Id.Should().BeGreaterThan(0);
            saved.Version.Should().Be(1);
            saved.CreatedUser.Should().Be(fx.Seed.UserWithPermission);
            saved.Guid.Should().NotBe(Guid.Empty);
            saved.CreatedDate.Should().NotBeNull();
            saved.CreatedDate!.Value.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        }

        [Fact]
        public async Task GetAllReturnsCreatedRowAndGetByIdReturnsItAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var name = UniqueName("GetAll");
            var saved = await service.InsertAsync(NewDto(name));
            createdIds.Add(saved.Id);

            var all = await service.GetAsync();
            all.Should().Contain(d => d.Id == saved.Id && d.Name == name);

            var byId = await service.GetByIdAsync(saved.Id);
            byId.Should().NotBeNull();
            byId!.Name.Should().Be(name);
        }

        [Fact]
        public async Task UpdateIncrementsVersionAndWritesAuditRowAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(UniqueName("Update")));
            createdIds.Add(saved.Id);

            var dto = NewDto(saved.Name!);
            dto.Id = saved.Id;
            dto.CacheFetchLimit = 250;

            var updated = await service.UpdateAsync(dto);

            updated.Version.Should().Be(2);
            updated.CacheFetchLimit.Should().Be(250);
            updated.Guid.Should().Be(saved.Guid);

            var auditRows = await dbContext.GetTable<EntityAnalysisModelVersion>()
                .Where(w => w.EntityAnalysisModelId == saved.Id).CountAsync();
            auditRows.Should().Be(1);
        }

        [Fact]
        public async Task UpdatePreservesOriginalCreatedAuditButSetsUpdatedUserAndDateAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(UniqueName("AuditTrail")));
            createdIds.Add(saved.Id);

            var dto = NewDto(saved.Name!);
            dto.Id = saved.Id;
            var updated = await service.UpdateAsync(dto);

            updated.CreatedUser.Should().Be(saved.CreatedUser);
            updated.CreatedDate.Should().BeCloseTo(saved.CreatedDate!.Value, TimeSpan.FromSeconds(1));
            updated.UpdatedUser.Should().Be(fx.Seed.UserWithPermission);
            updated.UpdatedDate.Should().NotBeNull();
            updated.UpdatedDate!.Value.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        }

        [Fact]
        public async Task DeleteKeepsRowReachableByIdAndHidesItFromListsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(UniqueName("Delete")));
            createdIds.Add(saved.Id);

            await service.DeleteAsync(saved.Id);

            var byId = await service.GetByIdAsync(saved.Id);
            byId.Should().NotBeNull("a deleted row stays reachable by id so it can be opened and revived");

            var all = await service.GetAsync();
            all.Should().NotContain(d => d.Id == saved.Id);
        }

        [Fact]
        public async Task EveryMethodThrowsForbiddenWhenPermissionMissingAndWritesNoRowAsync()
        {
            await using var writerDb = fx.GetDbContext();
            var writer = await BuildServiceAsync(writerDb, fx.Seed.UserWithPermission);
            var seedRow = await writer.InsertAsync(NewDto(UniqueName("Forbidden")));
            createdIds.Add(seedRow.Id);

            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithoutPermission);

            var beforeCount =
                await dbContext.EntityAnalysisModel.CountAsync(w => w.Name!.StartsWith(DatabaseFixture.Prefix));

            await Assert.ThrowsAsync<ForbiddenException>(() => service.InsertAsync(NewDto(UniqueName("Denied"))));
            await Assert.ThrowsAsync<ForbiddenException>(() => service.GetByIdAsync(seedRow.Id));

            var updateDto = NewDto(seedRow.Name!);
            updateDto.Id = seedRow.Id;
            await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateAsync(updateDto));
            await Assert.ThrowsAsync<ForbiddenException>(() => service.DeleteAsync(seedRow.Id));
            await Assert.ThrowsAsync<ForbiddenException>(() => service.ResubmitAsync(seedRow.Id));
            await Assert.ThrowsAsync<ForbiddenException>(() => service.RetractAsync(seedRow.Id));

            var afterCount =
                await dbContext.EntityAnalysisModel.CountAsync(w => w.Name!.StartsWith(DatabaseFixture.Prefix));
            afterCount.Should().Be(beforeCount);
        }

        [Fact]
        public async Task TheTestRequestPermissionAloneReadsTheModelListButDoesNotWriteAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var userName = await CreateUserWithExactPermissionAsync(dbContext, 97);
            var service = await BuildServiceAsync(dbContext, userName);

            var page = await service.ListAsync(1);
            page.Items.Count.Should().BeLessThanOrEqualTo(1);
            (await service.GetAsync()).Should().NotBeNull();

            await Assert.ThrowsAsync<ForbiddenException>(() => service.InsertAsync(NewDto(UniqueName("Denied"))));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task NullOrBlankUserNameThrowsNotAuthenticatedBeforeAnyQueryAsync(string? userName)
        {
            await using var dbContext = fx.GetDbContext();
            var log = new TestLog();

            var ex = await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                EntityAnalysisModelService.CreateAsync(dbContext, userName, log, localizers, new NullServiceChangeBus(),
                    TestLog.NoOp));

            ex.Code.Should().Be("NotAuthenticated");
            log.Entries.Should().Contain(e => e.Level == "WARN");
            log.Entries.Should().NotContain(e => e.Level == "ERROR");
        }

        [Fact]
        public async Task UserWithNoUserInTenantRowThrowsNotAuthenticatedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                BuildServiceAsync(dbContext, fx.Seed.UserNoTenant));
        }

        [Fact]
        public async Task UnknownUserThrowsNotAuthenticatedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                BuildServiceAsync(dbContext, fx.Seed.UnknownUser));
        }

        [Fact]
        public async Task LandlordUserBypassesPermissionChecksButStaysTenantScopedAsync()
        {
            await using var ownerDb = fx.GetDbContext();
            var owner = await BuildServiceAsync(ownerDb, fx.Seed.UserWithPermission);
            var savedByOwner = await owner.InsertAsync(NewDto(UniqueName("LandlordOtherTenant")));
            createdIds.Add(savedByOwner.Id);

            await using var dbContext = fx.GetDbContext();
            var landlord = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);

            var savedByLandlord = await landlord.InsertAsync(NewDto(UniqueName("LandlordOwnTenant")));
            createdIds.Add(savedByLandlord.Id);
            savedByLandlord.Id.Should().BeGreaterThan(0);

            var otherTenantsRow = await landlord.GetByIdAsync(savedByOwner.Id);
            otherTenantsRow.Should().BeNull();
        }

        [Fact]
        public async Task LandlordGetAllNeverContainsOtherTenantsRowsAsync()
        {
            await using var ownerDb = fx.GetDbContext();
            var owner = await BuildServiceAsync(ownerDb, fx.Seed.UserWithPermission);
            var savedByOwner = await owner.InsertAsync(NewDto(UniqueName("LandlordListIsolation")));
            createdIds.Add(savedByOwner.Id);

            await using var dbContext = fx.GetDbContext();
            var landlord = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);
            var all = await landlord.GetAsync();

            all.Should().NotContain(d => d.Id == savedByOwner.Id);
        }

        [Fact]
        public async Task UserInTenantBCannotGetUpdateOrDeleteTenantARowAsync()
        {
            await using var ownerDb = fx.GetDbContext();
            var owner = await BuildServiceAsync(ownerDb, fx.Seed.UserWithPermission);
            var saved = await owner.InsertAsync(NewDto(UniqueName("Isolation")));
            createdIds.Add(saved.Id);

            await using var dbContext = fx.GetDbContext();
            var otherTenant = await BuildServiceAsync(dbContext, fx.Seed.UserTenantB);

            var byId = await otherTenant.GetByIdAsync(saved.Id);
            byId.Should().BeNull();

            var updateDto = NewDto(saved.Name!);
            updateDto.Id = saved.Id;
            await Assert.ThrowsAsync<NotFoundException>(() => otherTenant.UpdateAsync(updateDto));
            await Assert.ThrowsAsync<NotFoundException>(() => otherTenant.DeleteAsync(saved.Id));

            var stillThere = await owner.GetByIdAsync(saved.Id);
            stillThere.Should().NotBeNull();
        }

        [Fact]
        public async Task GetAllAsTenantBNeverContainsTenantARowsAsync()
        {
            await using var ownerDb = fx.GetDbContext();
            var owner = await BuildServiceAsync(ownerDb, fx.Seed.UserWithPermission);
            var saved = await owner.InsertAsync(NewDto(UniqueName("TenantAOnly")));
            createdIds.Add(saved.Id);

            await using var dbContext = fx.GetDbContext();
            var otherTenant = await BuildServiceAsync(dbContext, fx.Seed.UserTenantB);
            var all = await otherTenant.GetAsync();

            all.Should().NotContain(d => d.Id == saved.Id);
        }

        [Fact]
        public async Task UserInBothTenantsGetsEachRowOnceFromGetAllAsync()
        {
            await using var aDb = fx.GetDbContext();
            var asTenantA = await BuildServiceAsync(aDb, fx.Seed.UserBothTenants);
            var savedA = await asTenantA.InsertAsync(NewDto(UniqueName("BothA")));
            createdIds.Add(savedA.Id);

            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserBothTenants);
            var all = await service.GetAsync();

            all.Count(d => d.Id == savedA.Id).Should().Be(1);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task NameRequiredRejectsNullEmptyOrWhitespaceAsync(string? name)
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(name!);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));

            ex.Result.Errors.Should().Contain(e =>
                e.PropertyName == nameof(EntityAnalysisModelDto.Name) && e.ErrorCode == "NameNotEmpty");
        }

        [Fact]
        public async Task NameRequiredMessageResolvesPerCultureAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var originalCulture = CultureInfo.CurrentUICulture;

            try
            {
                CultureInfo.CurrentUICulture = new CultureInfo("fr");
                var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(NewDto("")));

                ex.Result.Errors.Should().Contain(e =>
                    e.PropertyName == nameof(EntityAnalysisModelDto.Name) && e.ErrorMessage == "Un nom est requis.");
            }
            finally
            {
                CultureInfo.CurrentUICulture = originalCulture;
            }
        }

        [Fact]
        public async Task NameOverMaximumLengthIsRejectedWithErrorCodeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(new string('n', 257));

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "NameMaximumLength");
        }

        [Fact]
        public async Task DuplicateNameWithinSameTenantFailsButDifferentTenantSucceedsAsync()
        {
            var name = UniqueName("Dup");

            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var first = await service.InsertAsync(NewDto(name));
            createdIds.Add(first.Id);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(NewDto(name)));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "NameDuplicate");

            await using var otherDb = fx.GetDbContext();
            var otherTenantService = await BuildServiceAsync(otherDb, fx.Seed.UserTenantB);
            var second = await otherTenantService.InsertAsync(NewDto(name));
            createdIds.Add(second.Id);
        }

        [Fact]
        public async Task DuplicateNameDifferingOnlyByCaseWithinSameTenantFailsAsync()
        {
            var name = UniqueName("CaseDup");

            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var first = await service.InsertAsync(NewDto(name));
            createdIds.Add(first.Id);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.InsertAsync(NewDto(name.ToUpperInvariant())));

            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "NameDuplicate");
        }

        [Fact]
        public async Task UpdateWithSameNameOnSameRowPassesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(UniqueName("SelfName")));
            createdIds.Add(saved.Id);

            var dto = NewDto(saved.Name!);
            dto.Id = saved.Id;
            var updated = await service.UpdateAsync(dto);
            updated.Id.Should().Be(saved.Id);
        }

        [Fact]
        public async Task ReferenceDateXPathNotRequiredWhenPayloadLocationIsNowAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(UniqueName("Now"));
            dto.ReferenceDatePayloadLocationTypeId = 3;
            dto.ReferenceDateXPath = "";

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);
        }

        [Fact]
        public async Task ReferenceDateXPathRequiredWhenPayloadLocationIsBodyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(UniqueName("Body"));
            dto.ReferenceDatePayloadLocationTypeId = 1;
            dto.ReferenceDateXPath = "";

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.PropertyName == nameof(EntityAnalysisModelDto.ReferenceDateXPath));
        }

        [Theory]
        [InlineData("$.a[?(@.b =~ /(a+)+$/)]")]
        [InlineData("$..[?(@.name=~/^(a|aa)+$/i)]")]
        public async Task EntryAndReferenceDateXPathUsingTheRegularExpressionOperatorAreRefusedAndNothingIsStoredAsync(
            string xPath)
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var entry = NewDto(UniqueName("RegexEntry"), xPath);
            var entryEx = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(entry));
            entryEx.Result.Errors.Should().Contain(e => e.ErrorCode == "XPathRegexNotPermitted"
                                                        && e.PropertyName == nameof(EntityAnalysisModelDto.EntryXPath));

            var reference = NewDto(UniqueName("RegexReference"), referenceDateXPath: xPath);
            var referenceEx = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(reference));
            referenceEx.Result.Errors.Should().Contain(e => e.ErrorCode == "XPathRegexNotPermitted"
                                                            && e.PropertyName ==
                                                            nameof(EntityAnalysisModelDto.ReferenceDateXPath));

            (await dbContext.EntityAnalysisModel.CountAsync(w =>
                w.Name == entry.Name || w.Name == reference.Name)).Should().Be(0);
        }

        [Fact]
        public async Task InvalidReferenceDatePayloadLocationTypeIdIsRejectedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(UniqueName("BadPayloadLoc"));
            dto.ReferenceDatePayloadLocationTypeId = 9;

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "ReferenceDatePayloadLocationTypeIdInvalid");
        }

        [Fact]
        public async Task InvalidCacheTtlIntervalIsRejectedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(UniqueName("BadInterval"));
            dto.CacheTtlInterval = 'x';

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "CacheTtlIntervalInvalid");
        }

        [Fact]
        public async Task ActivationWatcherSampleOutOfRangeOnlyRejectedWhenWatcherEnabledAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var disabled = NewDto(UniqueName("SampleOff"));
            disabled.EnableActivationWatcher = false;
            disabled.ActivationWatcherSample = 5;
            var savedDisabled = await service.InsertAsync(disabled);
            createdIds.Add(savedDisabled.Id);

            var enabled = NewDto(UniqueName("SampleOn"));
            enabled.EnableActivationWatcher = true;
            enabled.ActivationWatcherSample = 5;
            enabled.MaxActivationWatcherInterval = 'd';
            enabled.MaxActivationWatcherValue = 1;
            enabled.MaxActivationWatcherThreshold = 100;

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(enabled));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "ActivationWatcherSampleRange");
        }

        [Fact]
        public async Task ImplicitAsyncTimeoutOutOfRangeOnlyRejectedWhenEnabledAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var disabled = NewDto(UniqueName("ImplicitAsyncOff"));
            disabled.EnableImplicitAsync = false;
            disabled.ImplicitAsyncTimeoutMilliseconds = 0;
            var savedDisabled = await service.InsertAsync(disabled);
            createdIds.Add(savedDisabled.Id);

            var enabled = NewDto(UniqueName("ImplicitAsyncOn"));
            enabled.EnableImplicitAsync = true;
            enabled.ImplicitAsyncTimeoutMilliseconds = 0;

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(enabled));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "ImplicitAsyncTimeoutMillisecondsRange");
        }

        [Fact]
        public async Task ImplicitAsyncTimeoutMessageResolvesPerCultureAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(UniqueName("ImplicitAsyncFr"));
            dto.EnableImplicitAsync = true;
            dto.ImplicitAsyncTimeoutMilliseconds = 0;

            var originalCulture = CultureInfo.CurrentUICulture;

            try
            {
                CultureInfo.CurrentUICulture = new CultureInfo("fr");
                var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));

                ex.Result.Errors.Should().Contain(e =>
                    e.ErrorCode == "ImplicitAsyncTimeoutMillisecondsRange" &&
                    e.ErrorMessage ==
                    "Le délai d'expiration de l'async implicite doit être supérieur à zéro milliseconde.");
            }
            finally
            {
                CultureInfo.CurrentUICulture = originalCulture;
            }
        }

        [Fact]
        public async Task ImplicitAsyncSwitchAndTimeoutRoundTripAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(UniqueName("ImplicitAsyncRoundTrip"));
            dto.EnableImplicitAsync = true;
            dto.ImplicitAsyncTimeoutMilliseconds = 2500;

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            var fetched = await service.GetByIdAsync(saved.Id);
            fetched!.EnableImplicitAsync.Should().BeTrue();
            fetched.ImplicitAsyncTimeoutMilliseconds.Should().Be(2500);
        }

        [Fact]
        public async Task EnableTraceRoundTripAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(UniqueName("EnableTraceRoundTrip"));
            dto.EnableTrace = true;

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            var fetched = await service.GetByIdAsync(saved.Id);
            fetched!.EnableTrace.Should().BeTrue();
        }

        [Fact]
        public async Task LogsWarnThresholdSwitchAndThresholdRoundTripAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(UniqueName("LogsRoundTrip"));
            dto.EnableLogsWarnThreshold = true;
            dto.LogsWarnThresholdMilliseconds = 500;
            dto.EnableLogsInResponse = true;

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            var fetched = await service.GetByIdAsync(saved.Id);
            fetched!.EnableLogsInfo.Should().BeFalse();
            fetched.EnableLogsWarnThreshold.Should().BeTrue();
            fetched.LogsWarnThresholdMilliseconds.Should().Be(500);
            fetched.EnableLogsInResponse.Should().BeTrue();
        }

        [Fact]
        public async Task LogsInfoAndWarnThresholdAreIndependentNotMutuallyExclusiveAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(UniqueName("LogsBoth"));
            dto.EnableLogsInfo = true;
            dto.EnableSampling = true;
            dto.SamplePercentage = 42;
            dto.EnableLogsWarnThreshold = true;
            dto.LogsWarnThresholdMilliseconds = 500;

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            var fetched = await service.GetByIdAsync(saved.Id);
            fetched!.EnableLogsInfo.Should().BeTrue();
            fetched.EnableSampling.Should().BeTrue();
            fetched.SamplePercentage.Should().Be(42);
            fetched.EnableLogsWarnThreshold.Should().BeTrue();
            fetched.LogsWarnThresholdMilliseconds.Should().Be(500);
        }

        [Fact]
        public async Task LogsWarnThresholdOutOfRangeOnlyRejectedWhenEnabledAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var off = NewDto(UniqueName("LogsThresholdOff"));
            off.EnableLogsWarnThreshold = false;
            off.LogsWarnThresholdMilliseconds = 0;
            var savedOff = await service.InsertAsync(off);
            createdIds.Add(savedOff.Id);

            var warn = NewDto(UniqueName("LogsThresholdWarn"));
            warn.EnableLogsWarnThreshold = true;
            warn.LogsWarnThresholdMilliseconds = 0;

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(warn));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "LogsWarnThresholdMillisecondsRange");
        }

        [Fact]
        public async Task TamperedIdentityAndAuditFieldsOnInsertHaveNoEffectAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(UniqueName("Tamper"));
            dto.CreatedUser = "someone-else";
            dto.Guid = Guid.NewGuid();
            dto.Version = 999;

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            saved.CreatedUser.Should().Be(fx.Seed.UserWithPermission);
            saved.Version.Should().Be(1);
            saved.Guid.Should().NotBe(dto.Guid);
        }

        [Fact]
        public async Task TamperedIdentityAndAuditFieldsOnUpdateHaveNoEffectAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(UniqueName("TamperUpdate")));
            createdIds.Add(saved.Id);

            var dto = NewDto(saved.Name!);
            dto.Id = saved.Id;
            dto.CreatedUser = "someone-else";
            dto.Guid = Guid.NewGuid();
            dto.UpdatedUser = "also-tampered";

            var updated = await service.UpdateAsync(dto);

            updated.CreatedUser.Should().Be(saved.CreatedUser);
            updated.Guid.Should().Be(saved.Guid);
            updated.Version.Should().Be(2);
            updated.UpdatedUser.Should().Be(fx.Seed.UserWithPermission);
        }

        [Fact]
        public async Task UpdateOfLockedRowThrowsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(UniqueName("Locked")));
            createdIds.Add(saved.Id);

            await dbContext.EntityAnalysisModel.Where(w => w.Id == saved.Id).Set(s => s.Locked, (byte)1).UpdateAsync();

            var dto = NewDto(saved.Name!);
            dto.Id = saved.Id;
            await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(dto));
        }

        [Fact]
        public async Task UnlockOfLockedRowAllowsUpdateAndDeleteAgainAndArchivesTheLockedVersionAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(UniqueName("Unlock")));
            createdIds.Add(saved.Id);

            await dbContext.EntityAnalysisModel.Where(w => w.Id == saved.Id).Set(s => s.Locked, (byte)1).UpdateAsync();

            var dto = NewDto(saved.Name!);
            dto.Id = saved.Id;
            await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(dto));
            await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(saved.Id));

            var unlocked = await service.UnlockAsync(saved.Id);

            unlocked.Locked.Should().BeFalse();
            unlocked.Version.Should().Be(2);
            unlocked.UpdatedUser.Should().Be(fx.Seed.UserWithPermission);

            var archived = await dbContext.GetTable<EntityAnalysisModelVersion>()
                .Where(w => w.EntityAnalysisModelId == saved.Id && w.Locked == 1)
                .ToListAsync();
            archived.Should().ContainSingle();

            dto.Version = 0;
            var updated = await service.UpdateAsync(dto);
            updated.Version.Should().Be(3);

            await service.DeleteAsync(saved.Id);
        }

        [Fact]
        public async Task UnlockOfUnlockedMissingOrForeignRowThrowsNotFoundAndPermissionIsRequiredAsync()
        {
            await using var ownerDb = fx.GetDbContext();
            var owner = await BuildServiceAsync(ownerDb, fx.Seed.UserWithPermission);
            var saved = await owner.InsertAsync(NewDto(UniqueName("UnlockRefused")));
            createdIds.Add(saved.Id);

            await Assert.ThrowsAsync<NotFoundException>(() => owner.UnlockAsync(saved.Id));
            await Assert.ThrowsAsync<NotFoundException>(() => owner.UnlockAsync(int.MaxValue));

            await ownerDb.EntityAnalysisModel.Where(w => w.Id == saved.Id).Set(s => s.Locked, (byte)1).UpdateAsync();

            await using var otherDb = fx.GetDbContext();
            var otherTenant = await BuildServiceAsync(otherDb, fx.Seed.UserTenantB);
            await Assert.ThrowsAsync<NotFoundException>(() => otherTenant.UnlockAsync(saved.Id));

            await using var deniedDb = fx.GetDbContext();
            var denied = await BuildServiceAsync(deniedDb, fx.Seed.UserWithoutPermission);
            await Assert.ThrowsAsync<ForbiddenException>(() => denied.UnlockAsync(saved.Id));

            var stillLocked = await ownerDb.EntityAnalysisModel.FirstAsync(w => w.Id == saved.Id);
            stillLocked.Locked.Should().Be(1);
            stillLocked.Version.Should().Be(1);
        }

        [Fact]
        public async Task UpdatePreservesImportIdAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(UniqueName("ImportId")));
            createdIds.Add(saved.Id);

            var importId = await dbContext.InsertWithInt32IdentityAsync(new Import
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = 1,
                CreatedUser = "Administrator",
                CreatedDate = DateTime.UtcNow,
                ExportGuid = Guid.NewGuid()
            });

            await dbContext.EntityAnalysisModel.Where(w => w.Id == saved.Id).Set(s => s.ImportId, importId)
                .UpdateAsync();

            var dto = NewDto(saved.Name!);
            dto.Id = saved.Id;
            await service.UpdateAsync(dto);

            (await dbContext.EntityAnalysisModel.FirstAsync(w => w.Id == saved.Id)).ImportId.Should().Be(importId);
        }

        [Fact]
        public async Task TenantlessRepositoryReadsAcrossTenantsButNeverUpdatesDeletesOrUnlocksAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(UniqueName("Tenantless")));
            createdIds.Add(saved.Id);

            var tenantless = new Jube.Data.Repository.EntityAnalysisModelRepository(dbContext);

            var stored = await tenantless.GetByIdAsync(saved.Id);
            stored.Should().NotBeNull();
            (await tenantless.GetByGuidAsync(saved.Guid)).Should().NotBeNull();

            await Assert.ThrowsAsync<KeyNotFoundException>(() => tenantless.UpdateAsync(stored!));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => tenantless.DeleteAsync(saved.Id));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => tenantless.UnlockAsync(saved.Id));

            (await service.GetByIdAsync(saved.Id)).Should().NotBeNull();
        }

        [Fact]
        public async Task UpdateOfSoftDeletedRowRevivesItAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(UniqueName("PreDeleted")));
            createdIds.Add(saved.Id);

            await service.DeleteAsync(saved.Id);

            var dto = NewDto(saved.Name!);
            dto.Id = saved.Id;
            await service.UpdateAsync(dto);

            (await service.GetByIdAsync(saved.Id)).Should().NotBeNull(
                "an update to a deleted row revives it, so it is reachable by id");
        }

        [Fact]
        public async Task UpdateOfNeverExistedIdThrowsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(UniqueName("Missing"));
            dto.Id = int.MaxValue - 1;

            await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(dto));
        }

        [Fact]
        public async Task DeleteOfMissingOrAlreadyDeletedRowThrowsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(int.MaxValue - 1));

            var saved = await service.InsertAsync(NewDto(UniqueName("DoubleDelete")));
            createdIds.Add(saved.Id);
            await service.DeleteAsync(saved.Id);

            await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(saved.Id));
        }

        [Fact]
        public async Task ResubmitOfNonRejectedVersionThrowsApprovalRefusedAndWritesNoRowAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(UniqueName("ResubmitPending")));
            createdIds.Add(saved.Id);

            await Assert.ThrowsAsync<ApprovalRefusedException>(() => service.ResubmitAsync(saved.Id));

            (await service.GetByIdAsync(saved.Id))!.Version.Should().Be(1);
        }

        [Fact]
        public async Task ResubmitOfRejectedVersionBumpsVersionArchivesOldAndKeepsContentAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(UniqueName("ResubmitRejected")));
            createdIds.Add(saved.Id);

            await EntityApprovalSeed.RejectAsync(dbContext, EntityApprovalKind.EntityAnalysisModel,
                saved.Id, 1, tenantRegistryId);

            var resubmitted = await service.ResubmitAsync(saved.Id);

            resubmitted.Version.Should().Be(2);
            resubmitted.Name.Should().Be(saved.Name);

            var auditRows = await dbContext.GetTable<EntityAnalysisModelVersion>()
                .Where(w => w.EntityAnalysisModelId == saved.Id).CountAsync();
            auditRows.Should().Be(1);
        }

        [Fact]
        public async Task ResubmitOfRejectedDeleteKeepsDeletedTrueAndReopensApprovalAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(UniqueName("ResubmitDelete")));
            createdIds.Add(saved.Id);

            await service.DeleteAsync(saved.Id);
            await EntityApprovalSeed.RejectAsync(dbContext, EntityApprovalKind.EntityAnalysisModel,
                saved.Id, 2, tenantRegistryId);

            var resubmitted = await service.ResubmitAsync(saved.Id);

            resubmitted.Version.Should().Be(3);
            (await dbContext.GetTable<Data.Poco.EntityAnalysisModel>()
                    .Where(w => w.Id == resubmitted.Id).Select(s => s.Deleted).FirstAsync()).GetValueOrDefault()
                .Should()
                .Be(1,
                    "resubmitting a rejected delete must re-open approval without un-deleting it");
        }

        [Fact]
        public async Task RetractOfNonRejectedVersionThrowsApprovalRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(UniqueName("RetractPending")));
            createdIds.Add(saved.Id);

            await Assert.ThrowsAsync<ApprovalRefusedException>(() => service.RetractAsync(saved.Id));
        }

        [Fact]
        public async Task RetractWithNoApprovedBaselineThrowsApprovalRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(UniqueName("RetractNoBaseline")));
            createdIds.Add(saved.Id);

            await EntityApprovalSeed.RejectAsync(dbContext, EntityApprovalKind.EntityAnalysisModel,
                saved.Id, 1, tenantRegistryId);

            await Assert.ThrowsAsync<ApprovalRefusedException>(() => service.RetractAsync(saved.Id));
        }

        [Fact]
        public async Task RetractOfRejectedEditRestoresLastApprovedContentAndStampsTheRejectionRetractedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var insertDto = NewDto(UniqueName("RetractEdit"));
            insertDto.CacheFetchLimit = 100;
            var saved = await service.InsertAsync(insertDto);
            createdIds.Add(saved.Id);

            await EntityApprovalSeed.ApproveAsync(dbContext, EntityApprovalKind.EntityAnalysisModel,
                saved.Id, 1, tenantRegistryId);

            var updateDto = NewDto(saved.Name!);
            updateDto.Id = saved.Id;
            updateDto.CacheFetchLimit = 250;
            await service.UpdateAsync(updateDto);

            await EntityApprovalSeed.RejectAsync(dbContext, EntityApprovalKind.EntityAnalysisModel,
                saved.Id, 2, tenantRegistryId);

            var retracted = await service.RetractAsync(saved.Id);

            retracted.Version.Should().Be(3);
            retracted.CacheFetchLimit.Should().Be(100, "retracting abandons the rejected edit and restores the " +
                                                       "last approved content");
            retracted.Name.Should().Be(saved.Name);

            var rejectionRow = await dbContext.EntityApproval.FirstAsync(w =>
                w.EntityApprovalKindId == (int)EntityApprovalKind.EntityAnalysisModel
                && w.EntityId == saved.Id && w.EntityVersion == 2
                && w.StateId == (int)EntityApprovalState.Rejected);
            rejectionRow.ReturnedDate.Should().NotBeNull();
            rejectionRow.ReturnedUser.Should().Be(fx.Seed.UserWithPermission);
        }

        [Fact]
        public async Task RetractOfRejectedDeleteUndeletesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(UniqueName("RetractDelete")));
            createdIds.Add(saved.Id);

            await EntityApprovalSeed.ApproveAsync(dbContext, EntityApprovalKind.EntityAnalysisModel,
                saved.Id, 1, tenantRegistryId);

            await service.DeleteAsync(saved.Id);
            await EntityApprovalSeed.RejectAsync(dbContext, EntityApprovalKind.EntityAnalysisModel,
                saved.Id, 2, tenantRegistryId);

            var retracted = await service.RetractAsync(saved.Id);

            retracted.Version.Should().Be(3);
            (await dbContext.GetTable<Data.Poco.EntityAnalysisModel>()
                .Where(w => w.Id == retracted.Id).Select(s => s.Deleted).FirstAsync()).GetValueOrDefault().Should().Be(
                0,
                "retracting a rejected delete undeletes the record");
        }

        [Fact]
        public async Task ActiveAndLockedRoundTripBoolToByteAndBackAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(UniqueName("ActiveLocked"));
            dto.Active = true;

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            var fetched = await service.GetByIdAsync(saved.Id);
            fetched!.Active.Should().BeTrue();
            fetched.Locked.Should().BeFalse();
        }

        [Theory]
        [InlineData((byte)0, (byte)1)]
        [InlineData((byte)1, (byte)1)]
        [InlineData((byte)2, (byte)2)]
        public async Task PayloadFormatIsPersistedAndAnOmittedValueReadsBackAsJsonAsync(byte sent, byte expected)
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = sent == 2
                ? NewDto(UniqueName("Format"), "/Transaction/TxnId", "/Transaction/TxnDateTime")
                : NewDto(UniqueName("Format"));
            dto.EntryPayloadLocationTypeId = sent;

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            var fetched = await service.GetByIdAsync(saved.Id);
            fetched!.EntryPayloadLocationTypeId.Should().Be(expected);
        }

        [Fact]
        public async Task GetByIdForMissingIdReturnsNullNotExceptionAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var result = await service.GetByIdAsync(int.MaxValue - 1);
            result.Should().BeNull();
        }

        [Fact]
        public async Task PreCancelledTokenOnReadThrowsOperationCanceledAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            using var cts = new CancellationTokenSource();
            await cts.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetAsync(cts.Token));
        }

        [Fact]
        public async Task PermissionDeniedLogsWarnNotErrorAndGatesHoldAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var log = new TestLog();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithoutPermission, log);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.GetByIdAsync(1));

            log.Entries.Should().Contain(e => e.Level == "WARN" && e.Message.Contains(fx.Seed.UserWithoutPermission));
            log.Entries.Should().NotContain(e => e.Level == "ERROR");
        }

        [Fact]
        public async Task SuccessfulInsertLogsExactlyOneInfoAndReadsLogNoInfoAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var log = new TestLog();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission, log);

            var saved = await service.InsertAsync(NewDto(UniqueName("LogInsert")));
            createdIds.Add(saved.Id);

            log.Entries.Count(e => e.Level == "INFO").Should().Be(1);

            var infoCountBeforeRead = log.Entries.Count(e => e.Level == "INFO");
            await service.GetAsync();
            log.Entries.Count(e => e.Level == "INFO").Should().Be(infoCountBeforeRead);
        }

        [Fact]
        public async Task WithGatesDisabledHappyPathRecordsNoDebugInfoOrWarnAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var log = new TestLog(false);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission, log);

            var saved = await service.InsertAsync(NewDto(UniqueName("Gated")));
            createdIds.Add(saved.Id);

            log.Entries.Should().BeEmpty();
        }

        [Fact]
        public async Task FailureLogsErrorWithExceptionAttachedAndStillPropagatesAsync()
        {
            var dbContext = fx.GetDbContext();
            var log = new TestLog();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission, log);

            await dbContext.DisposeAsync();

            await Assert.ThrowsAnyAsync<Exception>(() => service.GetAsync());

            var errorEntry = log.Entries.Should().ContainSingle(e => e.Level == "ERROR").Subject;
            errorEntry.Exception.Should().NotBeNull();
        }

        [Fact]
        public async Task EachCallEmitsOneSpanWithOutcomeTagAsync()
        {
            var activities = new List<Activity>();
            using var listener = new ActivityListener();
            listener.ShouldListenTo = s => s.Name == ServiceDiagnostics.Name;
            listener.Sample = (ref _) => ActivitySamplingResult.AllData;
            listener.ActivityStopped = activities.Add;
            ActivitySource.AddActivityListener(listener);

            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(UniqueName("Span")));
            createdIds.Add(saved.Id);

            var createSpan = activities.Should().ContainSingle(a => a.OperationName == "EntityAnalysisModel.Create")
                .Subject;
            createSpan.GetTagItem("jube.outcome").Should().Be("ok");
            createSpan.GetTagItem("jube.entity.id").Should().Be(saved.Id);
        }

        [Fact]
        public async Task EachCallRecordsOneDurationMeasurementAsync()
        {
            using var collector = new MetricCollector<double>(ServiceDiagnostics.OperationDuration);

            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(UniqueName("Metric")));
            createdIds.Add(saved.Id);

            collector.GetMeasurementSnapshot().Should().ContainSingle(m => (string)m.Tags["operation"]! == "Create");
        }

        [Fact]
        public async Task AuditLogGetsExactlyOneLineIncludingReadsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var auditLog = new TestLog();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission, auditLog: auditLog);

            await service.GetAsync();

            auditLog.Entries.Should().ContainSingle();
            auditLog.Entries[0].Message.Should().Contain("op=List");
        }

        [Fact]
        public async Task InsertPublishesExactlyOneCreatedEventAsync()
        {
            var serviceChangeBus = new CapturingBus.CapturingBus();
            await using var dbContext = fx.GetDbContext();

            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission,
                serviceChangeBus: serviceChangeBus);

            var saved = await service.InsertAsync(NewDto(UniqueName("Reactive")));
            createdIds.Add(saved.Id);

            serviceChangeBus.Published.Should().ContainSingle();
            serviceChangeBus.Published[0].Kind.Should().Be(ServiceChangeKind.Created);
            serviceChangeBus.Published[0].EntityId.Should().Be(saved.Id);
        }

        [Fact]
        public async Task ReadsAndFailuresPublishNothingAsync()
        {
            var serviceChangeBus = new CapturingBus.CapturingBus();
            await using var dbContext = fx.GetDbContext();

            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission,
                serviceChangeBus: serviceChangeBus);

            await service.GetAsync();
            await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(NewDto("")));

            serviceChangeBus.Published.Should().BeEmpty();
        }

        [Fact]
        public void CatalogueRegistersUniquePascalCaseNoUnderscoreNames()
        {
            var names = ServiceToolCatalogue.All.Select(t => t.Name).ToList();
            names.Should().OnlyHaveUniqueItems();
            names.Should().OnlyContain(n => !n.Contains('_'));

            names.Should().Contain(
            [
                "EntityAnalysisModelList", "EntityAnalysisModelGet", "EntityAnalysisModelCreate",
                "EntityAnalysisModelUpdate", "EntityAnalysisModelDelete", "EntityAnalysisModelResubmit",
                "EntityAnalysisModelRetract"
            ]);
        }

        [Fact]
        public async Task ListAsyncClampsTakeAndPaginatesDeterministicallyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            for (var i = 0; i < 3; i++)
            {
                var saved = await service.InsertAsync(NewDto(UniqueName($"Page{i}")));
                createdIds.Add(saved.Id);
            }

            var page = await service.ListAsync(2);
            page.Items.Count.Should().BeLessThanOrEqualTo(2);

            var oversized = await service.ListAsync(10_000);
            oversized.Items.Count.Should().BeLessThanOrEqualTo(200);
        }
    }
}