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
using Jube.Data.Poco;
using Jube.Data.Helpers;
using Jube.Dto.Query.CaseChecklist;
using Jube.Dto.Repository.Case;
using Jube.Process;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Exceptions.Repository.Case;
using Jube.Service.Process;
using Jube.Service.Query.CaseChecklist;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using ChecklistForbiddenException = Jube.Service.Exceptions.Query.CaseChecklist.ForbiddenException;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseOpenStepGateTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private const string StepName = "Review the alert";

        public override async Task DisposeAsync()
        {
            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.CaseChecklistEvent.Where(w => caseIds.Contains(w.CaseId)).DeleteAsync();
                await dbContext.CaseChecklistOverride.Where(w => caseIds.Contains(w.CaseId)).DeleteAsync();
                await dbContext.CaseChecklistItem.Where(w => caseIds.Contains(w.CaseId)).DeleteAsync();
            }

            await base.DisposeAsync();
        }

        [Fact]
        public async Task ACaseWithAnOpenUnclaimedStepCannotBeClosedAndTheRefusalNamesTheStepAndTheProcessAsync()
        {
            var world = await SeedAsync(bind: false);
            await OpenStepAsync(world);

            var refusal = (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                .Should().BeOfType<ChecklistIncompleteException>().Subject;

            refusal.Code.Should().Be("ChecklistIncomplete");
            refusal.OpenItems.Should().BeEmpty();
            refusal.OpenSteps.Should().ContainSingle().Which.Should()
                .Match<Jube.Service.Query.CaseChecklist.Models.OpenProcessStep>(s =>
                    s.StepName == StepName && s.ProcessName == ProcessKey && s.Assignee == null);
            refusal.Message.Should().Contain(StepName).And.Contain(ProcessKey);
            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);

            await using var dbContext = Fixture.GetApplicationDbContext();

            (await dbContext.CaseChecklistEvent.CountAsync(w => w.CaseId == world.CaseId
                                                                && w.ActionId == (byte)Dto.Options.CaseChecklistAction
                                                                    .GateBlocked))
                .Should().Be(1);
            (await dbContext.CaseChecklistEvent.FirstAsync(w => w.CaseId == world.CaseId)).Detail.Should()
                .Contain("1 process step(s)").And.Contain(StepName);
        }

        [Fact]
        public async Task AStepHeldByAnotherPersonStillBlocksAndTheMessageSaysWhoHoldsItAsync()
        {
            var world = await SeedAsync(bind: false);
            await OpenStepAsync(world, assignee: "someone.else");

            var refusal = (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                .Should().BeOfType<ChecklistIncompleteException>().Subject;

            refusal.OpenSteps.Should().ContainSingle().Which.Assignee.Should().Be("someone.else");
            refusal.Message.Should().Contain("someone.else");
        }

        [Fact]
        public async Task ChangingTheStatusIsRefusedWhileAStepIsOpenExactlyAsClosingIsAsync()
        {
            var world = await SeedAsync(bind: false);
            var next = await AddStatusAsync(world);
            await OpenStepAsync(world);

            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(StatusModel(world, next))))
                .Should().BeOfType<ChecklistIncompleteException>();

            (await ReadCaseAsync(world)).CaseWorkflowStatusGuid.Should().Be(world.StatusGuid);
        }

        [Fact]
        public async Task TheGateClearsTheMomentTheTaskIsCompletedWithNoWaitAsync()
        {
            var world = await SeedAsync(bind: false);
            var taskId = await OpenStepAsync(world);

            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                .Should().BeOfType<ChecklistIncompleteException>();

            engine.CompletedTasks.Add((taskId, null));

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);
        }

        [Fact]
        public async Task TheGateClearsWhenTheProcessEndsAsync()
        {
            var world = await SeedAsync(bind: false);
            await OpenStepAsync(world);

            engine.Instances[0] = engine.Instances[0] with { State = "COMPLETED", EndTime = DateTimeOffset.UtcNow };

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);
        }

        [Fact]
        public async Task TheTasksOfASuspendedProcessInstanceDoNotBlockAsync()
        {
            var world = await SeedAsync(bind: false);
            await OpenStepAsync(world);

            engine.Instances[0] = engine.Instances[0] with { State = "SUSPENDED" };

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);
        }

        [Fact]
        public async Task ARunningProcessWaitingOnATimerOrAMessageHasNoUserTaskAndDoesNotBlockAsync()
        {
            var world = await SeedAsync(bind: false);
            await OpenStepAsync(world, withTask: false);

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);
        }

        [Fact]
        public async Task OnlyTheStepsOfThisCaseBlockItAsync()
        {
            var world = await SeedAsync(bind: false);
            var other = await SeedAsync(bind: false);

            await OpenStepAsync(other);

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);
        }

        [Fact]
        public async Task AProcessStepThatClosesTheCaseIsNotBlockedByItsOwnOpenTaskButAnotherProcessIsAsync()
        {
            var world = await SeedAsync(bind: false);
            var own = await OpenStepAsync(world);

            var theirs = engine.Instances[0].Id;

            using (ProcessEventOrigin.Begin(theirs))
            {
                await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));
            }

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);
            own.Should().NotBeNullOrEmpty();

            var second = await SeedAsync(bind: false);
            await OpenStepAsync(second);
            await OpenStepAsync(second);

            using (ProcessEventOrigin.Begin(engine.Instances[^1].Id))
            {
                (await Record.ExceptionAsync(async () =>
                        await (await CaseServiceAsync(second.Requester)).UpdateAsync(CloseModel(second))))
                    .Should().BeOfType<ChecklistIncompleteException>("the other process still has its own open step")
                    .Which.OpenSteps.Should().ContainSingle();
            }

            using (ProcessEventOrigin.Begin("an-unrelated-instance"))
            {
                (await Record.ExceptionAsync(async () =>
                        await (await CaseServiceAsync(second.Requester)).UpdateAsync(CloseModel(second))))
                    .Should().BeOfType<ChecklistIncompleteException>().Which.OpenSteps.Should().HaveCount(2);
            }
        }

        [Fact]
        public async Task TheProcessEngineClosingTheCaseThroughTheCaseCloseStepIsNotDeadlockedByItsOwnTaskAsync()
        {
            var world = await SeedAsync(bind: false);
            await OpenStepAsync(world);

            var instance = engine.Instances[0].Id;

            var closer = new ServiceOperationStepExecutor(() => Track(Fixture.GetApplicationDbContext()),
                new ServiceAgentServiceProvider(TestLog.NoOp, localizers, new NullServiceChangeBus(), null,
                    TestDynamicEnvironment.Create(new Dictionary<string, string>
                    {
                        ["ConnectionString"] = Fixture.ConnectionString
                    })), Fixture.ApplicationConnectionString, TestLog.NoOp);

            var refused = await CloseAsync("a-different-process-instance");

            refused.Kind.Should().Be(StepOutcomeKind.BpmnError);
            refused.Code.Should().Be(ProcessErrorCodes.StepRefused);
            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);

            var closed = await CloseAsync(instance);

            closed.Kind.Should().Be(StepOutcomeKind.Completed);
            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);

            return;

            async Task<StepOutcome> CloseAsync(string engineInstance)
            {
                var task = new ExternalTask("t", ProcessTopicCatalogue.CasePrefix + "close", "w", "A", "ai", "ex",
                    engineInstance, ProcessKey, world.CaseId.ToString(),
                    new ProcessTenantMapper().ToEngineTenantId(world.Tenant), null, null,
                    new Dictionary<string, ProcessVariable>
                    {
                        ["model"] = ProcessVariable.Json(
                            $"{{\"id\":{world.CaseId},\"caseWorkflowStatusGuid\":\"{world.StatusGuid}\"," +
                            "\"closedStatusId\":3,\"rating\":0,\"payload\":\"{}\"}")
                    });

                return await closer.ExecuteAsync(
                    new StepContext(world.Tenant, task, new ProcessIdentity(world.Requester, world.Tenant, _ => true),
                        world.Requester, null), System.Threading.CancellationToken.None);
            }
        }

        [Fact]
        public async Task WhenTheEngineCannotBeAskedWhileAProcessIsRunningTheMoveIsRefusedAndTheCaseStaysOpenAsync()
        {
            var world = await SeedAsync(bind: false);
            await OpenStepAsync(world);

            engine.OpenTaskFailure = new ProcessEngineUnavailableException("down");

            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                .Should().BeOfType<ProcessStepGateUnavailableException>().Which.Code
                .Should().Be("ProcessStepGateUnavailable");

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);

            engine.OpenTaskFailure = null;
            engine.CompletedTasks.Add((engine.Tasks[0].Task.Id, null));

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3, "the engine is back and nothing is open");
        }

        [Fact]
        public async Task WithNoEngineEnabledTheGateNeverCallsItAndNeverFailsClosedEvenIfAStaleInstanceRowExistsAsync()
        {
            var world = await SeedAsync(bind: false);
            await OpenStepAsync(world);

            ProcessServiceRegistry.Clear();
            engine.OpenTaskFailure = new InvalidOperationException("must not be called");

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);
        }

        [Fact]
        public async Task
            TheMinimalCaseWithNoProcessNoBindingAndNoChecklistIsTakenNotedEscalatedAndClosedAsBeforeAsync()
        {
            var world = await SeedAsync(bind: false);
            var next = await AddStatusAsync(world);
            var cases = await CaseServiceAsync(world.Requester);

            var take = CloseModel(world);
            take.ClosedStatusId = 0;
            take.Locked = true;
            take.LockedUser = world.Requester;

            await cases.UpdateAsync(take);
            (await ReadCaseAsync(world)).LockedUser.Should().Be(world.Requester);

            var escalate = StatusModel(world, next);
            escalate.Locked = true;
            escalate.LockedUser = world.Requester;

            await cases.UpdateAsync(escalate);
            (await ReadCaseAsync(world)).CaseWorkflowStatusGuid.Should().Be(next);

            var close = CloseModel(world);
            close.CaseWorkflowStatusGuid = next;
            close.Locked = true;
            close.LockedUser = world.Requester;

            await cases.UpdateAsync(close);

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);
            engine.Instances.Should().BeEmpty();

            var view = await (await ChecklistAsync(world.Requester)).GetAsync(world.CaseId);

            view.OpenSteps.Should().BeEmpty();
            view.OpenStepsUnavailable.Should().BeFalse();

            await using var dbContext = Fixture.GetApplicationDbContext();

            (await dbContext.CaseChecklistEvent.CountAsync(w => w.CaseId == world.CaseId)).Should().Be(0);
        }

        [Fact]
        public async Task ACaseThatNeverRanAProcessClosesEvenWhenNoEngineIsConfiguredAsync()
        {
            var world = await SeedAsync(bind: false);

            ProcessServiceRegistry.Clear();
            engine.OpenTaskFailure = new ProcessEngineUnavailableException("down");

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);
        }

        [Fact]
        public async Task TheChecklistViewListsTheOpenStepsAndSaysWhenTheEngineCouldNotBeAskedAsync()
        {
            var world = await SeedAsync(bind: false);
            await OpenStepAsync(world, assignee: "someone.else");

            var supervisor = await SeeingUserAsync(world, 1, 71);
            var view = await (await ChecklistAsync(supervisor)).GetAsync(world.CaseId);

            view.OpenSteps.Should().ContainSingle().Which.Should().BeEquivalentTo(new CaseChecklistOpenStepDto
            {
                TaskId = engine.Tasks[0].Task.Id, StepName = StepName, ProcessName = ProcessKey,
                Assignee = "someone.else"
            });
            view.OpenStepsUnavailable.Should().BeFalse();

            engine.OpenTaskFailure = new ProcessEngineUnavailableException("down");

            var unknown = await (await ChecklistAsync(supervisor)).GetAsync(world.CaseId);

            unknown.OpenSteps.Should().BeEmpty();
            unknown.OpenStepsUnavailable.Should().BeTrue();
        }

        [Fact]
        public async Task ASupervisorWithThePermissionCanOverrideOpenStepsWithAReasonAndTheMoveThenSucceedsOnceAsync()
        {
            var world = await SeedAsync(bind: false);
            await OpenStepAsync(world);

            var supervisor = await SeeingUserAsync(world, 1, 71);
            var plain = await SeeingUserAsync(world, 1);

            (await Record.ExceptionAsync(() => ChecklistOverrideAsync(plain, world.CaseId, "Customer verified.")))
                .Should().BeOfType<ChecklistForbiddenException>();

            var granted = await ChecklistOverrideAsync(supervisor, world.CaseId, "Customer verified by phone.");

            granted.OpenItems.Should().ContainSingle().Which.Should().Contain(StepName).And.Contain(ProcessKey);

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);

            await using var dbContext = Fixture.GetApplicationDbContext();

            (await dbContext.CaseChecklistOverride.FirstAsync(w => w.CaseId == world.CaseId)).ConsumedDate
                .Should().NotBeNull();
            (await dbContext.CaseChecklistEvent.CountAsync(w => w.CaseId == world.CaseId
                                                                && w.ActionId == (byte)Dto.Options.CaseChecklistAction
                                                                    .GateOverridden)).Should().Be(1);
        }

        [Fact]
        public async Task AnOverrideNeedsSomethingOpenAndOpenStepsAloneCountAsSomethingAsync()
        {
            var world = await SeedAsync(bind: false);
            var supervisor = await SeeingUserAsync(world, 1, 71);

            (await Record.ExceptionAsync(() => ChecklistOverrideAsync(supervisor, world.CaseId, "Nothing to do.")))
                .Should().BeOfType<Jube.Service.Exceptions.Query.CaseChecklist.ConflictException>();

            await OpenStepAsync(world);

            (await ChecklistOverrideAsync(supervisor, world.CaseId, "Now there is something.")).OpenItems
                .Should().HaveCount(1);
        }

        private async Task<string> SeeingUserAsync(GovernedDecisionWorld world, params int[] permissions)
        {
            var (user, role) = await SeedUserAsync(world.Tenant, null, permissions);

            await using var dbContext = Fixture.GetDbContext();

            await dbContext.InsertAsync(new CaseWorkflowRole
            {
                Guid = Guid.NewGuid(),
                CaseWorkflowGuid = world.WorkflowGuid,
                RoleRegistryGuid = role,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertAsync(new CaseWorkflowStatusRole
            {
                Guid = Guid.NewGuid(),
                CaseWorkflowStatusGuid = world.StatusGuid,
                RoleRegistryGuid = role,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            return user;
        }

        private Task<CaseChecklistService> ChecklistAsync(string user)
        {
            return CaseChecklistService.CreateAsync(
                Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp, localizers, new NullServiceChangeBus(),
                TestDynamicEnvironment.Create(new Dictionary<string, string>
                    { ["ConnectionString"] = Fixture.ConnectionString }));
        }

        private async Task<CaseChecklistOverrideDto> ChecklistOverrideAsync(string user, int caseId, string reason)
        {
            return await (await ChecklistAsync(user)).OverrideAsync(caseId,
                new CaseChecklistOverrideRequestDto { Reason = reason });
        }

        private async Task<string> OpenStepAsync(GovernedDecisionWorld world, string? assignee = null,
            bool withTask = true)
        {
            await using var dbContext = Fixture.GetDbContext();

            var version = await dbContext.ProcessDefinitionVersion
                // ReSharper disable once AccessToDisposedClosure
                .Where(w => dbContext.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                                 && d.TenantRegistryId == world.Tenant))
                .Select(s => s.Id).FirstAsync();

            var engineId = $"step-engine-{Guid.NewGuid():N}";
            var tenant = new ProcessTenantMapper().ToEngineTenantId(world.Tenant);

            engine.Instances.Add(new ProcessInstanceSummary(engineId, ProcessKey, world.CaseId.ToString(), tenant,
                "ACTIVE", DateTimeOffset.UtcNow, null, null));

            await dbContext.InsertWithInt64IdentityAsync(new ProcessInstance
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = world.Tenant,
                DefinitionKey = ProcessKey,
                DefinitionVersionId = version,
                BusinessKey = world.CaseId.ToString(),
                DedupKey = $"step:{Guid.NewGuid():N}",
                EngineInstanceId = engineId,
                StartedUser = world.Requester,
                CreatedDate = DateTime.UtcNow,
                StateId = 1
            });

            var taskId = $"task-{Guid.NewGuid():N}";

            if (withTask)
            {
                engine.Tasks.Add((new ProcessTask(taskId, StepName, assignee, "review", engineId, tenant, null,
                    DateTimeOffset.UtcNow), "analysts"));
            }

            return withTask ? taskId : string.Empty;
        }

        private async Task<Guid> AddStatusAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            var guid = Guid.NewGuid();

            statusIds.Add(await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflowStatus
            {
                Guid = guid,
                CaseWorkflowId = world.WorkflowId,
                Name = "Review",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Priority = 2,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            }));

            foreach (var role in await dbContext.CaseWorkflowRole.Where(w => w.CaseWorkflowGuid == world.WorkflowGuid)
                         .Select(s => s.RoleRegistryGuid).ToListAsync())
            {
                await dbContext.InsertAsync(new CaseWorkflowStatusRole
                {
                    Guid = Guid.NewGuid(),
                    CaseWorkflowStatusGuid = guid,
                    RoleRegistryGuid = role,
                    Deleted = 0,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            return guid;
        }

        private static CaseDto StatusModel(GovernedDecisionWorld world, Guid status)
        {
            var model = CloseModel(world);

            model.ClosedStatusId = 0;
            model.CaseWorkflowStatusGuid = status;

            return model;
        }
    }
}