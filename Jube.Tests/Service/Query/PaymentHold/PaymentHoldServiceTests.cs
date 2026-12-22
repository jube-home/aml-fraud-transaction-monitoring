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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Query;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Hold;
using Jube.Dto.Options;
using Jube.Dto.Query.PaymentHold;
using Jube.Service.EntityApproval;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Service.Exceptions.Query.CaseHold;
using Jube.Service.Query.PaymentHold;
using Jube.Service.Reactivity;
using Jube.Service.Security;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Service.Query.CaseHold.Models;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;
using DtoValidationException = Jube.Service.Exceptions.Query.PaymentHold.DtoValidationException;
using ForbiddenException = Jube.Service.Exceptions.Query.PaymentHold.ForbiddenException;
using NotAuthenticatedException = Jube.Service.Exceptions.Query.PaymentHold.NotAuthenticatedException;
using NotFoundException = Jube.Service.Exceptions.Query.PaymentHold.NotFoundException;
using RequestConflictException = Jube.Service.Exceptions.Query.PaymentHold.RequestConflictException;

namespace Jube.Test.Service.Query.PaymentHold
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PaymentHoldServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<Guid> entryGuids = [];
        private readonly List<int> hookIds = [];
        private readonly List<int> modelIds = [];

        private string maker = string.Empty;
        private string checker = string.Empty;
        private string both = string.Empty;
        private string viewer = string.Empty;
        private string otherTenant = string.Empty;
        private string landlord = string.Empty;

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var tenantA = await TenantOfAsync(dbContext, fx.Seed.UserWithPermission);
            var tenantB = await TenantOfAsync(dbContext, fx.Seed.UserTenantB);
            var landlordTenant = await TenantOfAsync(dbContext, fx.Seed.LandlordUser);

            maker = await UserAsync(dbContext, tenantA, PaymentHoldService.RequestPermission);
            checker = await UserAsync(dbContext, tenantA, EntityApprovalService.AllowApprovalPermission);
            both = await UserAsync(dbContext, tenantA, PaymentHoldService.RequestPermission,
                EntityApprovalService.AllowApprovalPermission);
            viewer = await UserAsync(dbContext, tenantA, EntityApprovalService.ViewPendingApprovalsPermission);
            otherTenant = await UserAsync(dbContext, tenantB, PaymentHoldService.RequestPermission,
                EntityApprovalService.AllowApprovalPermission);
            landlord = await UserAsync(dbContext, landlordTenant, PaymentHoldService.RequestPermission,
                EntityApprovalService.AllowApprovalPermission);
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var requestIds = await dbContext.EntityAnalysisModelHoldDecision
                .Where(w => entryGuids.Contains(w.EntityAnalysisModelInstanceEntryGuid))
                .Select(s => s.Id).ToListAsync();

            await dbContext.EntityApproval.Where(w =>
                    w.EntityApprovalKindId == (int)EntityApprovalKind.EntityAnalysisModelHoldDecision &&
                    w.EntityId != null && requestIds.Contains(w.EntityId.Value))
                .DeleteAsync();
            await dbContext.GetTable<Data.Poco.EntityAnalysisModelHoldDecisionVersion>()
                .Where(w => requestIds.Contains(w.EntityAnalysisModelHoldDecisionId.GetValueOrDefault())).DeleteAsync();
            await dbContext.EntityAnalysisModelHoldDecision.Where(w => requestIds.Contains(w.Id)).DeleteAsync();

            await dbContext.GetTable<Data.Poco.CaseWorkflowDispatch>()
                .Where(w => w.SourceKindId == (byte)CaseDispatchSourceKind.ReleaseHook &&
                            hookIds.Contains(w.SourceId.GetValueOrDefault()))
                .DeleteAsync();

            await ArchiveKeySeed.CleanupAsync(dbContext, modelIds, archiveGuids: entryGuids);
            var archiveIds = await dbContext.Archive
                .Where(a => entryGuids.Contains(a.EntityAnalysisModelInstanceEntryGuid))
                .Select(a => a.Id).ToListAsync();
            await dbContext.ArchiveVersion.Where(v => archiveIds.Contains(v.ArchiveId)).DeleteAsync();
            await dbContext.Archive.Where(a => entryGuids.Contains(a.EntityAnalysisModelInstanceEntryGuid))
                .DeleteAsync();

            await dbContext.EntityAnalysisModelReleaseHookVersion
                .Where(w => w.EntityAnalysisModelReleaseHookId != null &&
                            hookIds.Contains(w.EntityAnalysisModelReleaseHookId.Value))
                .DeleteAsync();
            await dbContext.EntityAnalysisModelReleaseHook.Where(w => hookIds.Contains(w.Id)).DeleteAsync();
            await dbContext.GetTable<Data.Poco.EntityAnalysisModelVersion>()
                .Where(w => modelIds.Contains(w.EntityAnalysisModelId)).DeleteAsync();
            await dbContext.EntityAnalysisModel.Where(w => modelIds.Contains(w.Id)).DeleteAsync();
        }

        private static Task<int> TenantOfAsync(DbContext dbContext, string userName)
        {
            return dbContext.UserInTenant.Where(w => w.User == userName).Select(s => s.TenantRegistryId).FirstAsync();
        }

        private static async Task<string> UserAsync(DbContext dbContext, int tenantRegistryId, params int[] specs)
        {
            var suffix = Guid.NewGuid().ToString("N")[..12];
            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.RoleRegistry
            {
                Guid = roleGuid, Name = $"{DatabaseFixture.Prefix}HoldRole{suffix}", Active = 1, Locked = 0,
                Deleted = 0, TenantRegistryId = tenantRegistryId, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            foreach (var spec in specs)
            {
                await dbContext.InsertAsync(new Data.Poco.RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(), PermissionSpecificationId = spec, RoleRegistryId = roleId, Active = 1,
                    Locked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            var user = $"{DatabaseFixture.Prefix}HoldUser{suffix}";

            await dbContext.InsertAsync(new Data.Poco.UserRegistry
            {
                Guid = Guid.NewGuid(), RoleRegistryGuid = roleGuid, Name = user, Email = $"{user}@example.invalid",
                Password = "not-used-by-permission-checks", Active = 1, PasswordLocked = 0, Deleted = 0, Version = 1,
                CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });
            await dbContext.InsertAsync(new Data.Poco.UserInTenant
                { User = user, TenantRegistryId = tenantRegistryId });

            return user;
        }

        private static Task<PaymentHoldService> ServiceAsync(DbContext dbContext, string? userName)
        {
            return PaymentHoldService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), LoopbackAllowed.Environment, TestLog.NoOp);
        }

        private static ResponseHold Held(ResponseHoldState state = ResponseHoldState.Held, DateTime? due = null)
        {
            return new ResponseHold
            {
                StateId = (int)state, RangeId = 3, RangeName = "Review hold", RangeMinimum = 10, RangeMaximum = 19,
                Elevation = 12, StampedDate = DateTime.UtcNow.AddMinutes(-5), DueDate = due, Legs = []
            };
        }

        private async Task<int> ModelAsync(DbContext dbContext, string owner)
        {
            var model = await new EntityAnalysisModelRepository(dbContext, owner).InsertAsync(
                new Data.Poco.EntityAnalysisModel
                {
                    Name = $"{DatabaseFixture.Prefix}Hold{Guid.NewGuid():N}"[..40], Guid = Guid.NewGuid(), Active = 1,
                    Locked = 0, Deleted = 0
                });
            modelIds.Add(model.Id);

            return model.Id;
        }

        private async Task<Guid> HoldAsync(DbContext dbContext, int modelId, ResponseHold? hold,
            string paymentId = "P-1")
        {
            var entryGuid = Guid.NewGuid();
            var json = new JObject
            {
                ["payload"] = new JObject { ["PaymentId"] = paymentId, ["SourceSystem"] = "Faster" }
            }.ToString(Formatting.None);

            if (hold != null)
            {
                json = ResponseHoldJson.Write(json, hold);
            }

            entryGuids.Add(entryGuid);

            await dbContext.InsertAsync(new Data.Poco.Archive
            {
                Json = json, EntityAnalysisModelInstanceEntryGuid = entryGuid, EntryKeyValue = paymentId,
                EntityAnalysisModelId = modelId, ResponseElevation = 12, ActivationRuleCount = 1,
                CreatedDate = DateTime.UtcNow, ReferenceDate = DateTime.UtcNow, Version = 1
            });

            return entryGuid;
        }

        private async Task HookAsync(DbContext dbContext, int modelId, string releaseUrl, string? refuseUrl = null)
        {
            var tenantRegistryId = await dbContext.EntityAnalysisModel.Where(w => w.Id == modelId)
                .Select(s => s.TenantRegistryId).FirstAsync();

            var id = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.EntityAnalysisModelReleaseHook
            {
                Guid = Guid.NewGuid(), EntityAnalysisModelId = modelId, Name = "Faster payments", Active = 1,
                Locked = 0, ReleaseUrl = releaseUrl, RefuseUrl = refuseUrl, HttpEndpointTypeId = 1, Deleted = 0,
                Version = 1, CreatedUser = "test", CreatedDate = DateTime.UtcNow
            });
            hookIds.Add(id);

            await dbContext.InsertAsync(new Data.Poco.EntityApproval
            {
                TenantRegistryId = tenantRegistryId,
                EntityApprovalKindId = (int)EntityApprovalKind.EntityAnalysisModelReleaseHook,
                EntityId = id, EntityVersion = 1, StateId = (int)EntityApprovalState.Approved,
                CreatedUser = "checker", CreatedDate = DateTime.UtcNow, Guid = Guid.NewGuid()
            });
        }

        private static PaymentHoldRequestCreateDto Create(int modelId, Guid entry,
            HoldDecisionAction action = HoldDecisionAction.Release, string? reason = "Verified with the customer")
        {
            return new PaymentHoldRequestCreateDto
            {
                EntityAnalysisModelId = modelId, EntityAnalysisModelInstanceEntryGuid = entry,
                ActionId = (int)action, Reason = reason
            };
        }

        private static PaymentHoldRequestActionDto Act(PaymentHoldResultDto result, string? note = null)
        {
            return new PaymentHoldRequestActionDto { Id = result.Id, Version = result.Version, Note = note };
        }

        private async Task<ResponseHold> StoredHoldAsync(Guid entry)
        {
            await using var dbContext = fx.GetDbContext();
            var json = await dbContext.Archive.Where(a => a.EntityAnalysisModelInstanceEntryGuid == entry)
                .Select(a => a.Json).SingleAsync();

            return ResponseHoldJson.Read(json)!;
        }

        private async Task<PaymentHoldResultDto> RequestAsync(string user, int modelId, Guid entry,
            HoldDecisionAction action = HoldDecisionAction.Release)
        {
            await using var dbContext = fx.GetDbContext();

            return await (await ServiceAsync(dbContext, user)).RequestAsync(Create(modelId, entry, action));
        }

        private async Task<PaymentHoldDto> ListedAsync(string user, int modelId, Guid entry)
        {
            await using var dbContext = fx.GetDbContext();
            var page = await (await ServiceAsync(dbContext, user)).ListAsync(modelId);

            return page.Rows.Single(r => r.EntityAnalysisModelInstanceEntryGuid == entry);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task CreateWithNullOrBlankUserNameThrowsNotAuthenticatedAsync(string? userName)
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() => ServiceAsync(dbContext, userName));
        }

        [Fact]
        public async Task CreateWithAUserWithoutATenantThrowsNotAuthenticatedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                ServiceAsync(dbContext, fx.Seed.UserNoTenant));
        }

        [Fact]
        public async Task ListIsOldestFirstFiltersByStateAndLeavesOutTransactionsWithoutAHoldAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await ModelAsync(dbContext, maker);
            await HookAsync(dbContext, modelId, "http://127.0.0.1:1/release");
            var overdue = await HoldAsync(dbContext, modelId,
                Held(due: DateTime.UtcNow.AddHours(-1)), "P-overdue");
            var current = await HoldAsync(dbContext, modelId, Held(due: DateTime.UtcNow.AddHours(4)), "P-current");
            var declined = await HoldAsync(dbContext, modelId, Held(ResponseHoldState.Declined), "P-declined");
            await HoldAsync(dbContext, modelId, null, "P-none");

            var service = await ServiceAsync(dbContext, maker);
            var all = await service.ListAsync(modelId);

            all.Rows.Select(r => r.EntityAnalysisModelInstanceEntryGuid).Should()
                .Equal(overdue, current, declined);
            all.NextCursor.Should().BeNull();
            all.CanRequest.Should().BeTrue();
            all.Rows.Single(r => r.EntityAnalysisModelInstanceEntryGuid == current).ReleaseHookName.Should()
                .Be("Faster payments");
            all.Rows.Single(r => r.EntityAnalysisModelInstanceEntryGuid == declined).ReleaseHookName.Should()
                .BeNull();

            var onlyDeclined = await service.ListAsync(modelId, (int)ResponseHoldState.Declined);
            onlyDeclined.Rows.Should().ContainSingle().Which.EntryKeyValue.Should().Be("P-declined");

            var reader = await (await ServiceAsync(dbContext, viewer)).ListAsync(modelId);
            reader.Rows.Should().HaveCount(3);
            reader.CanRequest.Should().BeFalse();
        }

        [Fact]
        public async Task ListFiltersByKeyDueRequestAndRangeAndPagesFromTheOldestAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await ModelAsync(dbContext, maker);
            await HookAsync(dbContext, modelId, "http://127.0.0.1:1/release");
            var overdue = await HoldAsync(dbContext, modelId,
                Held(due: DateTime.UtcNow.AddHours(-1)), "F-overdue");
            var requested = await HoldAsync(dbContext, modelId,
                Held(due: DateTime.UtcNow.AddHours(4)), "F-requested");
            var others = new List<Guid>();

            for (var index = 0; index < 50; index++)
            {
                others.Add(await HoldAsync(dbContext, modelId, Held(), $"F-{index}"));
            }

            await RequestAsync(maker, modelId, requested);
            var service = await ServiceAsync(dbContext, maker);

            (await service.ListAsync(modelId, entryKeyValue: "F-requested")).Rows.Should().ContainSingle();
            (await service.ListAsync(modelId, dueId: (int)HoldDueFilter.Overdue)).Rows
                .Select(r => r.EntityAnalysisModelInstanceEntryGuid).Should().Equal(overdue);
            (await service.ListAsync(modelId, requestFilterId: (int)HoldRequestFilter.Requested)).Rows
                .Select(r => r.EntityAnalysisModelInstanceEntryGuid).Should().Equal(requested);
            (await service.ListAsync(modelId, requestFilterId: (int)HoldRequestFilter.NotRequested,
                limit: 250)).Rows.Should().HaveCount(51);
            (await service.ListAsync(modelId, requestFilterId: (int)HoldRequestFilter.AwaitingMyApproval)).Rows
                .Should().BeEmpty();

            await using var second = fx.GetDbContext();
            (await (await ServiceAsync(second, checker)).ListAsync(modelId,
                    requestFilterId: (int)HoldRequestFilter.AwaitingMyApproval)).Rows
                .Select(r => r.EntityAnalysisModelInstanceEntryGuid).Should().Equal(requested);

            (await service.ListAsync(modelId, rangeId: 3, limit: 250)).Rows.Should().HaveCount(52);
            (await service.ListAsync(modelId, rangeId: 999)).Rows.Should().BeEmpty();

            var first = await service.ListAsync(modelId, limit: 50);
            first.Rows.Should().HaveCount(50);
            first.Rows[0].EntityAnalysisModelInstanceEntryGuid.Should().Be(overdue);
            var next = await service.ListAsync(modelId, limit: 50, cursor: first.NextCursor);
            next.Rows.Select(r => r.EntityAnalysisModelInstanceEntryGuid).Should().Equal(others.TakeLast(2));
            next.NextCursor.Should().BeNull();
        }

        [Theory]
        [InlineData(9, null, null, null)]
        [InlineData(null, 9, null, null)]
        [InlineData(null, null, 9, null)]
        [InlineData(null, null, null, 1000)]
        public async Task ListWithAFilterThatIsNotOfferedIsInvalidAsync(int? stateId, int? dueId,
            int? requestFilterId, int? limit)
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await ModelAsync(dbContext, maker);
            var service = await ServiceAsync(dbContext, maker);

            await Assert.ThrowsAsync<DtoValidationException>(() => service.ListAsync(modelId, stateId,
                dueId: dueId, requestFilterId: requestFilterId, limit: limit));
        }

        [Fact]
        public async Task ListWithoutAPermissionOrForAModelOfAnotherTenantIsRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await ModelAsync(dbContext, maker);
            await HoldAsync(dbContext, modelId, Held());

            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await ServiceAsync(dbContext, fx.Seed.UserWithoutPermission)).ListAsync(modelId));
            await Assert.ThrowsAsync<NotFoundException>(async () =>
                await (await ServiceAsync(dbContext, otherTenant)).ListAsync(modelId));
        }

        [Fact]
        public async Task ARequestIsStoredForApprovalAndNothingIsCalledOrMovedAsync()
        {
            using var receiver = new Receiver();
            await using var dbContext = fx.GetDbContext();
            var modelId = await ModelAsync(dbContext, maker);
            await HookAsync(dbContext, modelId, receiver.BaseUrl + "/release");
            var entry = await HoldAsync(dbContext, modelId, Held());

            var result = await RequestAsync(maker, modelId, entry);

            result.StatusId.Should().Be((int)HoldDecisionRequestStatus.AwaitingApproval);
            result.Version.Should().Be(1);
            receiver.Calls().Should().BeEmpty();
            (await StoredHoldAsync(entry)).StateId.Should().Be((int)ResponseHoldState.Held);

            var mine = (await ListedAsync(maker, modelId, entry)).Request!;
            mine.Maker.Should().Be(maker);
            mine.CanApprove.Should().BeFalse();
            mine.CanRetract.Should().BeTrue();

            var theirs = (await ListedAsync(checker, modelId, entry)).Request!;
            theirs.CanApprove.Should().BeTrue();
            theirs.CanRetract.Should().BeFalse();
            theirs.ApprovalsRequired.Should().Be(1);
        }

        [Fact]
        public async Task ARequestIsRefusedWithoutThePermissionAReasonAHeldPaymentOrAHandlingHookAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await ModelAsync(dbContext, maker);
            var entry = await HoldAsync(dbContext, modelId, Held());
            var declined = await HoldAsync(dbContext, modelId, Held(ResponseHoldState.Declined), "P-declined");
            var plain = await HoldAsync(dbContext, modelId, null, "P-none");
            var service = await ServiceAsync(dbContext, maker);

            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await ServiceAsync(dbContext, checker)).RequestAsync(Create(modelId, entry)));
            await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.RequestAsync(Create(modelId, entry, reason: " ")));
            await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.RequestAsync(Create(modelId, entry, (HoldDecisionAction)9)));
            await Assert.ThrowsAsync<NotFoundException>(async () =>
                await (await ServiceAsync(dbContext, otherTenant)).RequestAsync(Create(modelId, entry)));
            await Assert.ThrowsAsync<NotFoundException>(() => service.RequestAsync(Create(modelId, Guid.NewGuid())));
            await Assert.ThrowsAsync<NotFoundException>(() => service.RequestAsync(Create(modelId, plain)));
            await Assert.ThrowsAsync<HoldStateException>(() => service.RequestAsync(Create(modelId, declined)));
            await Assert.ThrowsAsync<NoReleaseHookException>(() => service.RequestAsync(Create(modelId, entry)));

            var refusal = await service.RequestAsync(Create(modelId, entry, HoldDecisionAction.Refuse));

            refusal.StatusId.Should().Be((int)HoldDecisionRequestStatus.AwaitingApproval);
            await Assert.ThrowsAsync<RequestConflictException>(() =>
                service.RequestAsync(Create(modelId, entry, HoldDecisionAction.Refuse)));
        }

        [Fact]
        public async Task TheMakerCannotApproveTheirOwnRequestButASecondUserCanAndTheHookIsCalledOnceAsync()
        {
            using var receiver = new Receiver();
            await using var dbContext = fx.GetDbContext();
            var modelId = await ModelAsync(dbContext, both);
            await HookAsync(dbContext, modelId, receiver.BaseUrl + "/release");
            var entry = await HoldAsync(dbContext, modelId, Held());
            var request = await RequestAsync(both, modelId, entry);

            await Assert.ThrowsAsync<ApprovalRefusedException>(async () =>
                await (await ServiceAsync(dbContext, both)).ApproveAsync(Act(request)));
            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await ServiceAsync(dbContext, maker)).ApproveAsync(Act(request)));
            await Assert.ThrowsAsync<NotFoundException>(async () =>
                await (await ServiceAsync(dbContext, otherTenant)).ApproveAsync(Act(request)));
            receiver.Calls().Should().BeEmpty();

            var result = await (await ServiceAsync(dbContext, checker)).ApproveAsync(Act(request, "Agreed"));

            result.StatusId.Should().Be((int)HoldDecisionRequestStatus.Applied);
            result.HttpStatus.Should().Be(200);
            result.ReleaseHookName.Should().Be("Faster payments");
            receiver.Calls().Should().ContainSingle().Which.Body.Should().Contain(entry.ToString());

            var hold = await StoredHoldAsync(entry);
            hold.StateId.Should().Be((int)ResponseHoldState.Released);
            hold.Decision!.Actor.Should().Be(both);
            hold.Decision.RequestId.Should().Be(request.Id);
            hold.Decision.OriginId.Should().Be((int)HoldDecisionOrigin.Model);
            hold.Decision.Approvers.Should().Equal(checker);
            hold.Decision.CaseId.Should().BeNull();
            hold.Legs.Should().ContainSingle().Which.KindId.Should().Be((int)ResponseHoldLegKind.ReleaseHook);

            (await dbContext.GetTable<Data.Poco.CaseWorkflowDispatch>()
                    .CountAsync(w => w.SourceKindId == (byte)CaseDispatchSourceKind.ReleaseHook &&
                                     w.SourceId == hookIds[0]))
                .Should().Be(1);
            (await ListedAsync(checker, modelId, entry)).Request!.StatusId.Should()
                .Be((int)HoldDecisionRequestStatus.Applied);

            await Assert.ThrowsAsync<RequestConflictException>(async () =>
                await (await ServiceAsync(dbContext, both)).RetractAsync(Act(request)));
            await Assert.ThrowsAsync<ApprovalRefusedException>(async () =>
                await (await ServiceAsync(dbContext, checker)).ApproveAsync(Act(request)));
            receiver.Calls().Should().HaveCount(1);
        }

        [Fact]
        public async Task ALandlordMayApproveTheirOwnRequestAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await ModelAsync(dbContext, landlord);
            var entry = await HoldAsync(dbContext, modelId, Held());
            var request = await RequestAsync(landlord, modelId, entry, HoldDecisionAction.Refuse);

            var result = await (await ServiceAsync(dbContext, landlord)).ApproveAsync(Act(request));

            result.StatusId.Should().Be((int)HoldDecisionRequestStatus.Applied);
            result.HttpStatus.Should().BeNull();
            (await StoredHoldAsync(entry)).StateId.Should().Be((int)ResponseHoldState.Refused);
        }

        [Fact]
        public async Task AFailedHookLeavesThePaymentHeldAndTheApprovedRequestCanBeAppliedAgainAsync()
        {
            using var failing = new Receiver(503);
            using var working = new Receiver();
            await using var dbContext = fx.GetDbContext();
            var modelId = await ModelAsync(dbContext, maker);
            await HookAsync(dbContext, modelId, failing.BaseUrl + "/release");
            var entry = await HoldAsync(dbContext, modelId, Held());
            var request = await RequestAsync(maker, modelId, entry);

            await Assert.ThrowsAsync<RequestConflictException>(async () =>
                await (await ServiceAsync(dbContext, maker)).ApplyAsync(Act(request)));

            var failure = await Assert.ThrowsAsync<HoldHookException>(async () =>
                await (await ServiceAsync(dbContext, checker)).ApproveAsync(Act(request)));

            failure.Should().NotBeNull();
            (await StoredHoldAsync(entry)).StateId.Should().Be((int)ResponseHoldState.Held);
            var listed = (await ListedAsync(maker, modelId, entry)).Request!;
            listed.StatusId.Should().Be((int)HoldDecisionRequestStatus.ApprovedNotApplied);
            listed.CanApply.Should().BeTrue();

            await Assert.ThrowsAsync<RequestConflictException>(async () =>
                await (await ServiceAsync(dbContext, maker)).ApplyAsync(new PaymentHoldRequestActionDto
                    { Id = request.Id, Version = request.Version + 1 }));
            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await ServiceAsync(dbContext, viewer)).ApplyAsync(Act(request)));

            await dbContext.EntityAnalysisModelReleaseHook.Where(w => w.Id == hookIds[0])
                .Set(s => s.ReleaseUrl, working.BaseUrl + "/release").UpdateAsync();

            var applied = await (await ServiceAsync(dbContext, maker)).ApplyAsync(Act(request));

            applied.StatusId.Should().Be((int)HoldDecisionRequestStatus.Applied);
            working.Calls().Should().ContainSingle();
            failing.Calls().Should().ContainSingle();
            var hold = await StoredHoldAsync(entry);
            hold.StateId.Should().Be((int)ResponseHoldState.Released);
            hold.Legs.Should().HaveCount(2);
        }

        [Fact]
        public async Task TwoApplicationsAtOnceCallTheHookExactlyOnceAsync()
        {
            using var failing = new Receiver(503);
            using var working = new Receiver();
            await using var dbContext = fx.GetDbContext();
            var modelId = await ModelAsync(dbContext, maker);
            await HookAsync(dbContext, modelId, failing.BaseUrl + "/release");
            var entry = await HoldAsync(dbContext, modelId, Held());
            var request = await RequestAsync(maker, modelId, entry);
            await Assert.ThrowsAsync<HoldHookException>(async () =>
                await (await ServiceAsync(dbContext, checker)).ApproveAsync(Act(request)));
            await dbContext.EntityAnalysisModelReleaseHook.Where(w => w.Id == hookIds[0])
                .Set(s => s.ReleaseUrl, working.BaseUrl + "/release").UpdateAsync();

            var attempts = await Task.WhenAll(Enumerable.Range(0, 2).Select(async _ =>
            {
                await using var own = fx.GetDbContext();

                try
                {
                    await (await ServiceAsync(own, checker)).ApplyAsync(Act(request));

                    return true;
                }
                catch (HoldStateException)
                {
                    return false;
                }
            }));

            attempts.Count(a => a).Should().Be(1);
            working.Calls().Should().ContainSingle();
        }

        [Fact]
        public async Task ARejectedRequestCallsNothingAndOnlyItsMakerCanResubmitItForAFreshApprovalAsync()
        {
            using var receiver = new Receiver();
            await using var dbContext = fx.GetDbContext();
            var modelId = await ModelAsync(dbContext, maker);
            await HookAsync(dbContext, modelId, receiver.BaseUrl + "/release");
            var entry = await HoldAsync(dbContext, modelId, Held());
            var request = await RequestAsync(maker, modelId, entry);

            await Assert.ThrowsAsync<RequestConflictException>(async () =>
                await (await ServiceAsync(dbContext, maker)).ResubmitAsync(Act(request)));

            var rejected = await (await ServiceAsync(dbContext, checker)).RejectAsync(Act(request, "Not enough"));

            rejected.StatusId.Should().Be((int)HoldDecisionRequestStatus.Rejected);
            var listed = (await ListedAsync(maker, modelId, entry)).Request!;
            listed.StatusId.Should().Be((int)HoldDecisionRequestStatus.Rejected);
            listed.Note.Should().Be("Not enough");
            listed.CanResubmit.Should().BeTrue();

            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await ServiceAsync(dbContext, both)).ResubmitAsync(Act(request)));

            var again = await (await ServiceAsync(dbContext, maker)).ResubmitAsync(Act(request, "More detail"));

            again.Id.Should().Be(request.Id);
            again.Version.Should().Be(request.Version + 1);
            again.StatusId.Should().Be((int)HoldDecisionRequestStatus.AwaitingApproval);
            receiver.Calls().Should().BeEmpty();

            await Assert.ThrowsAnyAsync<Exception>(async () =>
                await (await ServiceAsync(dbContext, checker)).ApproveAsync(Act(request)));
            receiver.Calls().Should().BeEmpty();

            var applied = await (await ServiceAsync(dbContext, checker)).ApproveAsync(Act(again));

            applied.StatusId.Should().Be((int)HoldDecisionRequestStatus.Applied);
            receiver.Calls().Should().ContainSingle();
        }

        [Fact]
        public async Task OnlyTheMakerRetractsARequestAndThePaymentCanThenBeRequestedAgainAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await ModelAsync(dbContext, maker);
            var entry = await HoldAsync(dbContext, modelId, Held());
            var request = await RequestAsync(maker, modelId, entry, HoldDecisionAction.Refuse);

            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await ServiceAsync(dbContext, both)).RetractAsync(Act(request)));

            await (await ServiceAsync(dbContext, maker)).RetractAsync(Act(request));

            (await ListedAsync(maker, modelId, entry)).Request.Should().BeNull();
            await Assert.ThrowsAsync<NotFoundException>(async () =>
                await (await ServiceAsync(dbContext, checker)).ApproveAsync(Act(request)));

            var second = await RequestAsync(maker, modelId, entry, HoldDecisionAction.Refuse);

            second.Id.Should().NotBe(request.Id);
            (await StoredHoldAsync(entry)).StateId.Should().Be((int)ResponseHoldState.Held);
        }

        [Fact]
        public async Task ARequestOvertakenByAnotherDecisionCallsNothingAsync()
        {
            using var receiver = new Receiver();
            await using var dbContext = fx.GetDbContext();
            var modelId = await ModelAsync(dbContext, maker);
            await HookAsync(dbContext, modelId, receiver.BaseUrl + "/release");
            var entry = await HoldAsync(dbContext, modelId, Held());
            var request = await RequestAsync(maker, modelId, entry);

            await new ArchiveRepository(dbContext).UpdateHoldAsync(entry, hold =>
            {
                hold.StateId = (int)ResponseHoldState.Refused;

                return Task.FromResult(hold);
            }, CancellationToken.None);

            var result = await (await ServiceAsync(dbContext, checker)).ApproveAsync(Act(request));

            result.StatusId.Should().Be((int)HoldDecisionRequestStatus.Overtaken);
            await Assert.ThrowsAsync<HoldStateException>(async () =>
                await (await ServiceAsync(dbContext, checker)).ApplyAsync(Act(request)));
            receiver.Calls().Should().BeEmpty();
            (await StoredHoldAsync(entry)).StateId.Should().Be((int)ResponseHoldState.Refused);
        }

        [Fact]
        public async Task TheGeneralApprovalServiceCannotDecideAHoldRequestAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await ModelAsync(dbContext, maker);
            var entry = await HoldAsync(dbContext, modelId, Held());
            var request = await RequestAsync(maker, modelId, entry, HoldDecisionAction.Refuse);
            var tenant = await TenantOfAsync(dbContext, checker);
            var approvals = new EntityApprovalService(dbContext, checker, tenant,
                await PermissionValidation.CreateAsync(dbContext, checker, TestLog.NoOp), TestLog.NoOp,
                ApprovalRequirements.Defaults,
                new NullServiceChangeBus());

            await Assert.ThrowsAsync<ApprovalRefusedException>(() => approvals.ApproveAsync(
                EntityApprovalKind.EntityAnalysisModelHoldDecision, request.Id, request.Version));
            await Assert.ThrowsAsync<ApprovalRefusedException>(() => approvals.RejectAsync(
                EntityApprovalKind.EntityAnalysisModelHoldDecision, request.Id, request.Version));
            (await StoredHoldAsync(entry)).StateId.Should().Be((int)ResponseHoldState.Held);
        }
    }
}