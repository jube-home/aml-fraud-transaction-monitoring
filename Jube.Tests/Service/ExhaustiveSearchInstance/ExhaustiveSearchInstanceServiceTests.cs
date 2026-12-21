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
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Analytics.Anomaly;
using Jube.Analytics.Anomaly.Models;
using Jube.Data.Query;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.ExhaustiveSearchInstance;
using Jube.Service.Agent.ServiceToolCatalogue;
using Jube.Service.Exceptions.ExhaustiveSearchInstance;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Service.Observability;
using Jube.Service.EntityApproval;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Reactivity.Models;
using Jube.Service.Repository.ExhaustiveSearchInstance;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Reactivity;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using MessagePack;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using Jube.BackgroundJobs;

namespace Jube.Test.Service.ExhaustiveSearchInstance
{
    using ExhaustiveSearchInstanceService = ExhaustiveSearchInstanceService;

    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ExhaustiveSearchInstanceServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> createdIds = [];
        private readonly List<int> createdModelIds = [];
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

            await dbContext.EntityApproval.Where(w => createdIds.Contains(w.EntityId ?? 0)
                                                      && w.EntityApprovalKindId ==
                                                      (int)EntityApprovalKind.ExhaustiveSearchInstance).DeleteAsync();

            foreach (var id in createdIds)
            {
                await dbContext.GetTable<ExhaustiveSearchInstanceVersion>()
                    .Where(w => w.ExhaustiveSearchInstanceId == id).DeleteAsync();

                await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>().Where(w => w.Id == id).DeleteAsync();
            }

            foreach (var modelId in createdModelIds)
            {
                await dbContext.GetTable<EntityAnalysisModelVersion>().Where(w => w.EntityAnalysisModelId == modelId)
                    .DeleteAsync();

                await dbContext.EntityAnalysisModelRequestXpath.Where(w => w.EntityAnalysisModelId == modelId)
                    .DeleteAsync();

                await dbContext.EntityAnalysisModel.Where(w => w.Id == modelId).DeleteAsync();
            }
        }

        private static Task<ExhaustiveSearchInstanceService> BuildServiceAsync(
            DbContext dbContext, string? userName, ILog? log = null, ILog? auditLog = null,
            IServiceChangeBus? serviceChangeBus = null)
        {
            return ExhaustiveSearchInstanceService.CreateAsync(
                dbContext, userName, log ?? TestLog.NoOp, localizers, serviceChangeBus ?? new NullServiceChangeBus(),
                auditLog ?? TestLog.NoOp);
        }

        private async Task<int> CreateParentModelAsync(DbContext dbContext, string createdUser)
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

            return saved.Id;
        }

        private static ExhaustiveSearchInstanceDto NewDto(int entityAnalysisModelId, string name)
        {
            return new ExhaustiveSearchInstanceDto
            {
                EntityAnalysisModelId = entityAnalysisModelId,
                Name = name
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
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("Insert")));
            createdIds.Add(saved.Id);

            saved.Id.Should().BeGreaterThan(0);
            saved.Version.Should().Be(1);
            saved.CreatedUser.Should().Be(fx.Seed.UserWithPermission);
            saved.CreatedDate.Should().NotBeNull();
            saved.CreatedDate!.Value.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
            saved.Guid.Should().NotBe(Guid.Empty);
            saved.StatusId.Should().Be(0);
            saved.Models.Should().Be(0);
            saved.ModelsSinceBest.Should().Be(0);
            saved.Score.Should().Be(0);
            saved.TopologyComplexity.Should().Be(0);

            var fetched = await service.GetByIdAsync(saved.Id);
            fetched!.StatusId.Should().Be(0);
        }

        [Fact]
        public async Task
            SettingTheThresholdRaisesAPendingVersionAndTheApprovedReadKeepsTheOldValueUntilApprovedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var maker = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermissionNoApproval);
            var dto = NewDto(modelId, UniqueName("Threshold"));
            dto.MonitoringThreshold = 0.6;
            var saved = await maker.InsertAsync(dto);
            createdIds.Add(saved.Id);
            var checker = await EntityApprovalService.CreateAsync(dbContext, fx.Seed.UserWithPermission,
                TestLog.NoOp, ApprovalRequirements.Defaults, new NullServiceChangeBus());
            await checker.ApproveAsync(EntityApprovalKind.ExhaustiveSearchInstance, saved.Id, 1);
            var repository = new ExhaustiveSearchInstanceRepository(dbContext, tenantRegistryId);

            var changed = await maker.SetMonitoringThresholdAsync(saved.Id, 0.9);

            (changed.Version, changed.MonitoringThreshold).Should().Be((2, 0.9));
            (await ApprovedAsync()).Should().Be(0.6);

            await checker.ApproveAsync(EntityApprovalKind.ExhaustiveSearchInstance, saved.Id, 2);

            (await ApprovedAsync()).Should().Be(0.9);

            return;

            async Task<double?> ApprovedAsync() =>
                (await repository.GetApprovedByEntityAnalysisModelIdOrderByIdAsync(modelId))
                .Single(a => a.Id == saved.Id).MonitoringThreshold;
        }

        [Fact]
        public async Task AnUnchangedThresholdWritesNothingAndATrainedRowCanStillBeSetAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("Unchanged")));
            createdIds.Add(saved.Id);
            await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>().Where(w => w.Id == saved.Id)
                .Set(s => s.StatusId, (byte?)16).UpdateAsync();

            var versions = dbContext.GetTable<ExhaustiveSearchInstanceVersion>()
                .Where(w => w.ExhaustiveSearchInstanceId == saved.Id);

            (await service.SetMonitoringThresholdAsync(saved.Id, null)).Version.Should().Be(1);
            (await versions.CountAsync()).Should().Be(0);

            (await service.SetMonitoringThresholdAsync(saved.Id, 0.7)).Version.Should().Be(2);
            (await service.SetMonitoringThresholdAsync(saved.Id, 0.7)).Version.Should().Be(2);
            (await versions.CountAsync()).Should().Be(1);
        }

        [Fact]
        public async Task TheThresholdSetterRefusesALockedRowANonNumberAndAUserWithoutPermissionAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelId, UniqueName("Refused"));
            dto.Locked = true;
            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            await Assert.ThrowsAsync<NotFoundException>(() => service.SetMonitoringThresholdAsync(saved.Id, 0.9));
            await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.SetMonitoringThresholdAsync(saved.Id, double.NaN));

            var without = await BuildServiceAsync(dbContext, fx.Seed.UserWithoutPermission);
            await Assert.ThrowsAsync<ForbiddenException>(() => without.SetMonitoringThresholdAsync(saved.Id, 0.9));

            var other = await BuildServiceAsync(dbContext, fx.Seed.UserTenantB);
            await Assert.ThrowsAsync<NotFoundException>(() => other.SetMonitoringThresholdAsync(saved.Id, 0.9));

            (await service.GetByIdAsync(saved.Id))!.MonitoringThreshold.Should().BeNull();
        }

        [Fact]
        public async Task InsertedRowSatisfiesTheTrainingEnginesPickupPredicateAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("EnginePickup")));
            createdIds.Add(saved.Id);

            var matchesEnginePredicate = await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>()
                .AnyAsync(w => w.Id == saved.Id && w.StatusId == 0 && (w.Deleted == 0 || w.Deleted == null));

            matchesEnginePredicate.Should().BeTrue();
        }

        private async Task<ExhaustiveSearchInstanceDto> FilteredDtoAsync(DbContext dbContext, string label,
            string field)
        {
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            await dbContext.InsertAsync(new EntityAnalysisModelRequestXpath
            {
                EntityAnalysisModelId = modelId, Name = "Amount", XPath = "$.Amount", DataTypeId = 3, Active = 1,
                Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow, CreatedUser = fx.Seed.UserWithPermission,
                Guid = Guid.NewGuid()
            });
            var dto = NewDto(modelId, UniqueName(label));
            dto.Filter = true;
            dto.FilterJson = "{\"condition\":\"AND\",\"rules\":[{\"id\":\"" + field +
                             "\",\"operator\":\"greater\",\"value\":100}]}";

            return dto;
        }

        [Fact]
        public async Task TheStoredFilterSqlIsCompiledFromTheRulesAndWhatTheCallerSendsIsNeverStoredAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = await FilteredDtoAsync(dbContext, "Compiled", "Payload.Amount");
            dto.FilterSql = "1=1";
            dto.FilterTokens = "[\"hostile\"]";

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            var row = await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>().SingleAsync(w => w.Id == saved.Id);
            row.FilterSql.Should().Contain("'Amount'").And.NotContain("1=1");
            JsonDocument.Parse(row.FilterTokens!).RootElement.EnumerateArray().Single().GetDouble().Should().Be(100);

            saved.Filter = false;
            saved.FilterSql = "1=1";
            var updated = await service.UpdateAsync(saved);

            row = await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>()
                .SingleAsync(w => w.Id == updated.Id && (w.Deleted ?? 0) == 0);
            row.FilterSql.Should().BeNull();
            row.FilterTokens.Should().BeNull();
            row.FilterJson.Should().Contain("Payload.Amount");
        }

        [Fact]
        public async Task AFilterOnAFieldTheModelDoesNotHaveIsRefusedByCreateAndByTheDryRunAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = await FilteredDtoAsync(dbContext, "Unknown", "Payload.NotAField");

            var dryRun = await service.ValidateAsync(dto);

            dryRun.Errors.Should()
                .Contain(e => e.ErrorCode == "FilterJsonNotCompilable" && e.PropertyName == "FilterJson");
            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Select(e => e.ErrorCode).Should().Contain("FilterJsonNotCompilable");
            (await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>()
                .CountAsync(w => w.EntityAnalysisModelId == dto.EntityAnalysisModelId)).Should().Be(0);
        }

        [Fact]
        public async Task GetAllReturnsCreatedRowAndGetByIdReturnsItAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var name = UniqueName("GetAll");
            var saved = await service.InsertAsync(NewDto(modelId, name));
            createdIds.Add(saved.Id);

            var all = await service.GetAsync();
            all.Should().Contain(d => d.Id == saved.Id && d.Name == name);

            var byId = await service.GetByIdAsync(saved.Id);
            byId.Should().NotBeNull();
            byId!.Name.Should().Be(name);
        }

        [Fact]
        public async Task GetByEntityAnalysisModelIdReturnsOnlyRowsForThatModelAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelAId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var modelBId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var savedA = await service.InsertAsync(NewDto(modelAId, UniqueName("ByModelA")));
            createdIds.Add(savedA.Id);
            var savedB = await service.InsertAsync(NewDto(modelBId, UniqueName("ByModelB")));
            createdIds.Add(savedB.Id);

            var forModelA = await service.GetByEntityAnalysisModelIdAsync(modelAId);
            forModelA.Should().Contain(d => d.Id == savedA.Id);
            forModelA.Should().NotContain(d => d.Id == savedB.Id);
        }

        [Fact]
        public async Task UpdateIncrementsVersionAndWritesAuditRowAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("Update")));
            createdIds.Add(saved.Id);

            var dto = NewDto(modelId, saved.Name!);
            dto.Id = saved.Id;
            dto.ReportTable = true;

            var updated = await service.UpdateAsync(dto);

            updated.Version.Should().Be(2);
            updated.ReportTable.Should().BeTrue();
            updated.Guid.Should().Be(saved.Guid);

            var auditRows = await dbContext.GetTable<ExhaustiveSearchInstanceVersion>()
                .Where(w => w.ExhaustiveSearchInstanceId == saved.Id).CountAsync();
            auditRows.Should().Be(1);
        }

        [Fact]
        public async Task UpdateOfRowAlreadyPickedUpForTrainingThrowsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("Training")));
            createdIds.Add(saved.Id);

            await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>()
                .Where(w => w.Id == saved.Id).Set(s => s.StatusId, (byte)1).UpdateAsync();

            var dto = NewDto(modelId, saved.Name!);
            dto.Id = saved.Id;
            await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(dto));
        }

        [Fact]
        public async Task SetActiveOfRowAlreadyPickedUpForTrainingSucceedsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("TrainingActive")));
            createdIds.Add(saved.Id);

            await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>()
                .Where(w => w.Id == saved.Id).Set(s => s.StatusId, (byte)16).UpdateAsync();

            var activated = await service.SetActiveAsync(saved.Id, true);
            activated.Active.Should().BeTrue();

            var deactivated = await service.SetActiveAsync(saved.Id, false);
            deactivated.Active.Should().BeFalse();

            var fetched = await service.GetByIdAsync(saved.Id);
            fetched!.Active.Should().BeFalse();
            fetched.StatusId.Should().Be(16);
        }

        [Fact]
        public async Task SetActiveOfUnknownIdThrowsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await Assert.ThrowsAsync<NotFoundException>(() => service.SetActiveAsync(int.MaxValue, true));
        }

        [Fact]
        public async Task DeleteKeepsRowReachableByIdAndHidesItFromListsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("Delete")));
            createdIds.Add(saved.Id);

            await service.DeleteAsync(saved.Id);

            var byId = await service.GetByIdAsync(saved.Id);
            byId.Should().NotBeNull("a deleted row stays reachable by id so it can be opened and revived");

            var all = await service.GetAsync();
            all.Should().NotContain(d => d.Id == saved.Id);
        }

        [Fact]
        public async Task StopUpdatesStatusToStoppingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("Stop")));
            createdIds.Add(saved.Id);

            await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>().Where(w => w.Id == saved.Id)
                .Set(s => s.StatusId, (byte)1).UpdateAsync();

            await service.StopAsync(saved.Guid);

            var row = await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>()
                .FirstAsync(w => w.Id == saved.Id);
            row.StatusId.Should().Be(18);
        }

        [Fact]
        public async Task StopWhileAwaitingAServerGoesStraightToStoppedAsNoThreadHoldsItAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("StopAwaiting")));
            createdIds.Add(saved.Id);

            await service.StopAsync(saved.Guid);

            var row = await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>()
                .FirstAsync(w => w.Id == saved.Id);
            row.StatusId.Should().Be(19);
        }

        [Fact]
        public async Task StopOnUnknownGuidIsANoOpAndDoesNotThrowAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await service.StopAsync(Guid.NewGuid());
        }

        [Fact]
        public async Task EveryMethodThrowsForbiddenWhenPermissionMissingAndWritesNoRowAsync()
        {
            await using var writerDb = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(writerDb, fx.Seed.UserWithPermission);
            var writer = await BuildServiceAsync(writerDb, fx.Seed.UserWithPermission);
            var seedRow = await writer.InsertAsync(NewDto(modelId, UniqueName("Forbidden")));
            createdIds.Add(seedRow.Id);

            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithoutPermission);

            var beforeCount = await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>()
                .CountAsync(w => w.Name!.StartsWith(DatabaseFixture.Prefix));

            await Assert.ThrowsAsync<ForbiddenException>(() =>
                service.InsertAsync(NewDto(modelId, UniqueName("Denied"))));

            await Assert.ThrowsAsync<ForbiddenException>(() => service.GetByIdAsync(seedRow.Id));

            var updateDto = NewDto(modelId, seedRow.Name!);
            updateDto.Id = seedRow.Id;
            await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateAsync(updateDto));
            await Assert.ThrowsAsync<ForbiddenException>(() => service.SetActiveAsync(seedRow.Id, true));
            await Assert.ThrowsAsync<ForbiddenException>(() => service.StopAsync(seedRow.Guid));
            await Assert.ThrowsAsync<ForbiddenException>(() => service.DeleteAsync(seedRow.Id));
            await Assert.ThrowsAsync<ForbiddenException>(() => service.ResubmitAsync(seedRow.Id));
            await Assert.ThrowsAsync<ForbiddenException>(() => service.RetractAsync(seedRow.Id));

            var afterCount = await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>()
                .CountAsync(w => w.Name!.StartsWith(DatabaseFixture.Prefix));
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
                ExhaustiveSearchInstanceService.CreateAsync(dbContext, userName, log, localizers,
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
        public async Task UserInTenantBCannotGetUpdateOrDeleteTenantARowAsync()
        {
            await using var ownerDb = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(ownerDb, fx.Seed.UserWithPermission);
            var owner = await BuildServiceAsync(ownerDb, fx.Seed.UserWithPermission);
            var saved = await owner.InsertAsync(NewDto(modelId, UniqueName("Isolation")));
            createdIds.Add(saved.Id);

            await using var dbContext = fx.GetDbContext();
            var otherTenant = await BuildServiceAsync(dbContext, fx.Seed.UserTenantB);

            var byId = await otherTenant.GetByIdAsync(saved.Id);
            byId.Should().BeNull();

            var updateDto = NewDto(modelId, saved.Name!);
            updateDto.Id = saved.Id;
            await Assert.ThrowsAsync<NotFoundException>(() => otherTenant.UpdateAsync(updateDto));
            await Assert.ThrowsAsync<NotFoundException>(() => otherTenant.SetActiveAsync(saved.Id, false));
            await Assert.ThrowsAsync<NotFoundException>(() => otherTenant.DeleteAsync(saved.Id));

            var stillThere = await owner.GetByIdAsync(saved.Id);
            stillThere.Should().NotBeNull();
        }

        [Fact]
        public async Task GetAllAsTenantBNeverContainsTenantARowsAsync()
        {
            await using var ownerDb = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(ownerDb, fx.Seed.UserWithPermission);
            var owner = await BuildServiceAsync(ownerDb, fx.Seed.UserWithPermission);
            var saved = await owner.InsertAsync(NewDto(modelId, UniqueName("TenantAOnly")));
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
        public async Task NameRequiredRejectsNullEmptyOrWhitespaceAsync(string? name)
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelId, name!);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));

            ex.Result.Errors.Should().Contain(e =>
                e.PropertyName == nameof(ExhaustiveSearchInstanceDto.Name) && e.ErrorCode == "NameNotEmpty");
        }

        [Fact]
        public async Task NameOverMaximumLengthIsRejectedWithErrorCodeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelId, new string('n', 257));

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "NameMaximumLength");
        }

        [Fact]
        public async Task DuplicateNameWithinSameModelFailsButDifferentModelSucceedsAsync()
        {
            var name = UniqueName("Dup");

            await using var dbContext = fx.GetDbContext();
            var modelAId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var modelBId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var first = await service.InsertAsync(NewDto(modelAId, name));
            createdIds.Add(first.Id);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.InsertAsync(NewDto(modelAId, name)));

            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "NameDuplicate");

            var second = await service.InsertAsync(NewDto(modelBId, name));
            createdIds.Add(second.Id);
        }

        [Fact]
        public async Task InvalidEntityAnalysisModelIdIsRejectedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(0, UniqueName("BadModelId"));

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "EntityAnalysisModelIdInvalid");
        }

        [Fact]
        public async Task AnomalyProbabilityRequiredWhenAnomalyIsTrueAndOutOfRangeIsRejectedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelId, UniqueName("AnomalyRange"));
            dto.Anomaly = true;
            dto.AnomalyProbability = 1.5;

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "AnomalyProbabilityRange");
        }

        [Theory]
        [InlineData(0.0)]
        [InlineData(1.0)]
        [InlineData(-0.1)]
        [InlineData(1.5)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public async Task BaseRateOutsideZeroToOneExclusiveIsRejectedAsync(double baseRate)
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelId, UniqueName("BaseRateBad"));
            dto.BaseRate = baseRate;

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().NotBeEmpty();
        }

        [Fact]
        public async Task BaseRateIsOptionalPersistsOnInsertAndUpdateAndIsSettableByTheClientAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelId, UniqueName("BaseRate"));

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);
            saved.BaseRate.Should().BeNull();

            dto = (await service.GetByIdAsync(saved.Id))!;
            dto.BaseRate = 0.02;
            var updated = await service.UpdateAsync(dto);
            updated.BaseRate.Should().Be(0.02);

            var row = await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>().FirstAsync(w => w.Id == saved.Id);
            row.BaseRate.Should().Be(0.02);
            (await service.GetByIdAsync(saved.Id))!.BaseRate.Should().Be(0.02);

            dto = (await service.GetByIdAsync(saved.Id))!;
            dto.BaseRate = null;
            (await service.UpdateAsync(dto)).BaseRate.Should().BeNull();
        }

        [Fact]
        public void TheServerWrittenCalibrationColumnsAreNotOnTheClientWritableInstanceDto()
        {
            var names = typeof(ExhaustiveSearchInstanceDto).GetProperties().Select(p => p.Name).ToList();

            names.Should().Contain("BaseRate");

            names.Should().Contain("CalibrationMethod",
                "the requested calibration method is a client choice, like DataSourceId, not a server-computed " +
                "result");

            string[] serverWrittenNames =
            [
                "CalibrationInput", "CalibrationSlope", "CalibrationIntercept", "CalibrationEpsilon",
                "CalibrationPrior", "CalibrationSampleSize", "CalibrationStatus", "CalibrationReason",
                "CalibrationQualityJson", "CalibrationParametersJson", "TrainingPrior", "BaseRateSource"
            ];

            names.Should().NotContain(n => serverWrittenNames.Contains(n));
        }

        [Fact]
        public async Task AnomalyProbabilityNotValidatedWhenAnomalyIsFalseAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelId, UniqueName("AnomalyOff"));
            dto.Anomaly = false;
            dto.AnomalyProbability = 99;

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);
        }

        [Fact]
        public async Task FilterFieldsRequiredWhenFilterIsTrueAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelId, UniqueName("FilterOn"));
            dto.Filter = true;

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().ContainSingle(e => e.ErrorCode == "FilterJsonNotEmpty");
            ex.Result.Errors.Should()
                .NotContain(e => e.PropertyName == "FilterSql" || e.PropertyName == "FilterTokens");
        }

        [Fact]
        public async Task FilterFieldsPersistWhenFilterIsTrueAndSuppliedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelId, UniqueName("FilterSupplied"));
            dto.Filter = true;
            await new EntityAnalysisModelRequestXpathRepository(dbContext, fx.Seed.UserWithPermission).InsertAsync(
                new EntityAnalysisModelRequestXpath
                {
                    EntityAnalysisModelId = modelId, Name = "Amount", DataTypeId = 3, Active = 1, Locked = 0,
                    Deleted = 0
                });
            dto.FilterJson = "{\"condition\":\"AND\",\"rules\":[{\"id\":\"Payload.Amount\"," +
                             "\"operator\":\"greater\",\"value\":1}]}";
            dto.FilterSql = "1=1";
            dto.FilterTokens = "[9]";

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            var fetched = await service.GetByIdAsync(saved.Id);
            fetched!.FilterJson.Should().NotBeNullOrEmpty();

            fetched.FilterJson.Should().Contain("Payload.Amount");
            fetched.FilterSql.Should().Be("((\"Json\"-> 'payload' ->> 'Amount')::double precision > (@1))");
            JsonDocument.Parse(fetched.FilterTokens!).RootElement.EnumerateArray().Single().GetDouble()
                .Should().Be(1);
        }

        [Fact]
        public async Task TamperedIdentityAuditAndTrainingStatusFieldsOnInsertHaveNoEffectAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(modelId, UniqueName("Tamper"));
            dto.CreatedUser = "someone-else";
            dto.Version = 999;
            dto.StatusId = 16;
            dto.Score = 12345;
            dto.Guid = Guid.Parse("11111111-1111-1111-1111-111111111111");

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            saved.CreatedUser.Should().Be(fx.Seed.UserWithPermission);
            saved.Version.Should().Be(1);
            saved.Guid.Should().NotBe(Guid.Parse("11111111-1111-1111-1111-111111111111"));
            saved.StatusId.Should().Be(0);
            saved.Score.Should().Be(0);

            var fetched = await service.GetByIdAsync(saved.Id);
            fetched!.StatusId.Should().Be(0);
            fetched.Score.Should().Be(0);
        }

        [Fact]
        public async Task TamperedIdentityAndAuditFieldsOnUpdateHaveNoEffectAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("TamperUpdate")));
            createdIds.Add(saved.Id);

            var dto = NewDto(modelId, saved.Name!);
            dto.Id = saved.Id;

            var updated = await service.UpdateAsync(dto);
            updated.Guid.Should().Be(saved.Guid);
            updated.Version.Should().Be(2);
        }

        [Fact]
        public async Task UpdateOfLockedRowThrowsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("Locked")));
            createdIds.Add(saved.Id);

            await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>()
                .Where(w => w.Id == saved.Id).Set(s => s.Locked, (byte)1).UpdateAsync();

            var dto = NewDto(modelId, saved.Name!);
            dto.Id = saved.Id;
            await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(dto));
        }

        [Fact]
        public async Task UpdateOfSoftDeletedRowRevivesItAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("PreDeleted")));
            createdIds.Add(saved.Id);

            await service.DeleteAsync(saved.Id);

            var dto = NewDto(modelId, saved.Name!);
            dto.Id = saved.Id;
            await service.UpdateAsync(dto);

            (await service.GetByIdAsync(saved.Id)).Should().NotBeNull(
                "an update to a deleted row revives it, so it is reachable by id");
        }

        [Fact]
        public async Task UpdateOfNeverExistedIdThrowsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(modelId, UniqueName("Missing"));
            dto.Id = int.MaxValue - 1;

            await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(dto));
        }

        [Fact]
        public async Task DeleteOfMissingOrAlreadyDeletedRowThrowsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(int.MaxValue - 1));

            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("DoubleDelete")));
            createdIds.Add(saved.Id);
            await service.DeleteAsync(saved.Id);

            await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(saved.Id));
        }

        [Fact]
        public async Task ResubmitOfNonRejectedVersionThrowsApprovalRefusedAndWritesNoRowAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("ResubmitPending")));
            createdIds.Add(saved.Id);

            await Assert.ThrowsAsync<ApprovalRefusedException>(() => service.ResubmitAsync(saved.Id));

            (await service.GetByIdAsync(saved.Id))!.Version.Should().Be(1);
        }

        [Fact]
        public async Task ResubmitOfRejectedVersionBumpsVersionArchivesOldAndKeepsContentAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("ResubmitRejected")));
            createdIds.Add(saved.Id);

            await EntityApprovalSeed.RejectAsync(dbContext, EntityApprovalKind.ExhaustiveSearchInstance,
                saved.Id, 1, tenantRegistryId);

            var resubmitted = await service.ResubmitAsync(saved.Id);

            resubmitted.Version.Should().Be(2);
            resubmitted.Name.Should().Be(saved.Name);

            var auditRows = await dbContext.GetTable<ExhaustiveSearchInstanceVersion>()
                .Where(w => w.ExhaustiveSearchInstanceId == saved.Id).CountAsync();
            auditRows.Should().Be(1);
        }

        [Fact]
        public async Task ResubmitOfRejectedDeleteKeepsDeletedTrueAndReopensApprovalAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("ResubmitDelete")));
            createdIds.Add(saved.Id);

            await service.DeleteAsync(saved.Id);
            await EntityApprovalSeed.RejectAsync(dbContext, EntityApprovalKind.ExhaustiveSearchInstance,
                saved.Id, 2, tenantRegistryId);

            var resubmitted = await service.ResubmitAsync(saved.Id);

            resubmitted.Version.Should().Be(3);
            (await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>()
                    .Where(w => w.Id == resubmitted.Id).Select(s => s.Deleted).FirstAsync()).GetValueOrDefault()
                .Should()
                .Be(1,
                    "resubmitting a rejected delete must re-open approval without un-deleting it");
        }

        [Fact]
        public async Task RetractOfNonRejectedVersionThrowsApprovalRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("RetractPending")));
            createdIds.Add(saved.Id);

            await Assert.ThrowsAsync<ApprovalRefusedException>(() => service.RetractAsync(saved.Id));
        }

        [Fact]
        public async Task RetractWithNoApprovedBaselineThrowsApprovalRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("RetractNoBaseline")));
            createdIds.Add(saved.Id);

            await EntityApprovalSeed.RejectAsync(dbContext, EntityApprovalKind.ExhaustiveSearchInstance,
                saved.Id, 1, tenantRegistryId);

            await Assert.ThrowsAsync<ApprovalRefusedException>(() => service.RetractAsync(saved.Id));
        }

        [Fact]
        public async Task RetractOfRejectedEditRestoresLastApprovedContentAndStampsTheRejectionRetractedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var insertDto = NewDto(modelId, UniqueName("RetractEdit"));
            insertDto.ReportTable = false;
            var saved = await service.InsertAsync(insertDto);
            createdIds.Add(saved.Id);

            await EntityApprovalSeed.ApproveAsync(dbContext, EntityApprovalKind.ExhaustiveSearchInstance,
                saved.Id, 1, tenantRegistryId);

            var updateDto = NewDto(modelId, saved.Name!);
            updateDto.Id = saved.Id;
            updateDto.ReportTable = true;
            await service.UpdateAsync(updateDto);

            await EntityApprovalSeed.RejectAsync(dbContext, EntityApprovalKind.ExhaustiveSearchInstance,
                saved.Id, 2, tenantRegistryId);

            var retracted = await service.RetractAsync(saved.Id);

            retracted.Version.Should().Be(3);
            retracted.ReportTable.Should().BeFalse("retracting abandons the rejected edit and restores the last " +
                                                   "approved content");
            retracted.Name.Should().Be(saved.Name);

            var rejectionRow = await dbContext.EntityApproval.FirstAsync(w =>
                w.EntityApprovalKindId == (int)EntityApprovalKind.ExhaustiveSearchInstance
                && w.EntityId == saved.Id && w.EntityVersion == 2
                && w.StateId == (int)EntityApprovalState.Rejected);
            rejectionRow.ReturnedDate.Should().NotBeNull();
            rejectionRow.ReturnedUser.Should().Be(fx.Seed.UserWithPermission);
        }

        [Fact]
        public async Task RetractOfRejectedDeleteUndeletesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("RetractDelete")));
            createdIds.Add(saved.Id);

            await EntityApprovalSeed.ApproveAsync(dbContext, EntityApprovalKind.ExhaustiveSearchInstance,
                saved.Id, 1, tenantRegistryId);

            await service.DeleteAsync(saved.Id);
            await EntityApprovalSeed.RejectAsync(dbContext, EntityApprovalKind.ExhaustiveSearchInstance,
                saved.Id, 2, tenantRegistryId);

            var retracted = await service.RetractAsync(saved.Id);

            retracted.Version.Should().Be(3);
            (await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>()
                .Where(w => w.Id == retracted.Id).Select(s => s.Deleted).FirstAsync()).GetValueOrDefault().Should().Be(
                0,
                "retracting a rejected delete undeletes the record");
        }

        [Fact]
        public async Task ActiveAndLockedRoundTripBoolToByteAndBackAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var dto = NewDto(modelId, UniqueName("ActiveLocked"));
            dto.Active = true;

            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            var fetched = await service.GetByIdAsync(saved.Id);
            fetched!.Active.Should().BeTrue();
            fetched.Locked.Should().BeFalse();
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
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var log = new TestLog();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission, log);

            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("LogInsert")));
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
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var log = new TestLog(false);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission, log);

            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("Gated")));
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
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("Span")));
            createdIds.Add(saved.Id);

            var createSpan = activities.Should()
                .ContainSingle(a => a.OperationName == "ExhaustiveSearchInstance.Create").Subject;
            createSpan.GetTagItem("jube.outcome").Should().Be("ok");
            createSpan.GetTagItem("jube.entity.id").Should().Be(saved.Id);
        }

        [Fact]
        public async Task EachCallRecordsOneDurationMeasurementAsync()
        {
            using var collector = new MetricCollector<double>(ServiceDiagnostics.OperationDuration);

            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("Metric")));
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
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);

            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission,
                serviceChangeBus: serviceChangeBus);

            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("Reactive")));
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
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);

            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission,
                serviceChangeBus: serviceChangeBus);

            await service.GetAsync();

            await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.InsertAsync(NewDto(modelId, "")));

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
                "ExhaustiveSearchInstanceList", "ExhaustiveSearchInstanceGet",
                "ExhaustiveSearchInstanceGetByEntityAnalysisModelId", "ExhaustiveSearchInstanceCreate",
                "ExhaustiveSearchInstanceUpdate", "ExhaustiveSearchInstanceStop", "ExhaustiveSearchInstanceDelete",
                "ExhaustiveSearchInstanceResubmit", "ExhaustiveSearchInstanceRetract"
            ]);
        }

        [Fact]
        public async Task ListAsyncClampsTakeAndPaginatesDeterministicallyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            for (var i = 0; i < 3; i++)
            {
                var saved = await service.InsertAsync(NewDto(modelId, UniqueName($"Page{i}")));
                createdIds.Add(saved.Id);
            }

            var page = await service.ListAsync(2);
            page.Items.Count.Should().BeLessThanOrEqualTo(2);

            var oversized = await service.ListAsync(10_000);
            oversized.Items.Count.Should().BeLessThanOrEqualTo(200);
        }

        [Fact]
        public async Task AnomalyAlgorithmAndParametersPersistAndAreAuditedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(modelId, UniqueName("Anomaly"));
            dto.Anomaly = true;
            dto.AnomalyProbability = 0.05;
            dto.AnomalyAlgorithmId = 1;
            dto.AnomalyParametersJson = "{\"trees\":50,\"reduction\":{\"mode\":\"Standard\"}}";
            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            saved.AnomalyAlgorithmId.Should().Be(1);
            var fetched = await service.GetByIdAsync(saved.Id);
            fetched!.AnomalyAlgorithmId.Should().Be(1);
            fetched.AnomalyParametersJson.Should().Be(dto.AnomalyParametersJson);
            fetched.AnomalyProbability.Should().Be(0.05);

            var update = NewDto(modelId, saved.Name!);
            update.Id = saved.Id;
            update.Anomaly = true;
            update.AnomalyProbability = 0.1;
            update.AnomalyAlgorithmId = 100;
            await service.UpdateAsync(update);

            var afterUpdate = await service.GetByIdAsync(saved.Id);
            afterUpdate!.AnomalyAlgorithmId.Should().Be(100);

            var audit = await dbContext.GetTable<ExhaustiveSearchInstanceVersion>()
                .Where(w => w.ExhaustiveSearchInstanceId == saved.Id).ToListAsync();

            audit.Should().Contain(a =>
                a.AnomalyAlgorithmId == 1 && a.AnomalyParametersJson == dto.AnomalyParametersJson);
        }

        [Fact]
        public async Task DefaultAnomalyAlgorithmIsStoredAsNullAndReadBackAsNullAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(modelId, UniqueName("AnomalyDefault"));
            dto.Anomaly = true;
            dto.AnomalyProbability = 0.5;
            dto.AnomalyAlgorithmId = 0;
            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            saved.AnomalyAlgorithmId.Should().BeNull();
            (await service.GetByIdAsync(saved.Id))!.AnomalyAlgorithmId.Should().BeNull();
        }

        [Fact]
        public async Task TheAnomalyReportIsServerWrittenAndAClientSuppliedValueIsIgnoredAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(modelId, UniqueName("AnomalyReport"));
            dto.AnomalyReportJson = "{\"forged\":true}";
            dto.AnomalySummary = "forged";
            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);
            saved.AnomalyReportJson.Should().BeNull();

            var fetched = await service.GetByIdAsync(saved.Id);
            fetched!.AnomalyReportJson.Should().BeNull();
            fetched.AnomalySummary.Should().BeNull();

            var report = new AnomalyReport
            {
                Algorithm = "IsolationForest",
                Requested = "IsolationForest",
                Rows = 100,
                InputVariables = 4,
                KeptVariables = 4,
                Threshold = new ThresholdApplied("Contamination", 0.9, 0.05, 5, 100)
            };

            var repository = new ExhaustiveSearchInstanceRepository(dbContext);
            await repository.UpdateAnomalyReportAsync(saved.Id, report.ToJson());

            var withReport = await service.GetByIdAsync(saved.Id);
            withReport!.AnomalyReportJson.Should().Be(report.ToJson());
            withReport.AnomalySummary.Should().Contain("IsolationForest").And.Contain("flagged 5 of 100");

            var forgery = NewDto(modelId, saved.Name!);
            forgery.Id = saved.Id;
            forgery.AnomalyReportJson = "{\"forged\":true}";
            forgery.AnomalySummary = "forged";
            await service.UpdateAsync(forgery);
            var afterForgery = await service.GetByIdAsync(saved.Id);
            afterForgery!.AnomalyReportJson.Should().NotContain("forged");
            afterForgery.AnomalySummary.Should().NotBe("forged");
        }

        [Fact]
        public async Task TheAnomalyReportRoundTripsThroughTheMessagePackPreservationFormatAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(modelId, UniqueName("AnomalyPreserve"));
            dto.Anomaly = true;
            dto.AnomalyProbability = 0.05;
            dto.AnomalyAlgorithmId = 2;
            dto.AnomalyParametersJson = "{\"bins\":20}";
            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            var repository = new ExhaustiveSearchInstanceRepository(dbContext);
            await repository.UpdateAnomalyReportAsync(saved.Id, "{\"algorithm\":\"Hbos\"}");

            var poco = await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>()
                .FirstAsync(w => w.Id == saved.Id);

            var bytes = MessagePackSerializer.Serialize(poco);
            var restored = MessagePackSerializer.Deserialize<Data.Poco.ExhaustiveSearchInstance>(bytes);
            restored.AnomalyAlgorithmId.Should().Be(2);
            restored.AnomalyParametersJson.Should().Be("{\"bins\":20}");
            restored.AnomalyReportJson.Should().Be("{\"algorithm\":\"Hbos\"}");

            restored.EntityAnalysisModelId = modelId;
            restored.Name = UniqueName("AnomalyImported");
            restored.Guid = Guid.NewGuid();

            var imported = await new ExhaustiveSearchInstanceRepository(dbContext, fx.Seed.UserWithPermission)
                .InsertAsync(restored);
            createdIds.Add(imported.Id);

            var reread = await dbContext.GetTable<Data.Poco.ExhaustiveSearchInstance>()
                .FirstAsync(w => w.Id == imported.Id);
            reread.AnomalyAlgorithmId.Should().Be(2);
            reread.AnomalyParametersJson.Should().Be("{\"bins\":20}");
            reread.AnomalyReportJson.Should().Be("{\"algorithm\":\"Hbos\"}");
        }

        [Theory]
        [InlineData(-1, null, 0.05, "AnomalyAlgorithmInvalid")]
        [InlineData(12, null, 0.05, "AnomalyAlgorithmInvalid")]
        [InlineData(99, null, 0.05, "AnomalyAlgorithmInvalid")]
        [InlineData(1, "{\"trees\":0}", 0.05, "AnomalyParametersInvalid")]
        [InlineData(1, "{\"unknown\":1}", 0.05, "AnomalyParametersInvalid")]
        [InlineData(1, "not json", 0.05, "AnomalyParametersInvalid")]
        [InlineData(1, "{\"reduction\":{\"correlationThreshold\":9}}", 0.05, "AnomalyParametersInvalid")]
        [InlineData(1, null, 0.9, "AnomalyContaminationRange")]
        [InlineData(100, null, 0d, "AnomalyContaminationRange")]
        [InlineData(0, null, 1.5, "AnomalyProbabilityRange")]
        public async Task InvalidAnomalyAlgorithmParametersAndContaminationAreRejectedAsync(int algorithm,
            string? parameters, double probability, string errorCode)
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(modelId, UniqueName("AnomalyInvalid"));
            dto.Anomaly = true;
            dto.AnomalyProbability = probability;
            dto.AnomalyAlgorithmId = algorithm;
            dto.AnomalyParametersJson = parameters;

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == errorCode);
        }

        [Fact]
        public async Task TheContaminationParameterSatisfiesTheContaminationRuleAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(modelId, UniqueName("AnomalyContamination"));
            dto.Anomaly = true;
            dto.AnomalyProbability = 0.9;
            dto.AnomalyAlgorithmId = 2;
            dto.AnomalyParametersJson = "{\"contamination\":0.1}";
            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);
            saved.AnomalyParametersJson.Should().Be(dto.AnomalyParametersJson);
        }

        [Fact]
        public async Task AGetThatWaitsAnswersWhenTrainingEndsAndOtherwiseReturnsTheAdaptationAsItStandsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var woken = JobWakeSignal.WaitAsync(JobWakeNames.ExhaustiveTraining, TimeSpan.FromSeconds(30),
                CancellationToken.None);

            var saved = await service.InsertAsync(NewDto(modelId, UniqueName("Wait")));
            (await woken).Should().BeTrue();
            createdIds.Add(saved.Id);

            (await service.GetByIdAsync(saved.Id, 1))!.StatusId.Should().Be(0);

            var finishing = Task.Run(async () =>
            {
                await Task.Delay(300);

                await using var worker = fx.GetDbContext();

                await worker.ExhaustiveSearchInstance.Where(w => w.Id == saved.Id)
                    .Set(s => s.StatusId, (byte)16).UpdateAsync();
            });

            (await service.GetByIdAsync(saved.Id, 30))!.StatusId.Should().Be(16);

            await finishing;
        }

        [Fact]
        public async Task ATypedNameIsStoredAndReturnedAsItsTokenAndAnotherSpellingOfItIsADuplicateAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var parent = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var stem = UniqueName("Tok");

            var saved = await service.InsertAsync(NewDto(parent, $" {stem} a-b "));
            createdIds.Add(saved.Id);

            saved.Name.Should().Be($"{stem}_a_b");
            (await service.GetByIdAsync(saved.Id))!.Name.Should().Be($"{stem}_a_b");

            var again = NewDto(parent, saved.Name!);
            again.Id = saved.Id;

            (await service.UpdateAsync(again)).Name.Should().Be($"{stem}_a_b");

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.InsertAsync(NewDto(parent, $"{stem}.a.b")));

            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "NameDuplicate");
            (await service.ValidateAsync(NewDto(parent, $"{stem} a b"))).Errors.Should()
                .Contain(e => e.ErrorCode == "NameDuplicate");
        }
    }
}