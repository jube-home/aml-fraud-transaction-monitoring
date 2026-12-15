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

using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseDecisionRequest;
using Jube.Service.Exceptions.Repository.CaseDecisionRequest;
using Jube.Service.Reactivity;
using Jube.Service.Repository.CaseDecisionRequest;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseDecisionRequestTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> caseIds = [];
        private readonly List<DbContext> opened = [];
        private readonly List<int> roleIds = [];
        private readonly List<int> statusIds = [];
        private readonly List<int> tenantIds = [];
        private readonly List<string> users = [];
        private readonly List<int> workflowIds = [];
        private readonly List<int> modelIds = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            foreach (var context in opened)
            {
                await context.DisposeAsync();
            }

            await using var dbContext = fx.GetDbContext();

            await dbContext.CaseDecisionRequest.Where(w => caseIds.Contains(w.CaseId)).DeleteAsync();
            await dbContext.Case.Where(w => caseIds.Contains(w.Id)).DeleteAsync();

            var statusGuids = await dbContext.CaseWorkflowStatus.Where(w => statusIds.Contains(w.Id))
                .Select(s => s.Guid).ToListAsync();
            var workflowGuids = await dbContext.CaseWorkflow.Where(w => workflowIds.Contains(w.Id))
                .Select(s => s.Guid).ToListAsync();

            await dbContext.CaseWorkflowStatusRole.Where(w => statusGuids.Contains(w.CaseWorkflowStatusGuid))
                .DeleteAsync();
            await dbContext.CaseWorkflowRole.Where(w => workflowGuids.Contains(w.CaseWorkflowGuid)).DeleteAsync();
            await dbContext.CaseWorkflowStatus.Where(w => statusIds.Contains(w.Id)).DeleteAsync();
            await dbContext.CaseWorkflow.Where(w => workflowIds.Contains(w.Id)).DeleteAsync();
            await dbContext.EntityAnalysisModel.Where(w => modelIds.Contains(w.Id)).DeleteAsync();
            await dbContext.UserInTenant.Where(w => users.Contains(w.User)).DeleteAsync();
            await dbContext.UserRegistry.Where(w => users.Contains(w.Name)).DeleteAsync();
            await dbContext.RoleRegistryPermission.Where(w => roleIds.Contains(w.RoleRegistryId!.Value)).DeleteAsync();
            await dbContext.RoleRegistry.Where(w => roleIds.Contains(w.Id)).DeleteAsync();
            await dbContext.TenantRegistry.Where(w => tenantIds.Contains(w.Id)).DeleteAsync();
        }

        [Fact]
        public async Task ARequestIsStoredPendingWithItsPayloadAndAFingerprintOfTheCaseAsync()
        {
            var world = await SeedAsync();
            var service = await ServiceAsync(world.Requester);

            var created = await service.CreatePendingAsync(Create(world, CaseDecisionKind.Close,
                "{\"closeReason\":\"confirmed\",\"note\":\"done\"}"));

            created.State.Should().Be((int)CaseDecisionState.Pending);
            created.Requester.Should().Be(world.Requester);
            created.Kind.Should().Be((int)CaseDecisionKind.Close);

            await using var dbContext = fx.GetDbContext();

            var row = await dbContext.CaseDecisionRequest.FirstAsync(w => w.Id == created.Id);

            row.FingerprintJson.Should().Contain("status");
            row.PayloadJson.Should().Contain("confirmed");

            var found = await dbContext.QueryToListAsync<long>(
                "select \"Id\" from \"CaseDecisionRequest\" where \"PayloadJson\" @> '{\"closeReason\":\"confirmed\"}'::jsonb "
                + $"and \"CaseId\" = {world.CaseId}");

            found.Should().Equal(created.Id);
        }

        [Fact]
        public async Task OnlyOneRequestOfAKindCanBePendingOnACaseButOtherKindsAreIndependentAsync()
        {
            var world = await SeedAsync();
            var service = await ServiceAsync(world.Requester);

            var first = await service.CreatePendingAsync(Create(world, CaseDecisionKind.Close, "{}"));

            (await Record.ExceptionAsync(() => service.CreatePendingAsync(Create(world, CaseDecisionKind.Close, "{}"))))
                .Should().BeOfType<ConflictException>().Which.Message.Should().Contain("already pending");

            (await service.CreatePendingAsync(Create(world, CaseDecisionKind.Reopen, "{}"))).Id
                .Should().NotBe(first.Id);

            await service.WithdrawAsync(
                new CaseDecisionRequestWithdrawDto { Id = first.Id, Reason = "changed my mind" });

            (await service.CreatePendingAsync(Create(world, CaseDecisionKind.Close, "{}"))).State
                .Should().Be((int)CaseDecisionState.Pending, "a settled request no longer blocks a new one");
        }

        [Fact]
        public async Task ABadKindPayloadOrCaseIsRefusedAndNothingIsStoredAsync()
        {
            var world = await SeedAsync();
            var service = await ServiceAsync(world.Requester);

            (await Record.ExceptionAsync(() => service.CreatePendingAsync(new CaseDecisionRequestCreateDto
                { CaseId = world.CaseId, Kind = 99, PayloadJson = "{}" }))).Should().BeOfType<DtoValidationException>();

            foreach (var payload in new[] { "", "not json", "[1,2]", new string('x', 70_000) })
            {
                (await Record.ExceptionAsync(() =>
                        service.CreatePendingAsync(Create(world, CaseDecisionKind.Close, payload))))
                    .Should().BeOfType<DtoValidationException>(payload.Length > 20 ? "oversize" : payload);
            }

            (await Record.ExceptionAsync(() => service.CreatePendingAsync(new CaseDecisionRequestCreateDto
                    { CaseId = world.CaseId + 100_000, Kind = 1, PayloadJson = "{}" }))).Should()
                .BeOfType<NotFoundException>();

            (await service.ListAsync(world.CaseId, null, null)).Should().BeEmpty();
        }

        [Fact]
        public async Task ARequestOnACaseLockedByAnotherUserIsRefusedAsync()
        {
            var world = await SeedAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.Case.Where(w => w.Id == world.CaseId)
                    .Set(s => s.Locked, (byte?)1).Set(s => s.LockedUser, world.Colleague).UpdateAsync();
            }

            (await Record.ExceptionAsync(async () => await (await ServiceAsync(world.Requester)
                    ).CreatePendingAsync(Create(world, CaseDecisionKind.Close, "{}"))))
                .Should().BeOfType<ConflictException>();
        }

        [Fact]
        public async Task OnlyTheRequesterOrAnAdministratorCanWithdrawAndOnlyWhilePendingAsync()
        {
            var world = await SeedAsync();
            var requester = await ServiceAsync(world.Requester);
            var created =
                await requester.CreatePendingAsync(Create(world, CaseDecisionKind.StatusMove, "{\"to\":\"Review\"}"));

            (await Record.ExceptionAsync(async () => await (await ServiceAsync(world.Colleague)
                    ).WithdrawAsync(new CaseDecisionRequestWithdrawDto { Id = created.Id })))
                .Should().BeOfType<ForbiddenException>();

            var withdrawn = await (await ServiceAsync(world.Administrator))
                .WithdrawAsync(new CaseDecisionRequestWithdrawDto { Id = created.Id, Reason = "no longer needed" });

            withdrawn.State.Should().Be((int)CaseDecisionState.Withdrawn);
            withdrawn.DecidedUser.Should().Be(world.Administrator);
            withdrawn.DecisionReason.Should().Be("no longer needed");

            (await Record.ExceptionAsync(() =>
                    requester.WithdrawAsync(new CaseDecisionRequestWithdrawDto { Id = created.Id })))
                .Should().BeOfType<ConflictException>("a settled request never changes again");
        }

        [Fact]
        public async Task ASettledRequestNeverChangesAgainAndTheFirstWriterWinsAsync()
        {
            var world = await SeedAsync();
            var created = await (await ServiceAsync(world.Requester)).CreatePendingAsync(
                Create(world, CaseDecisionKind.Close, "{}"));

            await using var dbContext = fx.GetDbContext();
            var repository = new CaseDecisionRequestRepository(dbContext, world.Requester);

            (await repository.TransitionAsync(created.Id, CaseDecisionState.Applied, "process", null, null)).Should()
                .BeTrue();
            (await repository.TransitionAsync(created.Id, CaseDecisionState.Rejected, "process", "late", null)).Should()
                .BeFalse();
            (await repository.TransitionAsync(created.Id, CaseDecisionState.Failed, "process", null, "StaleCase"))
                .Should().BeFalse();

            (await repository.GetByIdAsync(created.Id))!.StateId.Should().Be((short)CaseDecisionState.Applied);
        }

        [Fact]
        public async Task RequestsAreVisibleOnlyToPeopleWhoCanSeeTheCaseAndFilterByStateKindAndCaseAsync()
        {
            var world = await SeedAsync();
            var service = await ServiceAsync(world.Requester);
            var close = await service.CreatePendingAsync(Create(world, CaseDecisionKind.Close, "{}"));

            await service.CreatePendingAsync(Create(world, CaseDecisionKind.Reopen, "{}"));
            await service.WithdrawAsync(new CaseDecisionRequestWithdrawDto { Id = close.Id });

            (await service.ListAsync(world.CaseId, null, null)).Should().HaveCount(2);
            (await service.ListAsync(world.CaseId, (int)CaseDecisionState.Pending, null)).Should().ContainSingle()
                .Which.Kind.Should().Be((int)CaseDecisionKind.Reopen);
            (await service.ListAsync(null, null, (int)CaseDecisionKind.Close)).Should().ContainSingle()
                .Which.State.Should().Be((int)CaseDecisionState.Withdrawn);
            (await Record.ExceptionAsync(() => service.ListAsync(null, 9, null))).Should()
                .BeOfType<DtoValidationException>();

            var outsider = await ServiceAsync(world.Outsider);

            (await outsider.ListAsync(world.CaseId, null, null)).Should()
                .BeEmpty("the outsider's roles are not granted the workflow");
            (await Record.ExceptionAsync(() => outsider.GetAsync(close.Id))).Should().BeOfType<NotFoundException>();

            var nobody = await ServiceAsync(world.NoPermission);

            (await Record.ExceptionAsync(() => nobody.ListAsync(null, null, null))).Should()
                .BeOfType<ForbiddenException>();
        }

        private static CaseDecisionRequestCreateDto Create(CaseDecisionRequestWorld world, CaseDecisionKind kind,
            string payload)
        {
            return new CaseDecisionRequestCreateDto { CaseId = world.CaseId, Kind = (int)kind, PayloadJson = payload };
        }

        private Task<CaseDecisionRequestService> ServiceAsync(string user)
        {
            var dbContext = fx.GetDbContext();

            opened.Add(dbContext);

            return CaseDecisionRequestService.CreateAsync(dbContext, user, TestLog.NoOp, localizers,
                new NullServiceChangeBus());
        }

        private async Task<(string User, Guid RoleGuid, int RoleId)> SeedUserAsync(
            int tenantId, Guid? roleGuid, params int[] permissions)
        {
            await using var dbContext = fx.GetDbContext();

            var suffix = Guid.NewGuid().ToString("N")[..10];
            var guid = roleGuid ?? Guid.NewGuid();
            var roleId = 0;

            if (roleGuid is null)
            {
                roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
                {
                    Guid = guid,
                    Name = $"{DatabaseFixture.Prefix}DecRole{suffix}",
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    TenantRegistryId = tenantId,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });

                roleIds.Add(roleId);

                foreach (var permission in permissions)
                {
                    await dbContext.InsertAsync(new RoleRegistryPermission
                    {
                        Guid = Guid.NewGuid(),
                        PermissionSpecificationId = permission,
                        RoleRegistryId = roleId,
                        Active = 1,
                        Locked = 0,
                        Deleted = 0,
                        Version = 1,
                        CreatedDate = DateTime.UtcNow,
                        CreatedUser = DatabaseFixture.Prefix
                    });
                }
            }

            var userName = $"{DatabaseFixture.Prefix}DecUser{suffix}";
            users.Add(userName);

            await dbContext.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(),
                RoleRegistryGuid = guid,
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

            await dbContext.InsertAsync(new UserInTenant { User = userName, TenantRegistryId = tenantId });

            return (userName, guid, roleId);
        }

        private async Task<CaseDecisionRequestWorld> SeedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}DecReq{Guid.NewGuid():N}",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Landlord = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            tenantIds.Add(tenantId);

            var worker = await SeedUserAsync(tenantId, null, 1);
            var colleague = await SeedUserAsync(tenantId, worker.RoleGuid);
            var admin = await SeedUserAsync(tenantId, null, 1, 84);
            var outsider = await SeedUserAsync(tenantId, null, 1);
            var none = await SeedUserAsync(tenantId, null, 82);

            var modelId = await dbContext.InsertWithInt32IdentityAsync(new EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}DecModel{Guid.NewGuid():N}",
                Guid = Guid.NewGuid(),
                TenantRegistryId = tenantId,
                Active = 1,
                Locked = 0,
                Deleted = 0
            });

            modelIds.Add(modelId);

            var workflowGuid = Guid.NewGuid();

            var workflowId = await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflow
            {
                Guid = workflowGuid,
                Name = DatabaseFixture.Prefix + "DecWorkflow",
                EntityAnalysisModelId = modelId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            workflowIds.Add(workflowId);

            var statusGuid = Guid.NewGuid();

            statusIds.Add(await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflowStatus
            {
                Guid = statusGuid,
                CaseWorkflowId = workflowId,
                Name = "Open",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Priority = 3,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            }));

            foreach (var role in new[] { worker.RoleGuid, admin.RoleGuid, none.RoleGuid })
            {
                await dbContext.InsertAsync(new CaseWorkflowRole
                {
                    Guid = Guid.NewGuid(),
                    CaseWorkflowGuid = workflowGuid,
                    RoleRegistryGuid = role,
                    Deleted = 0,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });

                await dbContext.InsertAsync(new CaseWorkflowStatusRole
                {
                    Guid = Guid.NewGuid(),
                    CaseWorkflowStatusGuid = statusGuid,
                    RoleRegistryGuid = role,
                    Deleted = 0,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            var caseId = await dbContext.InsertWithInt32IdentityAsync(new Jube.Data.Poco.Case
            {
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                CaseWorkflowGuid = workflowGuid,
                CaseWorkflowStatusGuid = statusGuid,
                CreatedDate = DateTime.UtcNow,
                Locked = 0,
                ClosedStatusId = 0,
                CaseKey = "AccountId",
                CaseKeyValue = $"{DatabaseFixture.Prefix}Tr{Guid.NewGuid():N}",
                Diary = 0,
                Rating = 0,
                LastClosedStatus = 0,
                Json = "{}"
            });

            caseIds.Add(caseId);

            return new CaseDecisionRequestWorld(caseId, worker.User, colleague.User, admin.User, outsider.User,
                none.User);
        }
    }
}