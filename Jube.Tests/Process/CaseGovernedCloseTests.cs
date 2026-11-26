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
using System.IO;
using System.Net.Http;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Dto.Repository.Case;
using Jube.Dto.Repository.CaseDecisionRequest;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Process;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Process.Fluxnova;
using Jube.Process.Fluxnova.Models;
using Jube.Process.Guard;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Exceptions.Repository.Case;
using Jube.Service.Process;
using Jube.Service.Process.Models;
using Jube.Service.Reactivity;
using Jube.Service.Repository.Case;
using Jube.Service.Repository.CaseDecisionRequest;
using Jube.Service.Repository.ProcessBinding;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;
using EngineJsonSerializationHelper = Jube.Engine.Helpers.JsonSerializationHelper;
using JubeDynamicEnvironment = Jube.DynamicEnvironment.DynamicEnvironment;
using RequestRow = Jube.Data.Poco.CaseDecisionRequest;
using DtoValidationException = Jube.Service.Exceptions.Repository.Process.DtoValidationException;


namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseGovernedCloseTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {

        [Fact]
        public async Task ACloseWithNoBindingStillClosesTheCaseAtOnceAsync()
        {
            var world = await SeedAsync(bind: false);

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);
            engine.Starts.Should().BeEmpty();
            (await RequestsAsync(world)).Should().BeEmpty();
        }

        [Fact]
        public async Task ABoundCloseStoresARequestStartsTheProcessAndLeavesTheCaseOpenAsync()
        {
            var world = await SeedAsync();

            var thrown = await Record.ExceptionAsync(async () =>
                await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world)));

            var pending = thrown.Should().BeOfType<DecisionPendingException>().Subject;

            pending.Kind.Should().Be((int)CaseDecisionKind.Close);

            var read = await ReadCaseAsync(world);

            read.ClosedStatusId.Should().Be(0, "nothing is applied until the process decides");
            read.ClosedUser.Should().BeNull();

            var request = (await RequestsAsync(world)).Should().ContainSingle().Subject;

            request.Id.Should().Be(pending.RequestId);
            request.StateId.Should().Be((short)CaseDecisionState.Pending);
            request.Requester.Should().Be(world.Requester);
            request.ProcessInstanceId.Should().NotBeNull();
            JObject.Parse(request.PayloadJson)["ClosedStatusId"]!.Value<int>().Should().Be(3);

            var start = engine.Starts.Should().ContainSingle().Subject;

            start.DefinitionKey.Should().Be(ProcessKey);
            start.BusinessKey.Should().Be(world.CaseId.ToString());
            start.Variables["requestId"].Raw.Should().Be(request.Id.ToString());
            start.Variables["decision"].Raw.Should().Be("close");
            start.Variables["jubeInitiator"].Raw.Should().Be(world.Requester);
        }

        [Fact]
        public async Task ASecondCloseWhileOneIsPendingReportsTheSameRequestAndStartsNothingAsync()
        {
            var world = await SeedAsync();
            var service = await CaseServiceAsync(world.Requester);

            var first = (await Record.ExceptionAsync(() => service.UpdateAsync(CloseModel(world))))
                .Should().BeOfType<DecisionPendingException>().Subject;

            var second = (await Record.ExceptionAsync(() => service.UpdateAsync(CloseModel(world))))
                .Should().BeOfType<DecisionPendingException>().Subject;

            second.RequestId.Should().Be(first.RequestId);
            engine.Starts.Should().ContainSingle();
            (await RequestsAsync(world)).Should().ContainSingle();
        }

        [Fact]
        public async Task WithNoEngineACloseIsRefusedAndNothingIsStoredOrChangedAsync()
        {
            var world = await SeedAsync();

            ProcessServiceRegistry.Clear();

            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                .Should().BeOfType<DecisionGateUnavailableException>();

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);
            (await RequestsAsync(world)).Should().BeEmpty();
        }

        [Fact]
        public async Task WhenTheProcessWillNotStartTheCloseIsRefusedAndTheRequestIsMarkedFailedAsync()
        {
            var world = await SeedAsync();

            engine.StartFailure = new InvalidOperationException("engine down");

            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                .Should().BeOfType<DecisionGateUnavailableException>();

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);

            var request = (await RequestsAsync(world)).Should().ContainSingle().Subject;

            request.StateId.Should().Be((short)CaseDecisionState.Failed);
            request.ErrorCode.Should().Be("start_failed");

            engine.StartFailure = null;

            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                .Should().BeOfType<DecisionPendingException>("a failed request no longer blocks a new one");
        }

        [Fact]
        public async Task ARequestAbandonedWhileTheProcessWasStartingIsMarkedFailedAndDoesNotBlockANewOneAsync()
        {
            var world = await SeedAsync();

            engine.StartFailure = new OperationCanceledException();

            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                .Should().BeAssignableTo<OperationCanceledException>();

            var request = (await RequestsAsync(world)).Should().ContainSingle().Subject;

            request.StateId.Should().Be((short)CaseDecisionState.Failed);
            request.ErrorCode.Should().Be("start_cancelled");

            engine.StartFailure = null;

            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                .Should().BeOfType<DecisionPendingException>("an abandoned request no longer blocks a new one");
        }

        [Fact]
        public async Task OnlyTheCloseIsGatedSoOtherChangesToABoundCaseStillWorkAsync()
        {
            var world = await SeedAsync();
            var model = CloseModel(world);

            model.ClosedStatusId = 0;
            model.Rating = 2;

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(model);

            (await ReadCaseAsync(world)).Rating.Should().Be(2);
            engine.Starts.Should().BeEmpty();
        }

        [Fact]
        public async Task AProcessStepThatClosesACaseIsGatedLikeEveryOtherCallerAsync()
        {
            var world = await SeedAsync();

            var executor = new ServiceOperationStepExecutor(() => Fixture.GetDbContext(),
                new ServiceAgentServiceProvider(TestLog.NoOp, localizers, new NullServiceChangeBus(), null,
                    new JubeDynamicEnvironment()),
                Fixture.ConnectionString, TestLog.NoOp,
                new Dictionary<string, string> { ["jube.case.close"] = "CaseUpdate" });

            var task = new ExternalTask("t", "jube.case.close", "w", "A", "ai", "ex", "pi-other", "other", "bk",
                new ProcessTenantMapper().ToEngineTenantId(world.Tenant), null, null,
                new Dictionary<string, ProcessVariable>
                {
                    ["model"] = ProcessVariable.Json(JsonConvert.SerializeObject(CloseModel(world)))
                });

            var outcome = await executor.ExecuteAsync(
                new StepContext(world.Tenant, task, new ProcessIdentity(world.Requester, world.Tenant, _ => true),
                    null, world.Requester), CancellationToken.None);

            outcome.Kind.Should().Be(StepOutcomeKind.BpmnError);
            outcome.Code.Should().Be(ProcessErrorCodes.StepRefused);
            outcome.Message.Should().Contain("waiting for review");
            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);
        }

        [Fact]
        public async Task ApplyNeedsAnApproverWhoIsNotTheRequesterAndLeavesTheRequestPendingAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            var none = await ApplyAsync(world, request);

            none.Kind.Should().Be(StepOutcomeKind.BpmnError);
            none.Code.Should().Be(ProcessErrorCodes.DecisionNotApproved);

            await CompleteTaskAsync(world, request, world.Requester);

            (await ApplyAsync(world, request)).Code.Should().Be(ProcessErrorCodes.DecisionNotApproved,
                "approving your own request does not count");

            await CompleteTaskAsync(world, request, world.NoPermission);

            (await ApplyAsync(world, request)).Code.Should().Be(ProcessErrorCodes.DecisionNotApproved,
                "an approver must hold the case permission");

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);
            (await RequestsAsync(world)).Single().StateId.Should().Be((short)CaseDecisionState.Pending);
        }

        [Fact]
        public async Task ApplyByAnApprovedProcessClosesTheCaseAsTheRequesterAndMarksTheRequestAppliedAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await CompleteTaskAsync(world, request, world.Approver);

            var outcome = await ApplyAsync(world, request);

            outcome.Kind.Should().Be(StepOutcomeKind.Completed);
            outcome.Variables["requestState"].Should().Be("applied");

            var read = await ReadCaseAsync(world);

            read.ClosedStatusId.Should().Be(3);
            read.ClosedUser.Should().Be(world.Requester);

            var settled = (await RequestsAsync(world)).Single();

            settled.StateId.Should().Be((short)CaseDecisionState.Applied);
            settled.DecidedUser.Should().Be(world.Approver);

            (await ApplyAsync(world, request)).Kind.Should().Be(StepOutcomeKind.Completed,
                "a redelivered step finds the request already applied and does nothing more");
        }

        [Fact]
        public async Task ADiagramCanRaiseTheNumberOfApproversButNeverLowerTheMinimumAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await CompleteTaskAsync(world, request, world.Approver);

            var two = await ApplyAsync(world, request, new Dictionary<string, ProcessVariable>
            {
                ["requiredApprovers"] = ProcessVariable.Integer(2)
            });

            two.Code.Should().Be(ProcessErrorCodes.DecisionNotApproved);

            var zero = await ApplyAsync(world, request, new Dictionary<string, ProcessVariable>
            {
                ["requiredApprovers"] = ProcessVariable.Integer(0)
            });

            zero.Kind.Should().Be(StepOutcomeKind.Completed, "one approval is the floor, and one was recorded");
        }

        [Fact]
        public async Task ACaseThatChangedAfterTheRequestFailsTheRequestNotTheCaseAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await CompleteTaskAsync(world, request, world.Approver);

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.Case.Where(w => w.Id == world.CaseId)
                    .Set(s => s.ClosedStatusId, (byte?)1).UpdateAsync();
            }

            var outcome = await ApplyAsync(world, request);

            outcome.Code.Should().Be(ProcessErrorCodes.DecisionStale);
            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(1, "the case is exactly as the other change left it");

            var settled = (await RequestsAsync(world)).Single();

            settled.StateId.Should().Be((short)CaseDecisionState.Failed);
            settled.ErrorCode.Should().Be(ProcessErrorCodes.DecisionStale);
        }

        [Fact]
        public async Task ARejectedRequestLeavesTheCaseOpenWithTheReasonRecordedAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await CompleteTaskAsync(world, request, world.Approver);

            var outcome = await DecideAsync(world, request, ProcessTopicCatalogue.DecisionReject,
                new Dictionary<string, ProcessVariable> { ["reason"] = ProcessVariable.Text("Needs more evidence") });

            outcome.Kind.Should().Be(StepOutcomeKind.Completed);
            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);

            var settled = (await RequestsAsync(world)).Single();

            settled.StateId.Should().Be((short)CaseDecisionState.Rejected);
            settled.DecisionReason.Should().Be("Needs more evidence");
            settled.DecidedUser.Should().Be(world.Approver);

            (await DecideAsync(world, request, ProcessTopicCatalogue.DecisionApply, null)).Code
                .Should().Be(ProcessErrorCodes.DecisionNotPending, "a settled request cannot be applied");
        }

        [Fact]
        public async Task AStepCannotActOnARequestThatBelongsToAnotherProcessInstanceAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await CompleteTaskAsync(world, request, world.Approver);

            var outcome = await ApplyAsync(world, request, null, "engine-of-another-process");

            outcome.Code.Should().Be(ProcessErrorCodes.StepRefused);
            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);
        }

        [Fact]
        public async Task WithdrawingARequestCancelsItsProcessInstanceAndNothingCanApplyItAfterwardsAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await CompleteTaskAsync(world, request, world.Approver);

            var service = await CaseDecisionRequestService.CreateAsync(Track(Fixture.GetApplicationDbContext()), world.Requester,
                TestLog.NoOp, localizers,
                new NullServiceChangeBus());

            var withdrawn = await service.WithdrawAsync(new CaseDecisionRequestWithdrawDto
            {
                Id = request.Id,
                Reason = "wrong case"
            });

            withdrawn.State.Should().Be((int)CaseDecisionState.Withdrawn);
            var cancelled = engine.Cancellations.Should().ContainSingle().Subject;

            cancelled.InstanceId.Should().Be("engine-1");
            cancelled.Reason.Should().Be("wrong case");

            (await ApplyAsync(world, request)).Code.Should().Be(ProcessErrorCodes.DecisionNotPending);
            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);
        }

        [Fact]
        public async Task AWithdrawalThatArrivesWhileTheApplyIsRunningWaitsForItAndIsRefusedAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await CompleteTaskAsync(world, request, world.Approver);

            await using var holder = Track(Fixture.GetDbContext());
            await holder.BeginTransactionAsync();
            await holder.ExecuteAsync($"SELECT \"Id\" FROM \"Case\" WHERE \"Id\" = {world.CaseId} FOR UPDATE");

            var apply = Task.Run(() => ApplyAsync(world, request));

            await WaitForLockWaitersAsync(1);

            var service = await CaseDecisionRequestService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                world.Requester, TestLog.NoOp, localizers, new NullServiceChangeBus());
            var withdraw = Task.Run(() => Record.ExceptionAsync(() => service.WithdrawAsync(
                new CaseDecisionRequestWithdrawDto { Id = request.Id, Reason = "too late" })));

            await WaitForLockWaitersAsync(2);

            await holder.CommitTransactionAsync();

            var outcome = await apply;
            var refusal = await withdraw;

            outcome.Kind.Should().Be(StepOutcomeKind.Completed);
            refusal.Should().BeOfType<Jube.Service.Exceptions.Repository.CaseDecisionRequest.ConflictException>();
            (await RequestsAsync(world)).Single().StateId.Should().Be((short)CaseDecisionState.Applied);
            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);
            engine.Cancellations.Should().BeEmpty();
        }

        [Fact]
        public async Task AnApplyThatMeetsAnExpiredRequestDoesNotApplyItAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await CompleteTaskAsync(world, request, world.Approver);

            await using (var dbContext = Fixture.GetDbContext())
            {
                await new CaseDecisionRequestRepository(dbContext, "decision-sweeper")
                    .TransitionAsync(request.Id, CaseDecisionState.Expired, "decision-sweeper",
                        "No decision was made in time.", null);
            }

            (await ApplyAsync(world, request)).Code.Should().Be(ProcessErrorCodes.DecisionNotPending);
            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);
            (await RequestsAsync(world)).Single().StateId.Should().Be((short)CaseDecisionState.Expired);
        }

        private async Task WaitForLockWaitersAsync(int count)
        {
            await using var observer = Track(Fixture.GetDbContext());

            for (var attempt = 0; attempt < 100; attempt++)
            {
                var waiting = (await observer.QueryToListAsync<long>(
                    "SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() " +
                    "AND wait_event_type = 'Lock' AND pid <> pg_backend_pid()")).Single();

                if (waiting >= count)
                {
                    return;
                }

                await Task.Delay(100);
            }

            throw new TimeoutException($"Fewer than {count} sessions were waiting on a lock.");
        }

        [Fact]
        public async Task ACloseBindingNeedsAnApprovedProcessThatCanApplyAndIsNotMixedUpWithStartBindingsAsync()
        {
            var world = await SeedAsync(bind: false);
            var service = await BindingServiceAsync(world.Administrator);

            ProcessBindingDto Dto(string key, int mode = 2) => new()
            {
                EntityKind = (int)ProcessBindingEntityKind.Workflow,
                EntityGuid = world.WorkflowGuid,
                DefinitionKey = key,
                Mode = mode,
                DecisionKindId = 1,
                Enabled = true
            };

            (await Record.ExceptionAsync(() => service.SaveAsync(Dto(ProcessKey, 1))))
                .Should().BeOfType<DtoValidationException>().Which.Message.Should().Contain("Mode 2");

            await SeedProcessAsync(world.Tenant, "no-apply", ["jube.case.close"]);

            (await Record.ExceptionAsync(() => service.SaveAsync(Dto("no-apply"))))
                .Should().BeOfType<DtoValidationException>().Which.Message.Should().Contain("jube.decision.apply");

            (await Record.ExceptionAsync(() => service.SaveAsync(Dto("missing"))))
                .Should().BeOfType<DtoValidationException>();

            var saved = await service.SaveAsync(Dto(ProcessKey));

            saved.EntityName.Should().Contain("DecWorkflow");
            saved.Mode.Should().Be(2);

            await using var dbContext = Fixture.GetDbContext();

            (await dbContext.ProcessHook.Where(w => w.TenantRegistryId == world.Tenant).CountAsync()).Should().Be(0,
                "a deciding binding has no hook: it is consulted when a case is closed");

            (await Record.ExceptionAsync(() => service.SaveAsync(new ProcessBindingDto
            {
                EntityKind = (int)ProcessBindingEntityKind.Status,
                EntityGuid = world.StatusGuid,
                DefinitionKey = ProcessKey,
                Mode = 2,
                DecisionKindId = 1,
                Enabled = true
            }))).Should().BeOfType<DtoValidationException>().Which.Message.Should().Contain("Decision");
        }

        [Fact]
        public async Task ADisabledCloseBindingDoesNotGateAsync()
        {
            var world = await SeedAsync();

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.ProcessBinding.Where(w => w.TenantRegistryId == world.Tenant)
                    .Set(s => s.Enabled, false).UpdateAsync();
            }

            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3);
            engine.Starts.Should().BeEmpty();
        }

        [Fact]
        public async Task ARequestsDetailCarriesItsDiagramItsStepsAndWhoReviewedItAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await CompleteTaskAsync(world, request, world.Approver);

            engine.Activities.Add(new ActivityHistoryItem("review", "Review", "userTask", false, DateTimeOffset.UtcNow,
                null, null, null));

            var service = await CaseDecisionRequestService.CreateAsync(Track(Fixture.GetApplicationDbContext()), world.Requester,
                TestLog.NoOp, localizers,
                new NullServiceChangeBus());

            var detail = await service.GetDetailAsync(request.Id);

            detail.Request.Id.Should().Be(request.Id);
            detail.DefinitionKey.Should().Be(ProcessKey);
            detail.DiagramXml.Should().Be("<x/>");
            detail.Reviewers.Should().ContainSingle().Which.User.Should().Be(world.Approver);
            detail.Activities.Should().ContainSingle().Which.ActivityId.Should().Be("review");
            detail.EngineReachable.Should().BeTrue();

            ProcessServiceRegistry.Clear();

            var without = await service.GetDetailAsync(request.Id);

            without.EngineReachable.Should().BeFalse("the engine was not available to ask");
            without.Activities.Should().BeEmpty();
            without.DiagramXml.Should().Be("<x/>", "the picture still shows without progress");
            without.Reviewers.Should().ContainSingle();
        }

        [Fact]
        public async Task ARequestWhoseProcessNeverStartedHasADetailWithNoDiagramAndOnlyCaseViewersSeeItAsync()
        {
            var world = await SeedAsync();

            engine.StartFailure = new InvalidOperationException("engine down");

            await Record.ExceptionAsync(async () =>
                await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world)));

            var id = (await RequestsAsync(world)).Single().Id;

            var detail = await (await CaseDecisionRequestService.CreateAsync(Track(Fixture.GetApplicationDbContext()),
                world.Requester, TestLog.NoOp, localizers,
                new NullServiceChangeBus())).GetDetailAsync(id);

            detail.Request.State.Should().Be((int)CaseDecisionState.Failed);
            detail.DefinitionKey.Should().BeNull();
            detail.DiagramXml.Should().BeNull();

            var other = await CaseDecisionRequestService.CreateAsync(Track(Fixture.GetApplicationDbContext()), world.NoPermission,
                TestLog.NoOp, localizers,
                new NullServiceChangeBus());

            (await Record.ExceptionAsync(() => other.GetDetailAsync(id))).Should().NotBeNull(
                "a person without the case permission cannot read it");
        }

        [FactIfEngine]
        public async Task ARealEngineRunsTheReviewAndTheApprovedCloseIsAppliedByTheWorkerAsync()
        {
            var (world, request, instance) = await StartRealAsync();

            await CompleteReviewAsync(world, request, instance, world.Approver);
            await RunWorkerUntilAsync(world, () => StateAsync(world, CaseDecisionState.Applied));

            var read = await ReadCaseAsync(world);

            read.ClosedStatusId.Should().Be(3);
            read.ClosedUser.Should().Be(world.Requester);
            (await RequestsAsync(world)).Single().DecidedUser.Should().Be(world.Approver);
        }

        [FactIfEngine]
        public async Task ARealEngineRoutesAnUnapprovedApplyDownTheDiagramsErrorPathAndLeavesTheCaseOpenAsync()
        {
            var (world, request, instance) = await StartRealAsync();

            await CompleteReviewAsync(world, request, instance, world.Requester);
            await RunWorkerUntilAsync(world, () => EndedAsync(world));

            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(0);
            (await RequestsAsync(world)).Single().StateId.Should().Be((short)CaseDecisionState.Pending);
            (await IncidentsAsync(instance)).Should().BeEmpty("a modelled error is caught by the boundary, not an incident");
        }

        [FactIfEngine]
        public async Task ARealEngineInstanceIsCancelledWhenTheRequestIsWithdrawnAsync()
        {
            var (world, request, instance) = await StartRealAsync();

            await (await CaseDecisionRequestService.CreateAsync(Track(Fixture.GetApplicationDbContext()), world.Requester,
                TestLog.NoOp, localizers,
                new NullServiceChangeBus())).WithdrawAsync(new CaseDecisionRequestWithdrawDto
                {
                    Id = request.Id,
                    Reason = "wrong case"
                });

            (await EndedAsync(world)).Should().BeTrue("the engine instance was cancelled");
            (await RequestsAsync(world)).Single().StateId.Should().Be((short)CaseDecisionState.Withdrawn);
        }

        private (FluxnovaProcessEngine Engine, FluxnovaExternalTaskSource Tasks) Real()
        {
            var options = new FluxnovaOptions
            {
                BaseUri = new Uri(Environment.GetEnvironmentVariable(FactIfEngineAttribute.UrlVariable)!),
                Username = Environment.GetEnvironmentVariable(FactIfEngineAttribute.UserVariable) ?? "jubesvc",
                Password = Environment.GetEnvironmentVariable(FactIfEngineAttribute.PasswordVariable)!
            };

            var client = new FluxnovaClient(new HttpClient { Timeout = Timeout.InfiniteTimeSpan }, options,
                TimeProvider.System);

            return (new FluxnovaProcessEngine(client, new ProcessTenantMapper()),
                new FluxnovaExternalTaskSource(client, options));
        }

        private async Task<(GovernedDecisionWorld World, RequestRow Request, string Instance)> StartRealAsync()
        {
            var (real, _) = Real();
            var guard = new ProcessDefinitionGuard();

            ProcessServiceRegistry.Register(real, new ProcessTenantMapper(), guard);

            var world = await SeedAsync(bind: false);

            var inspected = guard.Inspect(ProcessDocuments.Bpmn(ProcessDocuments.Process(
                "<bpmn:startEvent id=\"s\"/>"
                + "<bpmn:userTask id=\"review\" camunda:candidateGroups=\"approvers\"/>"
                + "<bpmn:serviceTask id=\"apply\" camunda:type=\"external\" camunda:topic=\"jube.decision.apply\"/>"
                + "<bpmn:boundaryEvent id=\"b\" attachedToRef=\"apply\"><bpmn:errorEventDefinition/></bpmn:boundaryEvent>"
                + "<bpmn:endEvent id=\"done\"/><bpmn:endEvent id=\"failed\"/>"
                + "<bpmn:sequenceFlow id=\"f1\" sourceRef=\"s\" targetRef=\"review\"/>"
                + "<bpmn:sequenceFlow id=\"f2\" sourceRef=\"review\" targetRef=\"apply\"/>"
                + "<bpmn:sequenceFlow id=\"f3\" sourceRef=\"apply\" targetRef=\"done\"/>"
                + "<bpmn:sequenceFlow id=\"f4\" sourceRef=\"b\" targetRef=\"failed\"/>", ProcessKey),
                "Close review", world.Tenant));

            inspected.IsAccepted.Should().BeTrue(string.Join("; ", inspected.Findings.Select(f => f.Message)));

            await real.DeployAsync(inspected.Definition!);

            await (await BindingServiceAsync(world.Administrator)).SaveAsync(new ProcessBindingDto
            {
                EntityKind = (int)ProcessBindingEntityKind.Workflow,
                EntityGuid = world.WorkflowGuid,
                DefinitionKey = ProcessKey,
                Mode = 2,
                DecisionKindId = 1,
                Enabled = true
            });

            (await Record.ExceptionAsync(async () =>
                    await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                .Should().BeOfType<DecisionPendingException>();

            var request = (await RequestsAsync(world)).Single();

            await using var dbContext = Fixture.GetDbContext();

            var instance = await dbContext.ProcessInstance.Where(w => w.Id == request.ProcessInstanceId)
                .Select(s => s.EngineInstanceId).FirstAsync();

            instance.Should().NotBeNullOrEmpty();

            return (world, request, instance!);
        }

        private async Task CompleteReviewAsync(GovernedDecisionWorld world, RequestRow request, string instance, string user)
        {
            var (real, _) = Real();
            var tenantId = new ProcessTenantMapper().ToEngineTenantId(world.Tenant);

            var task = (await real.ListTasksAsync(tenantId, ["approvers"], world.CaseId.ToString(), 10))
                .Should().ContainSingle().Subject;

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.InsertAsync(new ProcessTaskCompletion
                {
                    TenantRegistryId = world.Tenant,
                    EngineTaskId = task.Id,
                    ProcessInstanceId = instance,
                    CompletedUser = user,
                    StartedDate = DateTime.UtcNow
                });
            }

            await real.CompleteTaskAsync(task.Id, null);
        }

        private async Task RunWorkerUntilAsync(GovernedDecisionWorld world, Func<Task<bool>> done)
        {
            var (_, source) = Real();
            Func<DbContext> factory = () => Fixture.GetDbContext();

            var worker = new ProcessStepWorker(factory, source, new ProcessTenantMapper(),
                new ProcessIdentityResolver(factory, TestLog.NoOp),
                [
                    new DecisionStepExecutor(factory,
                        new ServiceAgentServiceProvider(TestLog.NoOp, localizers, new NullServiceChangeBus(), null,
                            TestDynamicEnvironment.Create(new Dictionary<string, string>
                            {
                                ["ConnectionString"] = Fixture.ConnectionString
                            })), TestLog.NoOp)
                ],
                new ProcessWorkerOptions { LongPoll = TimeSpan.FromMilliseconds(500) }, TestLog.NoOp);

            for (var attempt = 0; attempt < 30 && !await done(); attempt++)
            {
                await worker.RunOnceAsync();
                await Task.Delay(200);
            }

            (await done()).Should().BeTrue("the worker should have handled the step");
        }

        private async Task<bool> StateAsync(GovernedDecisionWorld world, CaseDecisionState state)
        {
            return (await RequestsAsync(world)).Single().StateId == (short)state;
        }

        private async Task<bool> EndedAsync(GovernedDecisionWorld world)
        {
            var tenantId = new ProcessTenantMapper().ToEngineTenantId(world.Tenant);
            var found = await Real().Engine.FindInstancesAsync(tenantId, world.CaseId.ToString(), null, 10);

            return found.Count > 0 && found.All(i => i.State != "ACTIVE");
        }

        private Task<IReadOnlyList<ProcessIncident>> IncidentsAsync(string instance)
        {
            return Real().Engine.GetIncidentsAsync(instance);
        }
    }
}
