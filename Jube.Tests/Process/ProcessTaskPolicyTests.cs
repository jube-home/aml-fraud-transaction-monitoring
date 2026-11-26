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
using Jube.Data.Helpers;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Process;
using Jube.Process.Abstractions.Models;
using Jube.Process.Guard;
using Jube.Service.Process;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessTask;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using ConflictException = Jube.Service.Exceptions.Repository.Process.ConflictException;
using ForbiddenException = Jube.Service.Exceptions.Repository.Process.ForbiddenException;
using DtoValidationException = Jube.Service.Exceptions.Repository.Process.DtoValidationException;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessTaskPolicyTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private const string Policy =
            "<bpmn:process xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\" "
            + "xmlns:camunda=\"http://camunda.org/schema/1.0/bpmn\" id=\"p\">"
            + "<bpmn:userTask id=\"review\"><bpmn:extensionElements><camunda:properties>"
            + "<camunda:property name=\"jube.differentPerson\" value=\"true\"/>"
            + "<camunda:property name=\"jube.due\" value=\"PT1H\"/>"
            + "</camunda:properties></bpmn:extensionElements></bpmn:userTask>"
            + "<bpmn:userTask id=\"plain\"/></bpmn:process>";

        public override async Task DisposeAsync()
        {
            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.ProcessTaskClaim.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.UserNotification.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            }

            await base.DisposeAsync();
        }

        [Fact]
        public void ADiagramDeclaresAStepNeedsADifferentPersonAndWhenItIsDueAndTheGuardAcceptsIt()
        {
            var policies = ProcessTaskPolicies.Parse(Policy);

            policies.Should().ContainKey("review");
            policies["review"].DifferentPerson.Should().BeTrue();
            policies["review"].Due.Should().Be(TimeSpan.FromHours(1));
            policies.Should().NotContainKey("plain");

            ProcessTaskPolicies.Parse("<not xml").Should().BeEmpty();

            var xml = ProcessDocuments.Process(
                "<bpmn:startEvent id=\"s\"/><bpmn:userTask id=\"review\" camunda:candidateGroups=\"Administrator\">"
                + "<bpmn:extensionElements><camunda:properties>"
                + "<camunda:property name=\"jube.differentPerson\" value=\"true\"/>"
                + "<camunda:property name=\"jube.due\" value=\"PT4H\"/></camunda:properties>"
                + "</bpmn:extensionElements></bpmn:userTask><bpmn:endEvent id=\"e\"/>"
                + "<bpmn:sequenceFlow id=\"f1\" sourceRef=\"s\" targetRef=\"review\"/>"
                + "<bpmn:sequenceFlow id=\"f2\" sourceRef=\"review\" targetRef=\"e\"/>");

            var result = new ProcessDefinitionGuard().Inspect(ProcessDocuments.Bpmn(xml));

            result.IsAccepted.Should().BeTrue(string.Join("; ", result.Findings.Select(f => f.Message)));
        }

        [Fact]
        public async Task AStepThatNeedsADifferentPersonIsHiddenFromTheStarterAndFromAnyoneWhoAlreadyTookPartAsync()
        {
            var world = await SeedAsync();

            await RequestCloseAsync(world);
            await WritePolicyAsync(world);

            var requesterRole = await RoleOfAsync(world.Requester);
            var approverRole = await RoleOfAsync(world.Approver);

            AddTask("t-req", "review", requesterRole, world);
            AddTask("t-app", "review", approverRole, world);

            (await ListAsync(world.Requester)).Should().BeEmpty("the starter cannot review their own request");
            (await ListAsync(world.Approver)).Select(t => t.TaskId).Should().Equal("t-app");

            await CompleteTaskAsync(world, (await RequestsAsync(world)).Single(), world.Approver);

            (await ListAsync(world.Approver)).Should().BeEmpty("someone who already took part cannot take the next step");

            (await Record.ExceptionAsync(async () => await (await ServiceAsync(world.Requester)).CompleteAsync("t-req", null,
                    _ => throw new InvalidOperationException())))
                .Should().BeOfType<Jube.Service.Exceptions.Repository.Process.NotFoundException>();
        }

        [Fact]
        public async Task AReworkLoopLetsTheSamePersonTakeTheSameStepAgainButNotAStepAfterAnotherOneAsync()
        {
            var world = await SeedAsync();

            await RequestCloseAsync(world);
            await WritePolicyAsync(world);

            var approverRole = await RoleOfAsync(world.Approver);
            var request = (await RequestsAsync(world)).Single();

            await CompleteTaskAsync(world, request, world.Approver, "review");

            AddTask("t-again", "review", approverRole, world);

            (await ListAsync(world.Approver)).Select(t => t.TaskId).Should()
                .Equal(["t-again"], "the same person may take the same step again on another turn of a loop");

            await CompleteTaskAsync(world, request, world.Approver, "plain");

            (await ListAsync(world.Approver)).Should()
                .BeEmpty("someone who completed a different step of the instance is still excluded");
        }

        [Fact]
        public async Task ADueDurationBecomesADueDateAnOverdueFlagAndTheInboxIsOrderedByItAsync()
        {
            var world = await SeedAsync();

            await RequestCloseAsync(world);
            await WritePolicyAsync(world);

            var role = await RoleOfAsync(world.Approver);

            AddTask("later", "plain", role, world, DateTimeOffset.UtcNow.AddHours(-1));
            AddTask("late", "review", role, world, DateTimeOffset.UtcNow.AddHours(-3));

            var listed = await ListAsync(world.Approver);

            listed.Select(t => t.TaskId).Should().Equal("late", "later");
            listed[0].DueDate.Should().NotBeNull();
            listed[0].Overdue.Should().BeTrue();
            listed[1].DueDate.Should().BeNull("a step with no due duration has no due date");
            listed[1].Overdue.Should().BeFalse();
        }

        [Fact]
        public async Task ClaimingRecordsWhenAndAnAdministratorCanHandTheTaskToSomeoneElseWithAReasonAsync()
        {
            var world = await SeedAsync();

            await RequestCloseAsync(world);

            var role = await RoleOfAsync(world.Approver);

            AddTask("t1", "plain", role, world);

            var locks = new List<(int CaseId, string? User)>();

            await (await ServiceAsync(world.Approver)).ClaimAsync("t1", (caseId, user) =>
            {
                locks.Add((caseId, user));

                return Task.CompletedTask;
            });

            await using (var dbContext = Fixture.GetDbContext())
            {
                (await dbContext.ProcessTaskClaim.SingleAsync(w => w.EngineTaskId == "t1" && w.TenantRegistryId == world.Tenant && w.Deleted == 0)).ClaimedUser
                    .Should().Be(world.Approver);
            }

            (await Record.ExceptionAsync(async () => await (await ServiceAsync(world.Requester))
                    .ReassignAsync("t1", world.Approver, "x"))).Should().BeOfType<ForbiddenException>();

            var admin = await ServiceAsync(world.Administrator);

            (await Record.ExceptionAsync(() => admin.ReassignAsync("t1", world.Approver, " ")))
                .Should().BeOfType<DtoValidationException>();
            (await Record.ExceptionAsync(() => admin.ReassignAsync("t1", world.NoPermission, "x")))
                .Should().BeOfType<DtoValidationException>("that person cannot complete process tasks");
            (await Record.ExceptionAsync(() => admin.ReassignAsync("t1", "nobody-here", "x")))
                .Should().BeOfType<DtoValidationException>();

            var handed = await admin.ReassignAsync("t1", world.Approver, "Covering the queue");

            handed.Assignee.Should().Be(world.Approver);
            engine.Claims.Last().Should().Be(("t1", world.Approver));
        }

        [Fact]
        public async Task ATaskIsNotHandedToSomeoneTheProcessRequiresToBeADifferentPersonAsync()
        {
            var world = await SeedAsync();

            await RequestCloseAsync(world);
            await WritePolicyAsync(world);

            var role = await RoleOfAsync(world.Requester);

            AddTask("t1", "review", role, world);

            (await Record.ExceptionAsync(async () => await (await ServiceAsync(world.Administrator))
                    .ReassignAsync("t1", world.Requester, "Cover")))
                .Should().BeOfType<ConflictException>("the starter cannot take a different-person step");
        }

        [Fact]
        public async Task AnOverdueStepIsAnnouncedOnceToThePeopleWhoCanDoItAndRaisesAnEventAndTheNoticeClearsWhenItIsDoneAsync()
        {
            ProcessEventEmitter.Enable(true);

            try
            {
                var world = await SeedAsync();

                await RequestCloseAsync(world);
                await WritePolicyAsync(world);

                var role = await RoleOfAsync(world.Approver);

                AddTask("late", "review", role, world, DateTimeOffset.UtcNow.AddHours(-3));

                await SweepAsync();
                await SweepAsync();

                await using var dbContext = Fixture.GetDbContext();

                var notices = await dbContext.UserNotification
                    .Where(w => w.TenantRegistryId == world.Tenant && w.KindId == (short)NotificationKind.ProcessTaskOverdue)
                    .ToListAsync();

                notices.Should().ContainSingle("one person holds the role and a second sweep adds nothing")
                    .Which.RecipientUser.Should().Be(world.Approver);

                (await dbContext.ProcessOutbox.CountAsync(w => w.TenantRegistryId == world.Tenant
                                                               && w.EventKindId == (short)ProcessEventKind.ProcessTaskOverdue))
                    .Should().Be(1, "the breach event is raised once per task");

                engine.Tasks.Clear();

                await SweepAsync();

                (await dbContext.UserNotification.Where(w => w.TenantRegistryId == world.Tenant
                                                             && w.KindId == (short)NotificationKind.ProcessTaskOverdue)
                    .ToListAsync()).Should().OnlyContain(n => n.ResolvedDate != null);
            }
            finally
            {
                ProcessEventEmitter.Enable(false);
            }
        }

        [Fact]
        public async Task AClaimHeldPastTheIdleLimitIsReleasedAndTheCaseLockGivenBackAsync()
        {
            var world = await SeedAsync();

            await RequestCloseAsync(world);

            var role = await RoleOfAsync(world.Approver);

            AddTask("t1", "plain", role, world);
            engine.Tasks[0] = (engine.Tasks[0].Task with { Assignee = world.Approver }, engine.Tasks[0].Group);

            await using (var dbContext = Fixture.GetDbContext())
            {
                await new ProcessTaskClaimRepository(dbContext, world.Tenant).RecordAsync("t1", world.Approver);
                await dbContext.ProcessTaskClaim.Where(w => w.EngineTaskId == "t1" && w.TenantRegistryId == world.Tenant)
                    .Set(s => s.ClaimedDate, DateTime.UtcNow.AddHours(-3)).UpdateAsync();
            }

            var released = new List<(string User, int CaseId)>();

            await SweepAsync(TimeSpan.FromMinutes(30), (user, caseId) =>
            {
                released.Add((user, caseId));

                return Task.CompletedTask;
            });

            engine.Claims.Last().Should().Be(("t1", (string?)null));
            released.Should().Equal((world.Approver, world.CaseId));

            await using var check = Fixture.GetDbContext();

            (await check.ProcessTaskClaim.CountAsync(w => w.EngineTaskId == "t1" && w.TenantRegistryId == world.Tenant && w.Deleted == 0)).Should().Be(0);
        }

        [Fact]
        public async Task WithNoIdleLimitAClaimIsNeverReleasedAndAClaimOnAFinishedTaskIsTidiedAwayAsync()
        {
            var world = await SeedAsync();

            await RequestCloseAsync(world);

            var role = await RoleOfAsync(world.Approver);

            AddTask("held", "plain", role, world);
            engine.Tasks[0] = (engine.Tasks[0].Task with { Assignee = world.Approver }, engine.Tasks[0].Group);

            await using (var dbContext = Fixture.GetDbContext())
            {
                var claims = new ProcessTaskClaimRepository(dbContext, world.Tenant);

                await claims.RecordAsync("held", world.Approver);
                await claims.RecordAsync("finished", world.Approver);
                await dbContext.ProcessTaskClaim.Where(w => w.TenantRegistryId == world.Tenant)
                    .Set(s => s.ClaimedDate, DateTime.UtcNow.AddDays(-30)).UpdateAsync();
            }

            await SweepAsync();

            engine.Claims.Should().BeEmpty("with no limit set nothing is released");

            await using var check = Fixture.GetDbContext();

            (await check.ProcessTaskClaim.Where(w => w.TenantRegistryId == world.Tenant && w.Deleted == 0)
                .Select(s => s.EngineTaskId).ToListAsync()).Should().Equal("held");
        }

        private async Task SweepAsync(TimeSpan? idle = null, Func<string, int, Task>? release = null)
        {
            await using var dbContext = Fixture.GetDbContext();

            await new ProcessTaskNotifier(dbContext, engine, new ProcessTenantMapper(), TestLog.NoOp, idle, release)
                .SweepOnceAsync();
        }

        private Task<ProcessTaskService> ServiceAsync(string user)
        {
            return ProcessTaskService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), engine, new ProcessTenantMapper());
        }

        private async Task<List<Jube.Dto.Repository.ProcessTask.ProcessTaskDto>> ListAsync(string user)
        {
            return await (await ServiceAsync(user)).ListAsync();
        }

        private void AddTask(string id, string key, string role, GovernedDecisionWorld world, DateTimeOffset? created = null)
        {
            engine.Tasks.Add((new Jube.Process.Abstractions.Models.ProcessTask(id, "Review the request", null, key,
                "engine-1", new ProcessTenantMapper().ToEngineTenantId(world.Tenant), null,
                created ?? DateTimeOffset.UtcNow), role));
        }

        private async Task<string> RoleOfAsync(string user)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await (from u in dbContext.UserRegistry
                          join r in dbContext.RoleRegistry on u.RoleRegistryGuid equals r.Guid
                          where u.Name == user
                          select r.Name).FirstAsync();
        }

        private async Task WritePolicyAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            await dbContext.ProcessDefinitionVersion
                .Where(w => dbContext.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                                 && d.TenantRegistryId == world.Tenant))
                .Set(s => s.Content, Policy).UpdateAsync();
        }
    }
}
