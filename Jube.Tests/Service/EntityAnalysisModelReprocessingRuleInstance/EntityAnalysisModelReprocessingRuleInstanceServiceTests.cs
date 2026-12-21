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
using Jube.Dto.EntityAnalysisModelReprocessingRuleInstance;
using Jube.Service.Agent.ServiceToolCatalogue;
using Jube.Service.EntityAnalysisModelReprocessingRuleInstance;
using Jube.Service.Exceptions.EntityAnalysisModelReprocessingRuleInstance;
using Jube.Service.Observability;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Reactivity.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Reactivity;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using Jube.BackgroundJobs;

namespace Jube.Test.Service.EntityAnalysisModelReprocessingRuleInstance
{
    using EntityAnalysisModelReprocessingRuleInstanceService = EntityAnalysisModelReprocessingRuleInstanceService;

    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EntityAnalysisModelReprocessingRuleInstanceServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> createdInstanceIds = [];
        private readonly List<int> createdModelIds = [];
        private readonly List<int> createdReprocessingRuleIds = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            foreach (var id in createdInstanceIds)
            {
                await dbContext.GetTable<Data.Poco.EntityAnalysisModelReprocessingRuleInstance>()
                    .Where(w => w.Id == id).DeleteAsync();
            }

            foreach (var id in createdReprocessingRuleIds)
            {
                await dbContext.GetTable<Data.Poco.EntityAnalysisModelReprocessingRule>().Where(w => w.Id == id)
                    .DeleteAsync();
            }

            foreach (var modelId in createdModelIds)
            {
                await dbContext.GetTable<EntityAnalysisModelVersion>().Where(w => w.EntityAnalysisModelId == modelId)
                    .DeleteAsync();

                await dbContext.EntityAnalysisModel.Where(w => w.Id == modelId).DeleteAsync();
            }
        }

        private static Task<EntityAnalysisModelReprocessingRuleInstanceService> BuildServiceAsync(
            DbContext dbContext, string? userName, ILog? log = null, ILog? auditLog = null,
            IServiceChangeBus? serviceChangeBus = null)
        {
            return EntityAnalysisModelReprocessingRuleInstanceService.CreateAsync(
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

        private async Task<int> CreateParentReprocessingRuleAsync(DbContext dbContext, string createdUser,
            int modelId)
        {
            var repository = new EntityAnalysisModelReprocessingRuleRepository(dbContext, createdUser);

            var saved = await repository.InsertAsync(new Data.Poco.EntityAnalysisModelReprocessingRule
            {
                EntityAnalysisModelId = modelId,
                Name = $"{DatabaseFixture.Prefix}ReprocessingRule{Guid.NewGuid():N}"[..40],
                Priority = 1,
                Active = 1,
                Locked = 0,
                RuleScriptTypeId = 1,
                BuilderRuleScript = "If (1 > 0) Then\n   Return True\nEnd If",
                Json = "{\"valid\":true,\"condition\":\"AND\",\"rules\":[]}",
                CoderRuleScript = "Return True",
                ReprocessingSample = 100,
                ReprocessingValue = 1,
                ReprocessingInterval = "d"
            }).ConfigureAwait(false);

            createdReprocessingRuleIds.Add(saved.Id);

            return saved.Id;
        }

        private static EntityAnalysisModelReprocessingRuleInstanceDto NewDto(int entityAnalysisModelReprocessingRuleId)
        {
            return new EntityAnalysisModelReprocessingRuleInstanceDto
            {
                EntityAnalysisModelReprocessingRuleId = entityAnalysisModelReprocessingRuleId,
                StatusId = 0,
                AvailableCount = 0,
                SampledCount = 0,
                MatchedCount = 0,
                ProcessedCount = 0,
                ErrorCount = 0
            };
        }

        [Fact]
        public async Task InsertPersistsAndReturnsVersionOneAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(ruleId));
            createdInstanceIds.Add(saved.Id);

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
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(ruleId));
            createdInstanceIds.Add(saved.Id);

            var all = await service.GetAsync();
            all.Should().Contain(d => d.Id == saved.Id);

            var byId = await service.GetByIdAsync(saved.Id);
            byId.Should().NotBeNull();
            byId!.EntityAnalysisModelReprocessingRuleId.Should().Be(ruleId);
        }

        [Fact]
        public async Task GetByEntityAnalysisModelReprocessingIdReturnsOnlyRowsForThatRuleAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleAId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var otherModelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleBId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, otherModelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var savedA = await service.InsertAsync(NewDto(ruleAId));
            createdInstanceIds.Add(savedA.Id);
            var savedB = await service.InsertAsync(NewDto(ruleBId));
            createdInstanceIds.Add(savedB.Id);

            var forRuleA = await service.GetByEntityAnalysisModelReprocessingIdAsync(ruleAId);
            forRuleA.Should().Contain(d => d.Id == savedA.Id);
            forRuleA.Should().NotContain(d => d.Id == savedB.Id);
        }

        [Fact]
        public async Task DeleteSoftDeletesAndRowDisappearsFromReadsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(ruleId));
            createdInstanceIds.Add(saved.Id);

            await service.DeleteAsync(saved.Id);

            var byId = await service.GetByIdAsync(saved.Id);
            byId.Should().BeNull();

            var forRule = await service.GetByEntityAnalysisModelReprocessingIdAsync(ruleId);
            forRule.Should().NotContain(d => d.Id == saved.Id);
        }

        [Fact]
        public async Task InsertByExistingUpdateUncompletedCreatesInstanceAtStatusZeroAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertByExistingUpdateUncompletedAsync(NewDto(ruleId));
            createdInstanceIds.Add(saved.Id);

            saved.StatusId.Should().Be(0);
            saved.EntityAnalysisModelReprocessingRuleId.Should().Be(ruleId);
        }

        [Fact]
        public async Task InsertByExistingUpdateUncompletedThrowsConflictWhenUncompletedInstanceExistsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var first = await service.InsertByExistingUpdateUncompletedAsync(NewDto(ruleId));
            createdInstanceIds.Add(first.Id);

            var ex = await Assert.ThrowsAsync<ConflictException>(() =>
                service.InsertByExistingUpdateUncompletedAsync(NewDto(ruleId)));
            ex.Code.Should().Be("Conflict");
        }

        [Fact]
        public async Task EveryMethodThrowsForbiddenWhenPermissionMissingAndWritesNoRowAsync()
        {
            await using var writerDb = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(writerDb, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(writerDb, fx.Seed.UserWithPermission, modelId);
            var writer = await BuildServiceAsync(writerDb, fx.Seed.UserWithPermission);
            var seedRow = await writer.InsertAsync(NewDto(ruleId));
            createdInstanceIds.Add(seedRow.Id);

            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithoutPermission);

            var beforeCount = await dbContext.GetTable<Data.Poco.EntityAnalysisModelReprocessingRuleInstance>()
                .CountAsync(w => w.Id == seedRow.Id);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.InsertAsync(NewDto(ruleId)));
            await Assert.ThrowsAsync<ForbiddenException>(() => service.GetByIdAsync(seedRow.Id));

            await Assert.ThrowsAsync<ForbiddenException>(() => service.DeleteAsync(seedRow.Id));

            var afterCount = await dbContext.GetTable<Data.Poco.EntityAnalysisModelReprocessingRuleInstance>()
                .CountAsync(w => w.Id == seedRow.Id);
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
                EntityAnalysisModelReprocessingRuleInstanceService.CreateAsync(dbContext, userName, log, localizers,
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
            var modelId = await CreateParentModelAsync(ownerDb, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(ownerDb, fx.Seed.UserWithPermission, modelId);
            var owner = await BuildServiceAsync(ownerDb, fx.Seed.UserWithPermission);
            var saved = await owner.InsertAsync(NewDto(ruleId));
            createdInstanceIds.Add(saved.Id);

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
            var modelId = await CreateParentModelAsync(ownerDb, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(ownerDb, fx.Seed.UserWithPermission, modelId);
            var owner = await BuildServiceAsync(ownerDb, fx.Seed.UserWithPermission);
            var saved = await owner.InsertAsync(NewDto(ruleId));
            createdInstanceIds.Add(saved.Id);

            await using var dbContext = fx.GetDbContext();
            var otherTenant = await BuildServiceAsync(dbContext, fx.Seed.UserTenantB);
            var all = await otherTenant.GetAsync();

            all.Should().NotContain(d => d.Id == saved.Id);
        }

        [Fact]
        public async Task CrossTenantEntityAnalysisModelReprocessingRuleIdIsRejectedOnInsertAsync()
        {
            await using var ownerDb = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(ownerDb, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(ownerDb, fx.Seed.UserWithPermission, modelId);

            await using var dbContext = fx.GetDbContext();
            var otherTenant = await BuildServiceAsync(dbContext, fx.Seed.UserTenantB);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() =>
                otherTenant.InsertAsync(NewDto(ruleId)));

            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "EntityAnalysisModelReprocessingRuleIdNotFound");

            var rows = await dbContext.GetTable<Data.Poco.EntityAnalysisModelReprocessingRuleInstance>()
                .CountAsync(w => w.EntityAnalysisModelReprocessingRuleId == ruleId);
            rows.Should().Be(0);
        }

        [Fact]
        public async Task InvalidEntityAnalysisModelReprocessingRuleIdIsRejectedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(NewDto(0)));

            ex.Result.Errors.Should().Contain(e =>
                e.PropertyName == nameof(EntityAnalysisModelReprocessingRuleInstanceDto
                    .EntityAnalysisModelReprocessingRuleId) &&
                e.ErrorCode == "EntityAnalysisModelReprocessingRuleIdInvalid");
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(6)]
        public async Task InvalidStatusIdIsRejectedAsync(int statusId)
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(ruleId);
            dto.StatusId = statusId;

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "StatusIdInvalid");
        }

        [Fact]
        public async Task NegativeAvailableCountIsRejectedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(ruleId);
            dto.AvailableCount = -1;

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(dto));
            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "AvailableCountRange");
        }

        [Fact]
        public async Task TamperedIdentityAndAuditFieldsOnInsertHaveNoEffectAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var dto = NewDto(ruleId);
            dto.CreatedUser = "someone-else";
            dto.Version = 999;

            var saved = await service.InsertAsync(dto);
            createdInstanceIds.Add(saved.Id);

            saved.CreatedUser.Should().Be(fx.Seed.UserWithPermission);
            saved.Version.Should().Be(1);
        }

        [Fact]
        public async Task DeleteOfMissingOrAlreadyDeletedRowThrowsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(int.MaxValue - 1));

            var saved = await service.InsertAsync(NewDto(ruleId));
            createdInstanceIds.Add(saved.Id);
            await service.DeleteAsync(saved.Id);

            await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(saved.Id));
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
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var log = new TestLog();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission, log);

            var saved = await service.InsertAsync(NewDto(ruleId));
            createdInstanceIds.Add(saved.Id);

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
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var log = new TestLog(false);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission, log);

            var saved = await service.InsertAsync(NewDto(ruleId));
            createdInstanceIds.Add(saved.Id);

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
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(ruleId));
            createdInstanceIds.Add(saved.Id);

            var createSpan = activities.Should()
                .ContainSingle(a => a.OperationName == "EntityAnalysisModelReprocessingRuleInstance.Create").Subject;
            createSpan.GetTagItem("jube.outcome").Should().Be("ok");
            createSpan.GetTagItem("jube.entity.id").Should().Be(saved.Id);
        }

        [Fact]
        public async Task EachCallRecordsOneDurationMeasurementAsync()
        {
            using var collector = new MetricCollector<double>(ServiceDiagnostics.OperationDuration);

            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await service.InsertAsync(NewDto(ruleId));
            createdInstanceIds.Add(saved.Id);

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
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);

            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission,
                serviceChangeBus: serviceChangeBus);

            var saved = await service.InsertAsync(NewDto(ruleId));
            createdInstanceIds.Add(saved.Id);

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
            await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);

            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission,
                serviceChangeBus: serviceChangeBus);

            await service.GetAsync();
            await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(NewDto(0)));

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
                "EntityAnalysisModelReprocessingRuleInstanceList", "EntityAnalysisModelReprocessingRuleInstanceGet",
                "EntityAnalysisModelReprocessingRuleInstanceGetByEntityAnalysisModelReprocessingId",
                "EntityAnalysisModelReprocessingRuleInstanceCreate",
                "EntityAnalysisModelReprocessingRuleInstanceInsertByExistingUpdateUncompleted",
                "EntityAnalysisModelReprocessingRuleInstanceDelete"
            ]);
        }

        [Fact]
        public async Task ListAsyncClampsTakeAndPaginatesDeterministicallyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            for (var i = 0; i < 3; i++)
            {
                var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
                var rule = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
                var saved = await service.InsertAsync(NewDto(rule));
                createdInstanceIds.Add(saved.Id);
            }

            var page = await service.ListAsync(2);
            page.Items.Count.Should().BeLessThanOrEqualTo(2);

            var oversized = await service.ListAsync(10_000);
            oversized.Items.Count.Should().BeLessThanOrEqualTo(200);
        }

        [Fact]
        public async Task InsertQueuesServerAssignedStateAndRefusesASecondUncompletedInstanceAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var forged = NewDto(ruleId);
            forged.StatusId = 3;
            forged.ProcessedCount = 12345;
            forged.StartedDate = DateTimeOffset.UtcNow.AddYears(-20);

            var saved = await service.InsertAsync(forged);
            createdInstanceIds.Add(saved.Id);

            saved.StatusId.Should().Be(0);
            saved.ProcessedCount.Should().Be(0);
            saved.StartedDate.Should().BeNull();

            var ex = await Assert.ThrowsAsync<ConflictException>(() => service.InsertAsync(NewDto(ruleId)));
            ex.Code.Should().Be("Conflict");
        }

        [Fact]
        public async Task ARunOnOneRuleRefusesARunOnAnotherRuleOfTheModelUntilItIsFinishedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var firstRuleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var secondRuleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var first = await service.InsertAsync(NewDto(firstRuleId));
            createdInstanceIds.Add(first.Id);

            await Assert.ThrowsAsync<ConflictException>(() => service.InsertAsync(NewDto(secondRuleId)));
            await Assert.ThrowsAsync<ConflictException>(() =>
                service.InsertByExistingUpdateUncompletedAsync(NewDto(secondRuleId)));

            await dbContext.EntityAnalysisModelReprocessingRuleInstance.Where(w => w.Id == first.Id)
                .Set(s => s.StatusId, (byte)4).UpdateAsync();

            var second = await service.InsertByExistingUpdateUncompletedAsync(NewDto(secondRuleId));
            createdInstanceIds.Add(second.Id);

            second.StatusId.Should().Be(0);
        }

        [Fact]
        public async Task TwoRequestsAtOnceOnTwoRulesOfOneModelAdmitOneAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleIds = new[]
            {
                await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId),
                await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId)
            };

            var outcomes = await Task.WhenAll(ruleIds.Select(async ruleId =>
            {
                await using var own = fx.GetDbContext();

                try
                {
                    var saved = await (await BuildServiceAsync(own, fx.Seed.UserWithPermission))
                        .InsertAsync(NewDto(ruleId));

                    return saved.Id;
                }
                catch (ConflictException)
                {
                    return 0;
                }
            }));

            createdInstanceIds.AddRange(outcomes.Where(id => id != 0));
            outcomes.Count(id => id != 0).Should().Be(1);
        }

        [Theory]
        [InlineData("rule", "RuleInactive")]
        [InlineData("model", "ModelInactive")]
        [InlineData("deleted model", "ModelInactive")]
        public async Task ARunIsRefusedWhenTheRuleOrItsModelIsNotInUseAsync(string what, string code)
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);

            switch (what)
            {
                case "rule":
                    await dbContext.EntityAnalysisModelReprocessingRule.Where(w => w.Id == ruleId)
                        .Set(s => s.Active, (byte)0).UpdateAsync();
                    break;
                case "model":
                    await dbContext.EntityAnalysisModel.Where(w => w.Id == modelId)
                        .Set(s => s.Active, (byte)0).UpdateAsync();
                    break;
                default:
                    await dbContext.EntityAnalysisModel.Where(w => w.Id == modelId)
                        .Set(s => s.Deleted, (byte)1).UpdateAsync();
                    break;
            }

            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() => service.InsertAsync(NewDto(ruleId)));

            ex.Result.Errors.Select(e => e.ErrorCode).Should().Contain(code);
            (await dbContext.EntityAnalysisModelReprocessingRuleInstance
                .CountAsync(w => w.EntityAnalysisModelReprocessingRuleId == ruleId)).Should().Be(0);
        }

        [Fact]
        public async Task TheRunsOfARuleAreNewestFirstAndAtMostTwoHundredAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);

            for (var i = 0; i < 205; i++)
            {
                createdInstanceIds.Add(await dbContext.InsertWithInt32IdentityAsync(
                    new Data.Poco.EntityAnalysisModelReprocessingRuleInstance
                    {
                        EntityAnalysisModelReprocessingRuleId = ruleId, StatusId = 4, CreatedDate = DateTime.UtcNow,
                        CreatedUser = fx.Seed.UserWithPermission, Deleted = 0, Version = 1
                    }));
            }

            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var rows = await service.GetByEntityAnalysisModelReprocessingIdAsync(ruleId);

            rows.Should().HaveCount(200);
            rows.Select(r => r.Id).Should().BeInDescendingOrder().And.StartWith(createdInstanceIds[^1]);
        }

        [Fact]
        public async Task ListsNeverContainSoftDeletedRowsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(ruleId));
            createdInstanceIds.Add(saved.Id);
            await service.DeleteAsync(saved.Id);

            (await service.GetAsync()).Should().NotContain(d => d.Id == saved.Id);
            (await service.ListAsync(200)).Items.Should().NotContain(d => d.Id == saved.Id);
        }

        [Fact]
        public async Task AGetThatWaitsAnswersWhenReprocessingEndsAndOtherwiseReturnsTheInstanceAsItStandsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var ruleId = await CreateParentReprocessingRuleAsync(dbContext, fx.Seed.UserWithPermission, modelId);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var woken = JobWakeSignal.WaitAsync(JobWakeNames.Reprocessing, TimeSpan.FromSeconds(30),
                CancellationToken.None);

            var saved = await service.InsertAsync(NewDto(ruleId));
            createdInstanceIds.Add(saved.Id);

            (await woken).Should().BeTrue();

            (await service.GetByIdAsync(saved.Id, 1))!.StatusId.Should().Be(0);

            var finishing = Task.Run(async () =>
            {
                await Task.Delay(300);

                await using var worker = fx.GetDbContext();

                await worker.EntityAnalysisModelReprocessingRuleInstance.Where(w => w.Id == saved.Id)
                    .Set(s => s.StatusId, (byte?)4).UpdateAsync();
            });

            (await service.GetByIdAsync(saved.Id, 30))!.StatusId.Should().Be(4);

            await finishing;
        }
    }
}