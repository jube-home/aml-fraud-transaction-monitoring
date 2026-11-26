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
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseDecisionRequest;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Reactivity;
using Jube.Service.Repository.CaseDecisionRequest;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseDecisionWaitingTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private const string DifferentPersonStep =
            "<bpmn:process xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\" "
            + "xmlns:camunda=\"http://camunda.org/schema/1.0/bpmn\" id=\"p\">"
            + "<bpmn:userTask id=\"review\"><bpmn:extensionElements><camunda:properties>"
            + "<camunda:property name=\"jube.differentPerson\" value=\"true\"/>"
            + "</camunda:properties></bpmn:extensionElements></bpmn:userTask></bpmn:process>";

        private Task<CaseDecisionRequestService> ServiceAsync(string user)
        {
            return CaseDecisionRequestService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user,
                TestLog.NoOp, localizers,
                new NullServiceChangeBus());
        }

        private async Task<string> RoleOfAsync(string user)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await (from u in dbContext.UserRegistry
                          join r in dbContext.RoleRegistry on u.RoleRegistryGuid equals r.Guid
                          where u.Name == user
                          select r.Name).FirstAsync();
        }

        private async Task WaitAsync(GovernedDecisionWorld world, short kind, string name, string stepKey = "approve",
            string? startedUser = null, string? content = null)
        {
            await using var dbContext = Fixture.GetDbContext();

            var row = await (from i in dbContext.ProcessInstance
                             where i.TenantRegistryId == world.Tenant
                             select i).FirstAsync();

            await dbContext.ProcessInstance.Where(w => w.Id == row.Id)
                .Set(s => s.CurrentStepKey, stepKey)
                .Set(s => s.CurrentStepName, "Approve the close")
                .Set(s => s.WaitingOnKindId, kind)
                .Set(s => s.WaitingOnName, name)
                .Set(s => s.WaitingSince, DateTime.UtcNow.AddMinutes(-90))
                .Set(s => s.StartedUser, startedUser ?? row.StartedUser)
                .UpdateAsync();

            if (content is not null)
            {
                await dbContext.ProcessDefinitionVersion.Where(w => w.Id == row.DefinitionVersionId)
                    .Set(s => s.Content, content).UpdateAsync();
            }
        }

        private async Task GrantAsync(string user, int permission, byte deleted = 0)
        {
            await using var dbContext = Fixture.GetDbContext();

            var roleGuid = await dbContext.UserRegistry.Where(w => w.Name == user).Select(s => s.RoleRegistryGuid)
                .FirstAsync();
            var roleId = await dbContext.RoleRegistry.Where(w => w.Guid == roleGuid).Select(s => s.Id).FirstAsync();

            await dbContext.RoleRegistryPermission
                .Where(w => w.RoleRegistryId == roleId && w.PermissionSpecificationId == permission)
                .Set(s => s.Deleted, deleted).UpdateAsync();
        }

        [Fact]
        public async Task ADetailWaitingOnARoleNamesTheStepTheRoleAndThePeopleWhoCanApproveAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await WaitAsync(world, 1, await RoleOfAsync(world.Approver));

            var detail = await (await ServiceAsync(world.Approver)).GetDetailAsync(request.Id);

            detail.StepName.Should().Be("Approve the close");
            detail.WaitingOnKind.Should().Be(1);
            detail.WaitingOnName.Should().Be(await RoleOfAsync(world.Approver));
            detail.WaitingSince.Should().NotBeNull();
            detail.ApproversKnown.Should().BeTrue();
            detail.ApproverCount.Should().Be(1);
            detail.Approvers.Should().Equal(world.Approver);
            detail.RequesterIsOnlyApprover.Should().BeFalse();
            detail.ViewerCanApprove.Should().BeTrue();
            detail.DefinitionName.Should().NotBeNull();
        }

        [Fact]
        public async Task TheRequesterIsToldTheyCannotApproveAndWhoCanAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await WaitAsync(world, 1, await RoleOfAsync(world.Approver));

            var detail = await (await ServiceAsync(world.Requester)).GetDetailAsync(request.Id);

            detail.ViewerCanApprove.Should().BeFalse();
            detail.Approvers.Should().Equal(world.Approver);
        }

        [Fact]
        public async Task WhenTheRequesterIsTheOnlyPersonInTheRoleTheRequestIsFlaggedAsUnapprovableAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await WaitAsync(world, 1, await RoleOfAsync(world.Requester));

            var detail = await (await ServiceAsync(world.Requester)).GetDetailAsync(request.Id);

            detail.ApproversKnown.Should().BeTrue();
            detail.ApproverCount.Should().Be(0);
            detail.Approvers.Should().BeEmpty();
            detail.RequesterIsOnlyApprover.Should().BeTrue();
            detail.ViewerCanApprove.Should().BeFalse();
        }

        [Fact]
        public async Task ARoleWithNobodyInItIsUnapprovableButNotBlamedOnTheRequesterAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await WaitAsync(world, 1, "NoSuchRole");

            var detail = await (await ServiceAsync(world.Requester)).GetDetailAsync(request.Id);

            detail.ApproversKnown.Should().BeTrue();
            detail.ApproverCount.Should().Be(0);
            detail.RequesterIsOnlyApprover.Should().BeFalse();
        }

        [Fact]
        public async Task AMemberWhoseRoleCannotCompleteTasksIsNotCountedAsAnApproverAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await WaitAsync(world, 1, await RoleOfAsync(world.Approver));
            await GrantAsync(world.Approver, 83, 1);

            var detail = await (await ServiceAsync(world.Requester)).GetDetailAsync(request.Id);

            detail.ApproverCount.Should().Be(0);
        }

        [Fact]
        public async Task AStepThatNeedsADifferentPersonDoesNotCountThePersonWhoStartedTheProcessAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await WaitAsync(world, 1, await RoleOfAsync(world.Approver), "review", world.Approver,
                DifferentPersonStep);

            var detail = await (await ServiceAsync(world.Requester)).GetDetailAsync(request.Id);

            detail.ApproverCount.Should().Be(0);
            detail.ViewerCanApprove.Should().BeFalse();
        }

        [Fact]
        public async Task AStepWaitingOnATimerHasNoApproversToNameAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await WaitAsync(world, 3, "PT1H");

            var detail = await (await ServiceAsync(world.Requester)).GetDetailAsync(request.Id);

            detail.ApproversKnown.Should().BeFalse();
            detail.Approvers.Should().BeEmpty();
            detail.WaitingOnKind.Should().Be(3);
        }

        [Fact]
        public async Task ASettledRequestResolvesNoApproversAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await WaitAsync(world, 1, await RoleOfAsync(world.Approver));

            await (await ServiceAsync(world.Requester)).WithdrawAsync(
                new CaseDecisionRequestWithdrawDto { Id = request.Id, Reason = "changed my mind" });

            var detail = await (await ServiceAsync(world.Requester)).GetDetailAsync(request.Id);

            detail.ApproversKnown.Should().BeFalse();
            detail.Request.State.Should().Be((int)CaseDecisionState.Withdrawn);
        }

        [Fact]
        public async Task TheWaitingListHoldsPendingRequestsWithProcessStepAndApproverFactsAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await WaitAsync(world, 1, await RoleOfAsync(world.Requester));

            var rows = await (await ServiceAsync(world.Requester)).ListWaitingAsync();

            var row = rows.Should().ContainSingle(r => r.Id == request.Id).Subject;

            row.CaseId.Should().Be(world.CaseId);
            row.CaseKeyValue.Should().NotBeNullOrEmpty();
            row.Kind.Should().Be((int)CaseDecisionKind.Close);
            row.Requester.Should().Be(world.Requester);
            row.DefinitionKey.Should().Be(ProcessKey);
            row.DefinitionName.Should().NotBeNull();
            row.StepName.Should().Be("Approve the close");
            row.WaitingOnKind.Should().Be(1);
            row.WaitingOnName.Should().Be(await RoleOfAsync(world.Requester));
            row.ApproversKnown.Should().BeTrue();
            row.ApproverCount.Should().Be(0);
            row.RequesterIsOnlyApprover.Should().BeTrue();
            row.HasIncident.Should().BeFalse();
        }

        [Fact]
        public async Task TheWaitingListDropsARequestOnceItIsWithdrawnAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);
            var service = await ServiceAsync(world.Requester);

            (await service.ListWaitingAsync()).Should().Contain(r => r.Id == request.Id);

            await service.WithdrawAsync(new CaseDecisionRequestWithdrawDto { Id = request.Id });

            (await service.ListWaitingAsync()).Should().NotContain(r => r.Id == request.Id);
        }

        [Fact]
        public async Task TheWaitingListNeverShowsAnotherTenantsRequestsAsync()
        {
            var first = await SeedAsync();
            var second = await SeedAsync();
            var firstRequest = await RequestCloseAsync(first);

            var rows = await (await ServiceAsync(second.Requester)).ListWaitingAsync();

            rows.Should().NotContain(r => r.Id == firstRequest.Id);
        }

        [Fact]
        public async Task TheWaitingListNeedsTheCasePermissionAsync()
        {
            var world = await SeedAsync();

            await RequestCloseAsync(world);

            (await Record.ExceptionAsync(async () => await (await ServiceAsync(world.NoPermission)).ListWaitingAsync()))
                .Should().BeOfType<Jube.Service.Exceptions.Repository.CaseDecisionRequest.ForbiddenException>();
        }

        [Fact]
        public async Task AWorkflowWithNoDecisionBindingHasNothingWaitingAsync()
        {
            var world = await SeedAsync(false);

            (await (await ServiceAsync(world.Requester)).ListWaitingAsync()).Should().BeEmpty();
        }
    }
}
