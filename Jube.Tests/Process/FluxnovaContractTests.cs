/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Process;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Models;
using Jube.Process.Fluxnova;
using Jube.Process.Fluxnova.Models;
using Jube.Process.Guard;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "ProcessContract")]
    public sealed class FluxnovaContractTests
    {
        private static readonly Random random = new();
        private static readonly ProcessTenantMapper mapper = new();
        private static readonly ProcessDefinitionGuard guard = new();

        private static (FluxnovaProcessEngine Engine, FluxnovaExternalTaskSource Tasks) Connect()
        {
            var options = new FluxnovaOptions
            {
                BaseUri = new Uri(Environment.GetEnvironmentVariable(FactIfEngineAttribute.UrlVariable)!),
                Username = Environment.GetEnvironmentVariable(FactIfEngineAttribute.UserVariable) ?? "jubesvc",
                Password = Environment.GetEnvironmentVariable(FactIfEngineAttribute.PasswordVariable)!
            };

            // codeql[cs/local-not-disposed]
            var client = new FluxnovaClient(new HttpClient { Timeout = Timeout.InfiniteTimeSpan }, options,
                TimeProvider.System);

            return (new FluxnovaProcessEngine(client, mapper), new FluxnovaExternalTaskSource(client, options));
        }

        private static int NewTenant()
        {
            return 900_000 + random.Next(90_000);
        }

        private static async Task<string> DeployPlainAsync(FluxnovaProcessEngine engine, int tenant, string topic)
        {
            var result = guard.Inspect(ProcessDocuments.Bpmn(ProcessDocuments.Plain(topic, "contract"),
                "Contract", tenant));

            result.IsAccepted.Should().BeTrue();

            var deployed = await engine.DeployAsync(result.Definition!);

            deployed.Definitions.Should().ContainSingle(d => d.Key == "contract");

            return mapper.ToEngineTenantId(tenant);
        }

        private static Task<ProcessInstanceRef> StartAsync(
            FluxnovaProcessEngine engine, string tenantId, string businessKey)
        {
            return engine.StartAsync(new StartProcessRequest(tenantId, "contract", businessKey,
                new Dictionary<string, ProcessVariable> { ["amount"] = ProcessVariable.Integer(250) }));
        }

        private static ExternalTaskFetchRequest Fetch(
            string workerId, string topic, TimeSpan lockFor, params string[] tenants)
        {
            return new ExternalTaskFetchRequest(workerId, 5, TimeSpan.FromSeconds(1),
                [new ExternalTaskTopic(topic, lockFor, tenants, ["amount"])]);
        }

        [FactIfEngine]
        public async Task TheEngineIsReachableAndItRefusesUnauthenticatedCallsAsync()
        {
            var (engine, _) = Connect();

            var health = await engine.CheckHealthAsync();

            health.Reachable.Should().BeTrue();
            health.Authenticated.Should().BeTrue();

            // ReSharper disable once ShortLivedHttpClient
            using var anonymous = new HttpClient();

            var response = await anonymous.GetAsync(
                Environment.GetEnvironmentVariable(FactIfEngineAttribute.UrlVariable)!.TrimEnd('/') +
                "/process-definition");

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [FactIfEngine]
        public async Task ADefinitionDeploysStartsAndLeavesReadableHistoryAsync()
        {
            var (engine, _) = Connect();
            var tenant = NewTenant();
            var tenantId = await DeployPlainAsync(engine, tenant, "jube.step.contract");

            var definitions = await engine.ListDefinitionsAsync(tenantId, "contract");
            definitions.Should().ContainSingle().Which.Version.Should().BeGreaterThan(0);

            (await engine.GetDefinitionXmlAsync(definitions[0].DefinitionId)).Should().Contain("jube.step.contract");

            var businessKey = "case-" + Guid.NewGuid().ToString("N")[..8];
            var instance = await StartAsync(engine, tenantId, businessKey);

            instance.BusinessKey.Should().Be(businessKey);
            instance.TenantId.Should().Be(tenantId);

            var found = await engine.FindInstancesAsync(tenantId, businessKey, null, 10);
            found.Should().ContainSingle().Which.State.Should().Be("ACTIVE");

            var activities = await engine.GetActivityHistoryAsync(instance.Id);
            activities.Select(a => a.ActivityType).Should().Contain("serviceTask");
            activities.First().StartTime.Should().NotBeNull();
        }

        [FactIfEngine]
        public async Task AnErasedInstanceLeavesNoHistoryOrVariablesAndAnotherTenantsCannotEraseItAsync()
        {
            var (engine, _) = Connect();
            var tenant = NewTenant();
            var tenantId = await DeployPlainAsync(engine, tenant, "jube.step.contract");
            var businessKey = "case-" + Guid.NewGuid().ToString("N")[..8];
            var instance = await StartAsync(engine, tenantId, businessKey);

            (await engine.GetVariablesAsync(instance.Id, 10)).Should().ContainKey("amount");

            var erasedByAnother = await engine.EraseInstancesAsync(mapper.ToEngineTenantId(NewTenant()), [instance.Id]);

            erasedByAnother.Should().Be(0);
            (await engine.FindInstancesAsync(tenantId, businessKey, null, 10)).Should().ContainSingle();

            var erased = await engine.EraseInstancesAsync(tenantId, [instance.Id, "no-such-instance"]);

            erased.Should().Be(1);
            (await engine.FindInstancesAsync(tenantId, businessKey, null, 10)).Should().BeEmpty();
            (await engine.GetVariablesAsync(instance.Id, 10)).Should().BeEmpty();
            (await engine.GetActivityHistoryAsync(instance.Id)).Should().BeEmpty();

            (await engine.EraseInstancesAsync(tenantId, [instance.Id])).Should().Be(0);
        }

        [FactIfEngine]
        public async Task ACancelledInstanceStopsBeingActiveAndCancellingAgainIsHarmlessAsync()
        {
            var (engine, _) = Connect();
            var tenantId = await DeployPlainAsync(engine, NewTenant(), "jube.step.contract");
            var businessKey = "case-" + Guid.NewGuid().ToString("N")[..8];
            var instance = await StartAsync(engine, tenantId, businessKey);

            (await engine.FindInstancesAsync(tenantId, businessKey, null, 10)).Should().ContainSingle()
                .Which.State.Should().Be("ACTIVE");

            await engine.CancelInstanceAsync(instance.Id, "withdrawn");

            (await engine.FindInstancesAsync(tenantId, businessKey, null, 10))
                .Should().NotContain(i => i.State == "ACTIVE");

            var again = () => engine.CancelInstanceAsync(instance.Id, "withdrawn");

            await again.Should().NotThrowAsync();
        }

        [FactIfEngine]
        public async Task ATenantsWorkerNeverSeesAnotherTenantsTaskAndCompletionIsIdempotentAsync()
        {
            var (engine, tasks) = Connect();
            const string topic = "jube.step.contract";
            var tenantA = await DeployPlainAsync(engine, NewTenant(), topic);
            var tenantB = mapper.ToEngineTenantId(NewTenant());

            var instance = await StartAsync(engine, tenantA, "case-" + Guid.NewGuid().ToString("N")[..8]);

            var other = await tasks.FetchAndLockAsync(Fetch("worker-b", topic, TimeSpan.FromSeconds(30), tenantB));
            other.Should().BeEmpty("a worker for one tenant must never be handed another tenant's work");

            var mine = await tasks.FetchAndLockAsync(Fetch("worker-a", topic, TimeSpan.FromSeconds(30), tenantA));
            var task = mine.Should().ContainSingle(t => t.ProcessInstanceId == instance.Id).Subject;

            task.TenantId.Should().Be(tenantA);
            task.Variables["amount"].Raw.Should().Be("250");

            (await tasks.ExtendLockAsync(task.Id, "worker-a", TimeSpan.FromMinutes(1)))
                .Should().Be(ExternalTaskCompletion.Completed);

            (await tasks.CompleteAsync(task.Id, "worker-b", null)).Should().Be(ExternalTaskCompletion.LeaseLost);
            (await tasks.CompleteAsync(task.Id, "worker-a", null)).Should().Be(ExternalTaskCompletion.Completed);
            (await tasks.CompleteAsync(task.Id, "worker-a", null)).Should().Be(ExternalTaskCompletion.AlreadyCompleted);

            var waiting = await engine.ListTasksAsync(tenantA, ["analysts"], null, 10);
            var human = waiting.Should().ContainSingle(t => t.ProcessInstanceId == instance.Id).Subject;

            await engine.ClaimTaskAsync(human.Id, "jube:alice");

            var again = async () => await engine.ClaimTaskAsync(human.Id, "jube:bob");
            await again.Should().ThrowAsync<ProcessEngineConflictException>();

            await engine.CompleteTaskAsync(human.Id, null);

            var finished = await engine.FindInstancesAsync(tenantA, instance.BusinessKey, null, 5);
            finished.Single().State.Should().Be("COMPLETED");
        }

        [FactIfEngine]
        public async Task AFailureToZeroRetriesRaisesAnIncidentThatHistoryCanReadAsync()
        {
            var (engine, tasks) = Connect();
            const string topic = "jube.step.contract";
            var tenantId = await DeployPlainAsync(engine, NewTenant(), topic);

            var instance = await StartAsync(engine, tenantId, "case-" + Guid.NewGuid().ToString("N")[..8]);

            var task = (await tasks.FetchAndLockAsync(Fetch("worker-a", topic, TimeSpan.FromSeconds(30), tenantId)))
                .Single(t => t.ProcessInstanceId == instance.Id);

            (await tasks.FailAsync(task.Id, "worker-a", "boom", "details", 0, TimeSpan.Zero))
                .Should().Be(ExternalTaskCompletion.Completed);

            var incidents = await engine.GetIncidentsAsync(instance.Id);

            incidents.Should().ContainSingle().Which.ExternalTaskId.Should().Be(task.Id);
            incidents[0].IncidentType.Should().Be("failedExternalTask");
        }

        [FactIfEngine]
        public async Task ResettingRetriesResolvesTheIncidentAndTheTaskIsOfferedAgainAsync()
        {
            var (engine, tasks) = Connect();
            const string topic = "jube.step.contract";
            var tenantId = await DeployPlainAsync(engine, NewTenant(), topic);
            var instance = await StartAsync(engine, tenantId, "case-" + Guid.NewGuid().ToString("N")[..8]);

            var task = (await tasks.FetchAndLockAsync(Fetch("worker-a", topic, TimeSpan.FromSeconds(30), tenantId)))
                .Single(t => t.ProcessInstanceId == instance.Id);

            await tasks.FailAsync(task.Id, "worker-a", "boom", null, 0, TimeSpan.Zero);

            (await engine.GetIncidentsAsync(instance.Id)).Should().ContainSingle().Which.Open.Should().BeTrue();

            await engine.SetExternalTaskRetriesAsync(task.Id, 3);

            (await engine.GetIncidentsAsync(instance.Id)).Should().ContainSingle().Which.Open.Should().BeFalse();

            var again = await tasks.FetchAndLockAsync(Fetch("worker-b", topic, TimeSpan.FromSeconds(30), tenantId));

            again.Should().Contain(t => t.Id == task.Id);
        }

        [FactIfEngine]
        public async Task LoadCountsRunningInstancesIncidentsAndTheTopicBacklogForTheTenantAsync()
        {
            var (engine, tasks) = Connect();
            const string topic = "jube.step.contract";
            var tenantId = await DeployPlainAsync(engine, NewTenant(), topic);
            var other = await DeployPlainAsync(engine, NewTenant(), topic);

            await StartAsync(engine, tenantId, "case-" + Guid.NewGuid().ToString("N")[..8]);
            await StartAsync(engine, tenantId, "case-" + Guid.NewGuid().ToString("N")[..8]);
            await StartAsync(engine, other, "case-" + Guid.NewGuid().ToString("N")[..8]);

            var before = await engine.GetLoadAsync(tenantId, [topic]);

            before.ActiveInstances.Should().Be(2, "the other tenant's instance is not counted");
            before.OpenIncidents.Should().Be(0);

            var backlog = before.Topics.Should().ContainSingle().Which;

            backlog.Waiting.Should().Be(2);
            backlog.Locked.Should().Be(0);
            backlog.OldestWaiting.Should().NotBeNull();

            var task = (await tasks.FetchAndLockAsync(Fetch("worker-a", topic, TimeSpan.FromSeconds(30), tenantId)))
                .First();

            var held = (await engine.GetLoadAsync(tenantId, [topic])).Topics.Single();

            held.Waiting.Should().Be(0, "the worker fetched both tasks in one batch");
            held.Locked.Should().Be(2);

            await tasks.FailAsync(task.Id, "worker-a", "boom", null, 0, TimeSpan.Zero);

            var failed = await engine.GetLoadAsync(tenantId, [topic]);

            failed.OpenIncidents.Should().Be(1);
            failed.Topics.Single().Waiting.Should().Be(0, "a task with no retries left is not waiting for a worker");
            failed.Topics.Single().Locked.Should().Be(1, "the other task is still held");
        }

        [FactIfEngine]
        public async Task AUserTaskIsListedForItsCandidateGroupAndTenantOnlyAndCompletesAsync()
        {
            var (engine, tasks) = Connect();
            const string topic = "jube.step.contract";
            var tenantId = await DeployPlainAsync(engine, NewTenant(), topic);
            var other = await DeployPlainAsync(engine, NewTenant(), topic);
            var businessKey = "case-" + Guid.NewGuid().ToString("N")[..8];
            var instance = await StartAsync(engine, tenantId, businessKey);
            await StartAsync(engine, other, "case-" + Guid.NewGuid().ToString("N")[..8]);

            var service = (await tasks.FetchAndLockAsync(Fetch("worker-a", topic, TimeSpan.FromSeconds(30), tenantId)))
                .Single(t => t.ProcessInstanceId == instance.Id);

            await tasks.CompleteAsync(service.Id, "worker-a", null);

            var listed = await engine.ListTasksAsync(tenantId, ["analysts"], null, 50);

            var task = listed.Should().ContainSingle().Which;

            task.ProcessInstanceId.Should().Be(instance.Id);
            task.TaskDefinitionKey.Should().Be("u");
            task.TenantId.Should().Be(tenantId);

            (await engine.ListTasksAsync(tenantId, ["somebody-else"], null, 50)).Should().BeEmpty();

            await engine.CompleteTaskAsync(task.Id, new Dictionary<string, ProcessVariable>
            {
                ["u_completedBy"] = ProcessVariable.Text("alice")
            });

            (await engine.ListTasksAsync(tenantId, ["analysts"], null, 50)).Should().BeEmpty();
            (await engine.FindInstancesAsync(tenantId, businessKey, null, 5)).Single().State.Should().Be("COMPLETED");
        }

        [FactIfEngine]
        public async Task InstanceVariablesAreReadBackTypedFromHistoryAsync()
        {
            var (engine, _) = Connect();
            var tenantId = await DeployPlainAsync(engine, NewTenant(), "jube.step.contract");
            var instance = await StartAsync(engine, tenantId, "case-" + Guid.NewGuid().ToString("N")[..8]);

            var variables = await engine.GetVariablesAsync(instance.Id, 50);

            variables["amount"].Should().Be(ProcessVariable.Integer(250));
        }

        [FactIfEngine]
        public async Task ATaskWhoseLockLapsesIsRedeliveredWithTheSameIdentityAsync()
        {
            var (engine, tasks) = Connect();
            const string topic = "jube.step.contract";
            var tenantId = await DeployPlainAsync(engine, NewTenant(), topic);

            var instance = await StartAsync(engine, tenantId, "case-" + Guid.NewGuid().ToString("N")[..8]);

            var first = (await tasks.FetchAndLockAsync(Fetch("worker-a", topic, TimeSpan.FromSeconds(2), tenantId)))
                .Single(t => t.ProcessInstanceId == instance.Id);

            await Task.Delay(TimeSpan.FromSeconds(3.5));

            var second = (await tasks.FetchAndLockAsync(Fetch("worker-b", topic, TimeSpan.FromSeconds(30), tenantId)))
                .Single(t => t.ProcessInstanceId == instance.Id);

            second.Id.Should().Be(first.Id, "the step ledger keys on the task id, which survives redelivery");
            second.ActivityInstanceId.Should().Be(first.ActivityInstanceId);
            second.WorkerId.Should().Be("worker-b");

            (await tasks.CompleteAsync(first.Id, "worker-a", null)).Should().Be(ExternalTaskCompletion.LeaseLost);
            (await tasks.CompleteAsync(second.Id, "worker-b", null)).Should().Be(ExternalTaskCompletion.Completed);
        }

        [FactIfEngine]
        public async Task ASuspendedDefinitionCannotBeStartedAndAMessageWithNoMatchIsFalseAsync()
        {
            var (engine, _) = Connect();
            var tenantId = await DeployPlainAsync(engine, NewTenant(), "jube.step.contract");

            (await engine.CorrelateMessageAsync(tenantId, "nothing-listens", "no-such-key", null)).Should().BeFalse();

            await engine.SuspendDefinitionAsync(tenantId, "contract");

            var act = async () => await StartAsync(engine, tenantId, "case-suspended");

            await act.Should().ThrowAsync<ProcessEngineException>();
        }

        [FactIfEngine]
        public async Task ADecisionTableDeploysAndEvaluatesForItsTenantAsync()
        {
            var (engine, _) = Connect();
            var tenant = NewTenant();

            var result = guard.Inspect(ProcessDocuments.DmnSubmission(ProcessDocuments.Dmn, "Risk", tenant));
            result.IsAccepted.Should().BeTrue();

            await engine.DeployAsync(result.Definition!);

            var rows = await engine.EvaluateDecisionAsync(mapper.ToEngineTenantId(tenant), "risk_band",
                new Dictionary<string, ProcessVariable> { ["score"] = ProcessVariable.Integer(91) });

            rows.Should().ContainSingle().Which["band"].Raw.Should().Be("HIGH");
        }

        private static async Task AwaitNoDecisionHistoryAsync(
            FluxnovaProcessEngine engine, string tenantId, DateTimeOffset? after)
        {
            var deadline = DateTime.UtcNow.AddSeconds(60);

            while (DateTime.UtcNow < deadline
                   && (await engine.ListDecisionHistoryAsync(tenantId, "risk_band", after, 10)).Count > 0)
            {
                await Task.Delay(1000);
            }

            (await engine.ListDecisionHistoryAsync(tenantId, "risk_band", after, 10)).Should().BeEmpty(
                "the engine deletes decision history as a batch it runs a moment after it is asked");
        }

        [FactIfEngine]
        public async Task
            AStandaloneDecisionEvaluationShowsItsInputsAndOutputsInTheHistoryAndLeavesNoneOnceDeletedAsync()
        {
            var (engine, _) = Connect();
            var tenant = NewTenant();
            var tenantId = mapper.ToEngineTenantId(tenant);
            var result = guard.Inspect(ProcessDocuments.DmnSubmission(ProcessDocuments.Dmn, "Risk", tenant));

            await engine.DeployAsync(result.Definition!);

            var before = DateTimeOffset.UtcNow.AddSeconds(-5);

            await engine.EvaluateDecisionAsync(tenantId, "risk_band",
                new Dictionary<string, ProcessVariable> { ["score"] = ProcessVariable.Integer(91) });

            var history = await engine.ListDecisionHistoryAsync(tenantId, "risk_band", before, 10);

            var evaluation = history.Should().ContainSingle().Subject;

            evaluation.ProcessInstanceId.Should().BeNull();
            evaluation.DefinitionVersion.Should().BeGreaterThan(0);
            evaluation.Inputs.Should().ContainSingle().Which.Value.Should().Be("91");
            evaluation.Outputs.Should().ContainSingle().Which.Should().Match<DecisionOutput>(o =>
                o.RuleId == "r1" && o.VariableName == "band" && o.Value == "HIGH");

            (await engine.ListDecisionHistoryAsync(mapper.ToEngineTenantId(NewTenant()), "risk_band", before, 10))
                .Should().BeEmpty("another tenant never sees it");

            await engine.DeleteDecisionHistoryAsync(evaluation.Id);

            await AwaitNoDecisionHistoryAsync(engine, tenantId, before);

            await engine.DeleteDecisionHistoryAsync(evaluation.Id);
        }

        [FactIfEngine]
        public async Task ADecisionTaskInsideAProcessCarriesTheInstanceAndLeavesNoHistoryOnceDeletedAsync()
        {
            var (engine, _) = Connect();
            var tenant = NewTenant();
            var tenantId = mapper.ToEngineTenantId(tenant);

            await engine.DeployAsync(guard.Inspect(ProcessDocuments.DmnSubmission(ProcessDocuments.Dmn, "Risk", tenant))
                .Definition!);

            var bpmn = guard.Inspect(ProcessDocuments.Bpmn(ProcessDocuments.Process(
                "<bpmn:startEvent id=\"s\"/>"
                + "<bpmn:businessRuleTask id=\"route\" camunda:decisionRef=\"risk_band\" "
                + "camunda:decisionRefBinding=\"latest\" camunda:mapDecisionResult=\"singleEntry\" "
                + "camunda:resultVariable=\"band\"/>"
                + "<bpmn:userTask id=\"u\" camunda:candidateGroups=\"analysts\"/>"
                + "<bpmn:endEvent id=\"e\"/>"
                + "<bpmn:sequenceFlow id=\"f1\" sourceRef=\"s\" targetRef=\"route\"/>"
                + "<bpmn:sequenceFlow id=\"f2\" sourceRef=\"route\" targetRef=\"u\"/>"
                + "<bpmn:sequenceFlow id=\"f3\" sourceRef=\"u\" targetRef=\"e\"/>", "decided"), "Decided", tenant));

            bpmn.IsAccepted.Should().BeTrue();
            await engine.DeployAsync(bpmn.Definition!);

            var instance = await engine.StartAsync(new StartProcessRequest(tenantId, "decided", "case-77",
                new Dictionary<string, ProcessVariable> { ["score"] = ProcessVariable.Integer(55) }));

            var history = await engine.ListDecisionHistoryAsync(tenantId, "risk_band", null, 10);

            var evaluation = history.Should().ContainSingle().Subject;

            evaluation.ProcessInstanceId.Should().Be(instance.Id);
            evaluation.ActivityId.Should().Be("route");
            evaluation.Inputs.Single().Value.Should().Be("55");
            evaluation.Outputs.Single().Value.Should().Be("LOW");

            await engine.DeleteDecisionHistoryAsync(evaluation.Id);

            await AwaitNoDecisionHistoryAsync(engine, tenantId, null);
            (await engine.FindInstancesAsync(tenantId, "case-77", null, 10)).Should().ContainSingle(
                "deleting the decision history leaves the running instance alone");
            (await engine.GetVariablesAsync(instance.Id, 10)).Should().ContainKey("band");
        }
    }
}