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
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseDecisionRequest;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Dto.Repository.ProcessHook;
using Jube.Process;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.Case;
using Jube.Service.Process;
using Jube.Service.Reactivity;
using Jube.Service.Repository.CaseDecisionRequest;
using Jube.Service.Repository.ProcessHook;
using Jube.Service.Repository.ProcessInstance;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Newtonsoft.Json.Linq;
using Xunit;
using ForbiddenException = Jube.Service.Exceptions.Repository.Process.ForbiddenException;
using DtoValidationException = Jube.Service.Exceptions.Repository.Process.DtoValidationException;
using ConflictException = Jube.Service.Exceptions.Repository.Process.ConflictException;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseCompletionPolicyAndExpiryTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        public override async Task DisposeAsync()
        {
            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.UserNotification.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            }

            await base.DisposeAsync();
        }

        [Fact]
        public async Task AHookOrBindingCanHoldACaseOnlyWithAPolicyThatMakesSenseForItAsync()
        {
            var world = await SeedAsync(bind: false);
            var hooks = await ProcessHookService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                world.Administrator,
                TestLog.NoOp, localizers, new NullServiceChangeBus());

            (await hooks.SaveAsync(Hook(1))).CompletionPolicy.Should().Be(1);
            (await Record.ExceptionAsync(() => hooks.SaveAsync(Hook(2)))).Should().BeOfType<DtoValidationException>();
            (await Record.ExceptionAsync(() => hooks.SaveAsync(Hook(1, 2)))).Should().BeOfType<DtoValidationException>(
                "only a hook that starts a process can hold a case");

            var bindings = await BindingServiceAsync(world.Administrator);

            const int status = (int)ProcessBindingEntityKind.Status;
            const int workflow = (int)ProcessBindingEntityKind.Workflow;

            (await bindings.SaveAsync(Binding(status, world.StatusGuid, 0, 2))).CompletionPolicyId.Should().Be(2);
            (await Record.ExceptionAsync(() => bindings.SaveAsync(Binding(status, world.StatusGuid, 0, 3))))
                .Should().BeOfType<DtoValidationException>();
            (await Record.ExceptionAsync(() => bindings.SaveAsync(Binding(status, world.StatusGuid, 2, 1))))
                .Should().BeOfType<DtoValidationException>("a process that decides cannot also hold the case");
            (await Record.ExceptionAsync(() => bindings.SaveAsync(Binding(status, world.StatusGuid, 0, 0, 5))))
                .Should().BeOfType<DtoValidationException>("only a decision expires");

            foreach (var hours in new[] { 0, 8761 })
            {
                (await Record.ExceptionAsync(() =>
                        bindings.SaveAsync(Binding(workflow, world.WorkflowGuid, 1, 0, hours))))
                    .Should().BeOfType<DtoValidationException>($"{hours} hours");
            }

            (await bindings.SaveAsync(Binding(workflow, world.WorkflowGuid, 1, 0, 24))).ExpireAfterHours.Should()
                .Be(24);

            await using var dbContext = Fixture.GetDbContext();

            (await dbContext.ProcessHook.Where(w => w.BindingId != null && w.TenantRegistryId == world.Tenant)
                .Select(s => s.CompletionPolicyId).ToListAsync()).Should().Equal(2);

            return;

            ProcessHookDto Hook(int policy, int mode = 1) => new()
            {
                Name = "hold",
                EventKind = (int)ProcessEventKind.CaseCreated,
                ScopeId = world.WorkflowId,
                Mode = mode,
                DefinitionKey = ProcessKey,
                MessageName = mode == 2 ? "go" : null,
                CompletionPolicy = policy
            };

            ProcessBindingDto Binding(int kind, Guid guid, int decision, int policy = 0, int? hours = null) => new()
            {
                EntityKind = kind,
                EntityGuid = guid,
                DefinitionKey = ProcessKey,
                DecisionKindId = decision,
                Mode = decision == 0 ? 1 : 2,
                CompletionPolicyId = policy,
                ExpireAfterHours = hours
            };
        }

        [Fact]
        public async Task ACaseCannotBeClosedWhileAProcessThatHoldsItIsRunningAsync()
        {
            var world = await SeedAsync(bind: false);
            var instance = await RunningInstanceAsync(world, policy: 1);

            var thrown = await Record.ExceptionAsync(async () =>
                await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world)));

            var blocked = thrown.Should().BeOfType<ProcessBlocksActionException>().Subject;

            blocked.Processes.Should().Equal(ProcessKey);
            blocked.Action.Should().Be("close");
            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);

            instance.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task TheHoldLiftsWhenTheEngineSaysTheProcessHasFinishedAndTheEndIsRecordedAsync()
        {
            var world = await SeedAsync(bind: false);
            var instance = await RunningInstanceAsync(world, policy: 1);

            engine.Instances[0] = engine.Instances[0] with { State = "COMPLETED", EndTime = DateTimeOffset.UtcNow };

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);

            await using var dbContext = Fixture.GetDbContext();

            var row = await dbContext.ProcessInstance.FirstAsync(w => w.Id == instance);

            row.StateId.Should().Be(ProcessCompletionPolicy.Completed);
            row.EndedDate.Should().NotBeNull();
        }

        [Fact]
        public async Task AnInstanceBeyondTheNewestFiftyTheEngineListedIsNeverTakenForOneThatEndedAsync()
        {
            var world = await SeedAsync(bind: false);
            var instance = await RunningInstanceAsync(world, policy: 1);
            var tenant = new ProcessTenantMapper().ToEngineTenantId(world.Tenant);

            engine.Instances.InsertRange(0, Enumerable.Range(0, ProcessCompletionPolicy.MaximumInstancesListed)
                .Select(i => new ProcessInstanceSummary($"newer-{i}", ProcessKey, world.CaseId.ToString(), tenant,
                    "COMPLETED", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null)));

            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                .Should().BeOfType<ProcessBlocksActionException>();

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);

            await using var dbContext = Fixture.GetDbContext();

            (await dbContext.ProcessInstance.FirstAsync(w => w.Id == instance)).StateId.Should()
                .Be(ProcessCompletionPolicy.Running, "an instance the engine did not list is not known to have ended");
        }

        [Fact]
        public async Task WhenTheEngineCannotBeAskedTheHoldStaysBecauseTheOtherChoiceIsToLetACaseCloseUnreviewedAsync()
        {
            var world = await SeedAsync(bind: false);

            await RunningInstanceAsync(world, policy: 1);
            ProcessServiceRegistry.Clear();

            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                .Should().BeOfType<ProcessBlocksActionException>();

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);
        }

        [Fact]
        public async Task OnlyInstancesWithAPolicyForThisCaseHoldItAsync()
        {
            var world = await SeedAsync(bind: false);
            var other = await SeedAsync(bind: false);

            await RunningInstanceAsync(world, policy: 0);
            await RunningInstanceAsync(other, policy: 1);

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);
        }

        [Fact]
        public async Task AStatusBoundProcessHoldsTheCaseInThatStatusOnlyAndNeverBlocksAClosingPolicyAsync()
        {
            var world = await SeedAsync(bind: false);
            var next = await AddStatusAsync(world);

            await RunningInstanceAsync(world, policy: 2, bindingStatus: world.StatusGuid);

            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(StatusModel(world, next))))
                .Should().BeOfType<ProcessBlocksActionException>().Which.Action.Should().Be("leave");

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should()
                .Be(3, "a leave-the-status policy never blocks a close");

            var elsewhere = await SeedAsync(bind: false);
            var elsewhereNext = await AddStatusAsync(elsewhere);

            await RunningInstanceAsync(elsewhere, policy: 2, bindingStatus: elsewhereNext);

            await (await CaseServiceAsync(elsewhere.Requester)).UpdateAsync(StatusModel(elsewhere, elsewhereNext));

            (await ReadCaseAsync(elsewhere)).CaseWorkflowStatusGuid.Should().Be(elsewhereNext,
                "the process belongs to a different status than the one the case is leaving");
        }

        [Fact]
        public async Task AnAdministratorCanCancelAHoldingProcessWithAReasonAndTheCaseIsFreedAsync()
        {
            var world = await SeedAsync(bind: false);
            var instance = await RunningInstanceAsync(world, policy: 1);
            var tenantMapper = new ProcessTenantMapper();

            (await Record.ExceptionAsync(async () =>
                    await (await ServiceAsync(world.Requester)).CancelAsync(instance, "x")))
                .Should().BeOfType<ForbiddenException>("it needs permission 84");

            var admin = await ServiceAsync(world.Administrator);

            (await Record.ExceptionAsync(() => admin.CancelAsync(instance, "  "))).Should()
                .BeOfType<DtoValidationException>();

            await admin.CancelAsync(instance, "Stuck on a removed task");

            engine.Cancellations.Should().ContainSingle().Which.Reason.Should().Be("Stuck on a removed task");

            await using (var dbContext = Fixture.GetDbContext())
            {
                var row = await dbContext.ProcessInstance.FirstAsync(w => w.Id == instance);

                row.StateId.Should().Be(ProcessCompletionPolicy.Cancelled);
                row.EndedUser.Should().Be(world.Administrator);
                row.EndedNote.Should().Be("Stuck on a removed task");
            }

            (await Record.ExceptionAsync(() => admin.CancelAsync(instance, "again"))).Should()
                .BeOfType<ConflictException>();

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);

            return;

            async Task<ProcessInstanceService> ServiceAsync(string user) => await ProcessInstanceService.CreateAsync(
                Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp, localizers, new NullServiceChangeBus(),
                engine, tenantMapper);
        }

        [Fact]
        public async Task ADecisionBindingWithAnExpiryStampsWhenEachRequestWillExpireAsync()
        {
            var world = await SeedAsync(bind: false);

            await (await BindingServiceAsync(world.Administrator)).SaveAsync(new ProcessBindingDto
            {
                EntityKind = (int)ProcessBindingEntityKind.Workflow,
                EntityGuid = world.WorkflowGuid,
                DefinitionKey = ProcessKey,
                Mode = 2,
                DecisionKindId = 1,
                ExpireAfterHours = 2
            });

            _ = await Record.ExceptionAsync(async () =>
                await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world)));

            var request = (await RequestsAsync(world)).Single();

            request.ExpiresDate.Should().BeCloseTo(DateTime.UtcNow.AddHours(2), TimeSpan.FromMinutes(1));
        }

        [Fact]
        public async Task ARequestPastItsExpiryIsExpiredItsProcessCancelledAndTheRequesterToldAsync()
        {
            var world = await SeedAsync();
            var due = await RequestCloseAsync(world);
            var later = new CaseCompletionPolicyAndExpiryRequestPlaceholder();

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.CaseDecisionRequest.Where(w => w.Id == due.Id)
                    .Set(s => s.ExpiresDate, DateTime.UtcNow.AddMinutes(-1)).UpdateAsync();
            }

            later.Should().NotBeNull();

            await using var sweeping = Fixture.GetDbContext();

            (await new CaseDecisionExpirySweeper(sweeping, engine, TestLog.NoOp).SweepOnceAsync()).Should().Be(1);
            (await new CaseDecisionExpirySweeper(sweeping, engine, TestLog.NoOp).SweepOnceAsync()).Should().Be(0,
                "a settled request is never expired again");

            var settled = (await RequestsAsync(world)).Single();

            settled.StateId.Should().Be((short)CaseDecisionState.Expired);
            settled.ErrorCode.Should().Be("expired");
            engine.Cancellations.Should().ContainSingle();

            (await ApplyAsync(world, due)).Code.Should().Be(ProcessErrorCodes.DecisionNotPending);

            var notice = await NoticeAsync(world, CaseDecisionState.Expired);

            notice["caseId"]!.Value<int>().Should().Be(world.CaseId);
            notice["kind"]!.Value<int>().Should().Be((int)CaseDecisionKind.Close);
        }

        [Fact]
        public async Task ARequestThatIsNotYetDueIsLeftAloneByTheSweeperAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await using var dbContext = Fixture.GetDbContext();

            await dbContext.CaseDecisionRequest.Where(w => w.Id == request.Id)
                .Set(s => s.ExpiresDate, DateTime.UtcNow.AddHours(1)).UpdateAsync();

            (await new CaseDecisionExpirySweeper(dbContext, engine, TestLog.NoOp).SweepOnceAsync()).Should().Be(0);
            (await RequestsAsync(world)).Single().StateId.Should().Be((short)CaseDecisionState.Pending);
        }

        [Fact]
        public async Task TheExpireStepSettlesAPendingRequestAsExpiredAndTellsTheRequesterAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            var outcome = await DecideAsync(world, request, ProcessTopicCatalogue.DecisionExpire,
                new Dictionary<string, ProcessVariable> { ["reason"] = ProcessVariable.Text("Nobody picked it up") });

            outcome.Kind.Should().Be(StepOutcomeKind.Completed);
            (await RequestsAsync(world)).Single().StateId.Should().Be((short)CaseDecisionState.Expired);
            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);

            (await NoticeAsync(world, CaseDecisionState.Expired))["detail"]!.Value<string>()
                .Should().Be("Nobody picked it up");

            (await DecideAsync(world, request, ProcessTopicCatalogue.DecisionExpire, null)).Kind
                .Should().Be(StepOutcomeKind.Completed, "a redelivered step finds it already expired");
            (await DecideAsync(world, request, ProcessTopicCatalogue.DecisionReject, null)).Code
                .Should().Be(ProcessErrorCodes.DecisionNotPending, "an expired request cannot then be rejected");
        }

        [Fact]
        public async Task ARejectionTellsTheRequesterWhyAndAFailedApplyTellsThemTooAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await DecideAsync(world, request, ProcessTopicCatalogue.DecisionReject,
                new Dictionary<string, ProcessVariable> { ["reason"] = ProcessVariable.Text("Needs more evidence") });

            (await NoticeAsync(world, CaseDecisionState.Rejected))["detail"]!.Value<string>()
                .Should().Be("Needs more evidence");

            var second = await SeedAsync();
            var stale = await RequestCloseAsync(second);

            await CompleteTaskAsync(second, stale, second.Approver);

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.Case.Where(w => w.Id == second.CaseId).Set(s => s.ClosedStatusId, (byte?)1)
                    .UpdateAsync();
            }

            (await ApplyAsync(second, stale, null, "engine-2")).Code.Should().Be(ProcessErrorCodes.DecisionStale);

            (await NoticeAsync(second, CaseDecisionState.Failed))["detail"]!.Value<string>()
                .Should().Contain("changed");
        }

        [Fact]
        public async Task AnAdministratorWithdrawingSomeoneElsesRequestTellsThemButWithdrawingYourOwnDoesNotAsync()
        {
            var world = await SeedAsync();
            var mine = await RequestCloseAsync(world);

            var own = await CaseDecisionRequestService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                world.Requester,
                TestLog.NoOp, localizers,
                new NullServiceChangeBus());

            await own.WithdrawAsync(new CaseDecisionRequestWithdrawDto { Id = mine.Id, Reason = "mistake" });

            await using (var dbContext = Fixture.GetDbContext())
            {
                (await dbContext.UserNotification.CountAsync(w => w.TenantRegistryId == world.Tenant)).Should().Be(0);
            }

            var other = await SeedAsync();
            var theirs = await RequestCloseAsync(other);

            var admin = await CaseDecisionRequestService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                other.Administrator,
                TestLog.NoOp, localizers,
                new NullServiceChangeBus());

            await admin.WithdrawAsync(new CaseDecisionRequestWithdrawDto { Id = theirs.Id, Reason = "wrong queue" });

            (await NoticeAsync(other, CaseDecisionState.Withdrawn))["detail"]!.Value<string>()
                .Should().Be("wrong queue");
        }

        private async Task<JObject> NoticeAsync(GovernedDecisionWorld world, CaseDecisionState state)
        {
            await using var dbContext = Fixture.GetDbContext();

            var rows = await dbContext.UserNotification
                .Where(w => w.TenantRegistryId == world.Tenant && w.KindId == (short)NotificationKind.DecisionSettled)
                .ToListAsync();

            var row = rows.Should().ContainSingle(r => r.DedupeKey.EndsWith($":{(int)state}")).Subject;

            row.RecipientUser.Should().Be(world.Requester);
            row.CaseId.Should().Be(world.CaseId);

            return JObject.Parse(row.ArgumentsJson);
        }

        private async Task<long> RunningInstanceAsync(GovernedDecisionWorld world, short policy,
            Guid? bindingStatus = null)
        {
            await using var dbContext = Fixture.GetDbContext();

            int? bindingId = null;

            if (bindingStatus is not null)
            {
                bindingId = await dbContext.InsertWithInt32IdentityAsync(new ProcessBinding
                {
                    Guid = Guid.NewGuid(),
                    TenantRegistryId = world.Tenant,
                    EntityKindId = (short)ProcessBindingEntityKind.Status,
                    EntityGuid = bindingStatus.Value,
                    DefinitionKey = ProcessKey,
                    ModeId = 1,
                    DecisionKindId = 0,
                    CompletionPolicyId = policy,
                    Enabled = true,
                    VariableMappingJson = "{}"
                });
            }

            var hookId = await dbContext.InsertWithInt32IdentityAsync(new ProcessHook
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = world.Tenant,
                Name = $"policy-{Guid.NewGuid():N}"[..20],
                EventKindId = (short)ProcessEventKind.CaseCreated,
                ModeId = 1,
                DefinitionKey = ProcessKey,
                Enabled = true,
                DedupePerBusinessKey = false,
                MaxStartsPerMinute = 100,
                MaxConcurrentInstances = 100,
                BindingId = bindingId,
                CompletionPolicyId = policy
            });

            var engineId = $"policy-engine-{Guid.NewGuid():N}";

            engine.Instances.Add(new ProcessInstanceSummary(engineId, ProcessKey, world.CaseId.ToString(),
                new ProcessTenantMapper().ToEngineTenantId(world.Tenant), "ACTIVE", DateTimeOffset.UtcNow, null, null));

            var version = await dbContext.ProcessDefinitionVersion
                // ReSharper disable once AccessToDisposedClosure
                .Where(w => dbContext.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                                 && d.TenantRegistryId == world.Tenant))
                .Select(s => s.Id).FirstAsync();

            return await dbContext.InsertWithInt64IdentityAsync(new ProcessInstance
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = world.Tenant,
                DefinitionKey = ProcessKey,
                DefinitionVersionId = version,
                BusinessKey = world.CaseId.ToString(),
                DedupKey = $"policy:{Guid.NewGuid():N}",
                EngineInstanceId = engineId,
                StartedUser = world.Requester,
                HookId = hookId,
                CreatedDate = DateTime.UtcNow,
                StateId = 1
            });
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

        private static Jube.Dto.Repository.Case.CaseDto StatusModel(GovernedDecisionWorld world, Guid status)
        {
            var model = CloseModel(world);

            model.ClosedStatusId = 0;
            model.CaseWorkflowStatusGuid = status;

            return model;
        }
    }
}