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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.EntityAnalysisModelActivationRuleOverride;
using Jube.Dto.Overrides;
using Jube.Service.Agent.ServiceToolCatalogue;
using Jube.Service.EntityAnalysisModelActivationRuleOverride;
using Jube.Service.Exceptions.EntityAnalysisModelActivationRuleOverride;
using Jube.Service.Observability;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Reactivity.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Service.EntityAnalysisModelActivationRuleOverride.Models;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.EntityAnalysisModelActivationRuleOverride
{
    using EntityAnalysisModelActivationRuleOverrideService = EntityAnalysisModelActivationRuleOverrideService;

    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EntityAnalysisModelActivationRuleOverrideServiceTests(DatabaseFixture fx)
        : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> createdActivationRuleIds = [];
        private readonly List<int> createdIds = [];
        private readonly List<int> createdModelIds = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            foreach (var id in createdIds)
            {
                await dbContext.GetTable<EntityAnalysisModelActivationRuleOverrideVersion>()
                    .Where(w => w.EntityAnalysisModelActivationRuleOverrideId == id).DeleteAsync();

                await dbContext.GetTable<Data.Poco.EntityAnalysisModelActivationRuleOverride>()
                    .Where(w => w.Id == id).DeleteAsync();
            }

            foreach (var id in createdActivationRuleIds)
            {
                await dbContext.GetTable<EntityAnalysisModelActivationRuleVersion>()
                    .Where(w => w.EntityAnalysisModelActivationRuleId == id).DeleteAsync();

                await dbContext.GetTable<Data.Poco.EntityAnalysisModelActivationRule>().Where(w => w.Id == id)
                    .DeleteAsync();
            }

            foreach (var modelId in createdModelIds)
            {
                await dbContext.GetTable<EntityAnalysisModelVersion>().Where(w => w.EntityAnalysisModelId == modelId)
                    .DeleteAsync();

                await dbContext.EntityAnalysisModel.Where(w => w.Id == modelId).DeleteAsync();
            }
        }

        private static Task<EntityAnalysisModelActivationRuleOverrideService> BuildServiceAsync(
            DbContext dbContext, string? userName, ILog? log = null, ILog? auditLog = null,
            IServiceChangeBus? serviceChangeBus = null)
        {
            return EntityAnalysisModelActivationRuleOverrideService.CreateAsync(
                dbContext, userName, log ?? TestLog.NoOp, localizers, serviceChangeBus ?? new NullServiceChangeBus(),
                auditLog ?? TestLog.NoOp);
        }

        private async Task<(int Id, Guid Guid)> CreateParentModelAsync(DbContext dbContext, string createdUser)
        {
            var repository = new EntityAnalysisModelRepository(dbContext, createdUser);

            var saved = await repository.InsertAsync(new Data.Poco.EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}Model{Guid.NewGuid():N}"[..40],
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0
            }).ConfigureAwait(false);

            createdModelIds.Add(saved.Id);

            return (saved.Id, saved.Guid);
        }

        private async Task<string> CreateActivationRuleAsync(DbContext dbContext, string createdUser,
            int entityAnalysisModelId, string? name = null, byte enableOverride = 1, byte enableForce = 1,
            string? overrideKey = null)
        {
            var repository = new EntityAnalysisModelActivationRuleRepository(dbContext, createdUser);
            var ruleName = name ?? $"{DatabaseFixture.Prefix}Rule{Guid.NewGuid():N}"[..40];

            var saved = await repository.InsertAsync(new Data.Poco.EntityAnalysisModelActivationRule
            {
                EntityAnalysisModelId = entityAnalysisModelId,
                Name = ruleName,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                EnableOverride = enableOverride,
                EnableForce = enableForce,
                OverrideKey = overrideKey
            }).ConfigureAwait(false);

            createdActivationRuleIds.Add(saved.Id);

            return ruleName;
        }

        private static EntityAnalysisModelActivationRuleOverrideDto NewDto(Guid entityAnalysisModelGuid,
            string key, string keyValue, string activationRuleName)
        {
            return new EntityAnalysisModelActivationRuleOverrideDto
            {
                EntityAnalysisModelGuid = entityAnalysisModelGuid,
                OverrideKey = key,
                OverrideKeyValue = keyValue,
                EntityAnalysisModelActivationRuleName = activationRuleName
            };
        }

        private static string UniqueValue(string label)
        {
            return $"{DatabaseFixture.Prefix}{label}{Guid.NewGuid():N}"[..40];
        }

        [Fact]
        public async Task InsertIsRefusedWhereTheActivationRuleIsNotEnabledForOverrideAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);

            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId,
                enableOverride: 0, enableForce: 0);

            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var act = async () =>
                await service.InsertAsync(NewDto(modelGuid, "IP", UniqueValue("NoOverride"), ruleName));

            await act.Should().ThrowAsync<DtoValidationException>(
                "a rule that has not been opted in to the override surface must not be overridable");
        }

        [Fact]
        public async Task InsertOfForceIsRefusedWithoutTheForceOverridePermissionAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var suppress = NewDto(modelGuid, "IP", UniqueValue("SuppressOk"), ruleName);
            var savedSuppress = await service.InsertAsync(suppress);
            createdIds.Add(savedSuppress.Id);

            var force = NewDto(modelGuid, "IP", UniqueValue("ForceRefused"), ruleName);
            force.OverrideKind = EntityAnalysisModelOverrideKind.Force;

            var act = async () => await service.InsertAsync(force);

            await act.Should().ThrowAsync<ForbiddenException>(
                "the Force permission is separate from the ordinary override permission and is checked before the rule is validated");
        }

        [Fact]
        public async Task InsertIsRefusedWhereTheActivationRuleIsBoundToAnotherOverrideKeyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);

            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId,
                overrideKey: "AccountId");

            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var matching = NewDto(modelGuid, "AccountId", UniqueValue("KeyMatch"), ruleName);
            var savedMatching = await service.InsertAsync(matching);
            createdIds.Add(savedMatching.Id);

            var act = async () =>
                await service.InsertAsync(NewDto(modelGuid, "IP", UniqueValue("KeyMismatch"), ruleName));

            await act.Should().ThrowAsync<DtoValidationException>(
                "a rule bound to one override key must not be reachable from another");
        }

        [Fact]
        public async Task InsertPersistsAndReturnsVersionOneAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(modelGuid, "IP", UniqueValue("Insert"), ruleName));
            createdIds.Add(saved.Id);

            saved.Id.Should().BeGreaterThan(0);
            saved.Version.Should().Be(1);
            saved.CreatedUser.Should().Be(fx.Seed.UserWithPermission);
            saved.CreatedDate.Should().NotBeNull();
            saved.CreatedDate!.Value.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        }

        [Fact]
        public async Task GetAllReturnsCreatedRowAndGetByIdReturnsItAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var keyValue = UniqueValue("GetAll");
            var saved = await service.InsertAsync(NewDto(modelGuid, "IP", keyValue, ruleName));
            createdIds.Add(saved.Id);

            var all = await service.GetAsync();
            all.Should().Contain(d => d.Id == saved.Id && d.OverrideKeyValue == keyValue);

            var byId = await service.GetByIdAsync(saved.Id);
            byId.Should().NotBeNull();
            byId!.OverrideKeyValue.Should().Be(keyValue);
            byId.EntityAnalysisModelActivationRuleName.Should().Be(ruleName);
        }

        [Fact]
        public async Task GetByEntityAnalysisModelGuidReturnsOnlyRowsForThatModelAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelAId, modelAGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleAName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelAId);
            var (modelBId, modelBGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleBName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelBId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var savedA = await service.InsertAsync(NewDto(modelAGuid, "IP", UniqueValue("ByModelA"), ruleAName));
            createdIds.Add(savedA.Id);
            var savedB = await service.InsertAsync(NewDto(modelBGuid, "IP", UniqueValue("ByModelB"), ruleBName));
            createdIds.Add(savedB.Id);

            var forModelA = await service.GetByEntityAnalysisModelGuidAsync(modelAGuid);
            forModelA.Should().Contain(d => d.Id == savedA.Id);
            forModelA.Should().NotContain(d => d.Id == savedB.Id);
        }

        [Fact]
        public async Task UpdateTogglesOffExistingRowAndOnANewRowAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            const string key = "IP";
            var keyValue = UniqueValue("Toggle");

            var toggleOn = NewDto(modelGuid, key, keyValue, ruleName);
            var firstResult = await service.UpdateAsync(toggleOn);
            firstResult.Id.Should().BeGreaterThan(0);
            createdIds.Add(firstResult.Id);

            var stillOn = await service.GetByEntityAnalysisModelGuidAsync(modelGuid);
            stillOn.Should().ContainSingle(d => d.OverrideKeyValue == keyValue);

            var toggleOff = NewDto(modelGuid, key, keyValue, ruleName);
            await service.UpdateAsync(toggleOff);

            var nowOff = await service.GetByEntityAnalysisModelGuidAsync(modelGuid);
            nowOff.Should().BeEmpty();
        }

        [Fact]
        public async Task UpdateDeleteExpiryDateUpdatesActiveRowAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            const string key = "IP";
            var keyValue = UniqueValue("Expiry");
            var saved = await service.UpdateAsync(NewDto(modelGuid, key, keyValue, ruleName));
            createdIds.Add(saved.Id);

            var expiry = DateTimeOffset.UtcNow.AddDays(1);
            var updateDto = NewDto(modelGuid, key, keyValue, ruleName);
            updateDto.DeleteExpiryDate = expiry;

            var updated = await service.UpdateDeleteExpiryDateAsync(updateDto);
            updated.DeleteExpiryDate.Should().BeCloseTo(expiry, TimeSpan.FromSeconds(2));
            updated.Version.Should().Be(2);
        }

        [Fact]
        public async Task TheOverrideKeyIsStoredAsTheTokenOfTheRequestFieldTheRuleNamesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId,
                overrideKey: "Account_Id");
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var keyValue = UniqueValue("Token");

            (await service.ValidateAsync(NewDto(modelGuid, " Account Id ", keyValue, ruleName))).Errors.Should()
                .BeEmpty();

            var saved = await service.InsertAsync(NewDto(modelGuid, " Account Id ", keyValue, ruleName));
            createdIds.Add(saved.Id);

            saved.OverrideKey.Should().Be("Account_Id");
            (await dbContext.EntityAnalysisModelActivationRuleOverride.Where(w => w.Id == saved.Id)
                .Select(s => s.OverrideKey).FirstAsync()).Should().Be("Account_Id");

            var expiry = NewDto(modelGuid, "Account-Id", keyValue, ruleName);
            expiry.DeleteExpiryDate = DateTimeOffset.UtcNow.AddDays(1);

            (await service.UpdateDeleteExpiryDateAsync(expiry)).Id.Should().Be(saved.Id);
        }

        [Fact]
        public async Task TheActivationRuleNameIsStoredAsTheTokenTheEngineComparesWithAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var identity = Guid.NewGuid().ToString("N");
            var token = $"Rule_{identity}";
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId, token);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var keyValue = UniqueValue("RuleToken");

            var saved = await service.InsertAsync(NewDto(modelGuid, "IP", keyValue, $" Rule {identity} "));
            createdIds.Add(saved.Id);

            saved.EntityAnalysisModelActivationRuleName.Should().Be(ruleName);
            (await dbContext.EntityAnalysisModelActivationRuleOverride.Where(w => w.Id == saved.Id)
                .Select(s => s.EntityAnalysisModelActivationRuleName).FirstAsync()).Should().Be(ruleName);
        }

        [Fact]
        public async Task UpdateDeleteExpiryDateForMissingRowThrowsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(modelGuid, "IP", UniqueValue("NoExpiry"), ruleName);
            dto.DeleteExpiryDate = DateTimeOffset.UtcNow.AddDays(1);

            await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateDeleteExpiryDateAsync(dto));
        }

        [Fact]
        public async Task UpdateDeleteExpiryDateOfAForceRowIsRefusedWithoutTheForceOverridePermissionAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var keyValue = UniqueValue("ForceExpiry");

            var forced = await new EntityAnalysisModelActivationRuleOverrideRepository(dbContext,
                    fx.Seed.UserWithPermission)
                .InsertAsync(new Data.Poco.EntityAnalysisModelActivationRuleOverride
                {
                    EntityAnalysisModelGuid = modelGuid,
                    OverrideKey = "IP",
                    OverrideKeyValue = keyValue,
                    EntityAnalysisModelActivationRuleName = ruleName,
                    OverrideKind = (byte)EntityAnalysisModelOverrideKind.Force
                });
            createdIds.Add(forced.Id);

            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelGuid, "IP", keyValue, ruleName);
            dto.DeleteExpiryDate = DateTimeOffset.UtcNow.AddDays(30);

            var act = async () => await service.UpdateDeleteExpiryDateAsync(dto);

            await act.Should().ThrowAsync<ForbiddenException>(
                "extending or clearing the expiry of a Force override is widening it, so it needs the Force permission");
        }

        [Fact]
        public async Task InsertKeepsTheDeleteExpiryDateTheCallerSuppliedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var expiry = DateTimeOffset.UtcNow.AddDays(2);
            var dto = NewDto(modelGuid, "IP", UniqueValue("InsertExpiry"), ruleName);
            dto.DeleteExpiryDate = expiry;

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            saved.DeleteExpiryDate.Should().NotBeNull();
            saved.DeleteExpiryDate!.Value.Should().BeCloseTo(expiry.UtcDateTime, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public async Task UpdateWithAnIdThatMatchesNoVisibleRowThrowsNotFoundAndCreatesNothingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(modelGuid, "IP", UniqueValue("UnknownId"), ruleName);
            dto.Id = int.MaxValue - 1;

            await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(dto));

            var rows = await service.GetByEntityAnalysisModelGuidAsync(modelGuid);
            rows.Should().BeEmpty();
        }

        [Fact]
        public async Task DeleteSoftDeletesAndRowDisappearsFromReadsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(modelGuid, "IP", UniqueValue("Delete"), ruleName));
            createdIds.Add(saved.Id);

            await service.DeleteAsync(saved.Id);

            var byId = await service.GetByIdAsync(saved.Id);
            byId.Should().BeNull();
        }

        [Fact]
        public async Task DeleteOfMissingRowThrowsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(int.MaxValue - 1));
        }

        [Fact]
        public async Task EveryMethodThrowsForbiddenWhenPermissionMissingAndWritesNoRowAsync()
        {
            await using var writerDb = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(writerDb, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(writerDb, fx.Seed.UserWithPermission, modelId);
            var writer = await BuildServiceAsync(writerDb, fx.Seed.UserWithPermission);
            var seedRow = await writer.InsertAsync(NewDto(modelGuid, "IP", UniqueValue("Forbidden"), ruleName));
            createdIds.Add(seedRow.Id);

            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithoutPermission);

            var beforeCount = await dbContext.GetTable<Data.Poco.EntityAnalysisModelActivationRuleOverride>()
                .CountAsync(w => w.OverrideKeyValue!.StartsWith(DatabaseFixture.Prefix));

            await Assert.ThrowsAsync<ForbiddenException>(() =>
                service.InsertAsync(NewDto(modelGuid, "IP", UniqueValue("Denied"), ruleName)));

            await Assert.ThrowsAsync<ForbiddenException>(() => service.GetByIdAsync(seedRow.Id));
            await Assert.ThrowsAsync<ForbiddenException>(() => service.GetAsync());

            await Assert.ThrowsAsync<ForbiddenException>(() =>
                service.GetByEntityAnalysisModelGuidAsync(modelGuid));

            await Assert.ThrowsAsync<ForbiddenException>(() =>
                service.UpdateAsync(NewDto(modelGuid, "IP", UniqueValue("DeniedUpdate"), ruleName)));

            await Assert.ThrowsAsync<ForbiddenException>(() => service.DeleteAsync(seedRow.Id));

            var afterCount = await dbContext.GetTable<Data.Poco.EntityAnalysisModelActivationRuleOverride>()
                .CountAsync(w => w.OverrideKeyValue!.StartsWith(DatabaseFixture.Prefix));
            afterCount.Should().Be(beforeCount);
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
                EntityAnalysisModelActivationRuleOverrideService.CreateAsync(dbContext, userName, log, localizers,
                    new NullServiceChangeBus(), TestLog.NoOp));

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
        public async Task UserInTenantBCannotGetOrDeleteTenantARowAsync()
        {
            await using var ownerDb = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(ownerDb, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(ownerDb, fx.Seed.UserWithPermission, modelId);
            var owner = await BuildServiceAsync(ownerDb, fx.Seed.UserWithPermission);
            var saved = await owner.InsertAsync(NewDto(modelGuid, "IP", UniqueValue("Isolation"), ruleName));
            createdIds.Add(saved.Id);

            await using var dbContext = fx.GetDbContext();
            var otherTenant = await BuildServiceAsync(dbContext, fx.Seed.UserTenantB);

            var byId = await otherTenant.GetByIdAsync(saved.Id);
            byId.Should().BeNull();

            await Assert.ThrowsAsync<NotFoundException>(() => otherTenant.DeleteAsync(saved.Id));

            var stillThere = await owner.GetByIdAsync(saved.Id);
            stillThere.Should().NotBeNull();
        }

        [Fact]
        public async Task GetAllAsTenantBNeverContainsTenantARowsAsync()
        {
            await using var ownerDb = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(ownerDb, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(ownerDb, fx.Seed.UserWithPermission, modelId);
            var owner = await BuildServiceAsync(ownerDb, fx.Seed.UserWithPermission);
            var saved = await owner.InsertAsync(NewDto(modelGuid, "IP", UniqueValue("TenantAOnly"), ruleName));
            createdIds.Add(saved.Id);

            await using var dbContext = fx.GetDbContext();
            var otherTenant = await BuildServiceAsync(dbContext, fx.Seed.UserTenantB);
            var all = await otherTenant.GetAsync();

            all.Should().NotContain(d => d.Id == saved.Id);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task OverrideKeyRequiredRejectsNullEmptyOrWhitespaceAsync(string? key)
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelGuid, key!, UniqueValue("BadKey"), ruleName);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));

            ex.Result.Errors.Should().Contain(e =>
                e.PropertyName == nameof(EntityAnalysisModelActivationRuleOverrideDto.OverrideKey) &&
                e.ErrorCode == "OverrideKeyNotEmpty");
        }

        [Fact]
        public async Task OverrideKeyOverMaximumLengthIsRejectedWithErrorCodeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelGuid, new string('k', 257), UniqueValue("BadKeyLen"), ruleName);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "OverrideKeyMaximumLength");
        }

        [Fact]
        public async Task OverrideKeyValueRequiredRejectsEmptyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelGuid, "IP", "", ruleName);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "OverrideKeyValueNotEmpty");
        }

        [Fact]
        public async Task OverrideKeyValueOverMaximumLengthIsRejectedWithErrorCodeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelGuid, "IP", new string('v', 257), ruleName);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "OverrideKeyValueMaximumLength");
        }

        [Fact]
        public async Task EmptyEntityAnalysisModelGuidIsRejectedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(Guid.Empty, "IP", UniqueValue("BadGuid"), "SomeRule");

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "EntityAnalysisModelGuidNotEmpty");
        }

        [Fact]
        public async Task NonExistentEntityAnalysisModelGuidIsRejectedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(Guid.NewGuid(), "IP", UniqueValue("MissingModel"), "SomeRule");

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "EntityAnalysisModelGuidNotFound");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task EntityAnalysisModelActivationRuleNameRequiredRejectsNullEmptyOrWhitespaceAsync(
            string? name)
        {
            await using var dbContext = fx.GetDbContext();
            var (_, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelGuid, "IP", UniqueValue("BadRuleName"), name!);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "EntityAnalysisModelActivationRuleNameNotEmpty");
        }

        [Fact]
        public async Task NonExistentEntityAnalysisModelActivationRuleNameIsRejectedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (_, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelGuid, "IP", UniqueValue("MissingRule"), UniqueValue("NoSuchRule"));

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "EntityAnalysisModelActivationRuleNameNotFound");
        }

        [Fact]
        public async Task EntityAnalysisModelActivationRuleNameFromAnotherModelIsRejectedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (_, modelAGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var (modelBId, _) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleOnModelBName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelBId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(modelAGuid, "IP", UniqueValue("CrossModelRule"), ruleOnModelBName);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "EntityAnalysisModelActivationRuleNameNotFound");
        }

        [Fact]
        public async Task DeleteExpiryDateInThePastIsRejectedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelGuid, "IP", UniqueValue("PastExpiry"), ruleName);
            dto.DeleteExpiryDate = DateTimeOffset.UtcNow.AddDays(-1);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "DeleteExpiryDateMustBeFuture");
        }

        [Fact]
        public async Task TamperedIdentityAndAuditFieldsOnInsertHaveNoEffectAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(modelGuid, "IP", UniqueValue("Tamper"), ruleName);
            dto.CreatedUser = "someone-else";
            dto.Version = 999;

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            saved.CreatedUser.Should().Be(fx.Seed.UserWithPermission);
            saved.Version.Should().Be(1);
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
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var log = new TestLog();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission, log);

            var saved = await service.InsertAsync(NewDto(modelGuid, "IP", UniqueValue("LogInsert"), ruleName));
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
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var log = new TestLog(false);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission, log);

            var saved = await service.InsertAsync(NewDto(modelGuid, "IP", UniqueValue("Gated"), ruleName));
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
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelGuid, "IP", UniqueValue("Span"), ruleName));
            createdIds.Add(saved.Id);

            var createSpan = activities.Should()
                .ContainSingle(a => a.OperationName == "EntityAnalysisModelActivationRuleOverride.Create")
                .Subject;
            createSpan.GetTagItem("jube.outcome").Should().Be("ok");
            createSpan.GetTagItem("jube.entity.id").Should().Be(saved.Id);
        }

        [Fact]
        public async Task EachCallRecordsOneDurationMeasurementAsync()
        {
            using var collector = new MetricCollector<double>(ServiceDiagnostics.OperationDuration);

            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelGuid, "IP", UniqueValue("Metric"), ruleName));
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
            var serviceChangeBus = new CapturingBus();
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);

            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission,
                serviceChangeBus: serviceChangeBus);

            var saved = await service.InsertAsync(NewDto(modelGuid, "IP", UniqueValue("Reactive"), ruleName));
            createdIds.Add(saved.Id);

            serviceChangeBus.Published.Should().ContainSingle();
            serviceChangeBus.Published[0].Kind.Should().Be(ServiceChangeKind.Created);
            serviceChangeBus.Published[0].EntityId.Should().Be(saved.Id);
        }

        [Fact]
        public async Task ReadsAndFailuresPublishNothingAsync()
        {
            var serviceChangeBus = new CapturingBus();
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);

            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission,
                serviceChangeBus: serviceChangeBus);

            await service.GetAsync();

            await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.InsertAsync(NewDto(modelGuid, "IP", "", ruleName)));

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
                "EntityAnalysisModelActivationRuleOverrideList",
                "EntityAnalysisModelActivationRuleOverrideGet",
                "EntityAnalysisModelActivationRuleOverrideGetByEntityAnalysisModelGuid",
                "EntityAnalysisModelActivationRuleOverrideCreate",
                "EntityAnalysisModelActivationRuleOverrideUpdate",
                "EntityAnalysisModelActivationRuleOverrideUpdateDeleteExpiryDate",
                "EntityAnalysisModelActivationRuleOverrideDelete"
            ]);
        }

        [Fact]
        public async Task ListAsyncClampsTakeAndPaginatesDeterministicallyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (modelId, modelGuid) = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleName = await CreateActivationRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            for (var i = 0; i < 3; i++)
            {
                var saved = await service.InsertAsync(NewDto(modelGuid, "IP", UniqueValue($"Page{i}"), ruleName));
                createdIds.Add(saved.Id);
            }

            var page = await service.ListAsync(2);
            page.Items.Count.Should().BeLessThanOrEqualTo(2);

            var oversized = await service.ListAsync(10_000);
            oversized.Items.Count.Should().BeLessThanOrEqualTo(200);
        }
    }
}