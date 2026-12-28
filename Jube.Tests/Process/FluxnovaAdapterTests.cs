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
using System.Text;
using System.Globalization;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Process;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Models;
using Jube.Process.Fluxnova;
using Jube.Process.Fluxnova.Models;
using Jube.Process.Guard;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class FluxnovaAdapterTests
    {
        private static readonly FluxnovaAdapterFakeClock clock = new();

        private static (FluxnovaProcessEngine Engine, FluxnovaExternalTaskSource Tasks, FluxnovaAdapterStubHandler
            Handler) Create(
                Func<HttpRequestMessage, HttpResponseMessage>? respond = null, TimeSpan? timeout = null)
        {
            var handler = new FluxnovaAdapterStubHandler(respond ?? (_ => Json(HttpStatusCode.OK, "{}")));

            var options = new FluxnovaOptions
            {
                BaseUri = new Uri("http://engine.test/engine-rest"),
                Username = "jubesvc",
                Password = "Secret1!x",
                RequestTimeout = timeout ?? TimeSpan.FromSeconds(5),
                AuthenticationBackoff = TimeSpan.FromSeconds(60)
            };

            // codeql[cs/local-not-disposed]
            var client = new FluxnovaClient(new HttpClient(handler), options, clock);

            return (new FluxnovaProcessEngine(client, new ProcessTenantMapper()),
                new FluxnovaExternalTaskSource(client, options), handler);
        }

        private static HttpResponseMessage Json(HttpStatusCode status, string body)
        {
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
        }

        private static HttpResponseMessage NoContent()
        {
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        }

        private static ExternalTaskFetchRequest Fetch(params string[] tenants)
        {
            return new ExternalTaskFetchRequest("w1", 5, TimeSpan.FromSeconds(10),
                [new ExternalTaskTopic("jube.step.demo", TimeSpan.FromMinutes(1), tenants, ["amount"])]);
        }

        [Fact]
        public async Task HealthReportsVersionAndSendsBasicCredentialsAsync()
        {
            var (engine, _, handler) = Create(_ => Json(HttpStatusCode.OK, "{\"version\":\"3.2.0-SNAPSHOT\"}"));

            var health = await engine.CheckHealthAsync();

            health.Should().Be(new EngineHealth(true, true, "3.2.0-SNAPSHOT", null));

            handler.Requests.Single().Authorization.Should().Be(
                "Basic " + Convert.ToBase64String("jubesvc:Secret1!x"u8));

            handler.Requests.Single().Uri.AbsolutePath.Should().Be("/engine-rest/version");
        }

        [Fact]
        public async Task HealthDistinguishesRefusedCredentialsFromAnUnreachableEngineAsync()
        {
            var (refused, _, _) = Create(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));

            (await refused.CheckHealthAsync()).Should().BeEquivalentTo(
                new EngineHealth(true, false, null, "The engine refused the service credentials."));

            var (down, _, _) = Create(_ => throw new HttpRequestException("connection refused"));

            var health = await down.CheckHealthAsync();

            health.Reachable.Should().BeFalse();
            health.Authenticated.Should().BeFalse();
        }

        [Fact]
        public async Task ASlowEngineIsReportedAsUnavailableNotAsAHangAsync()
        {
            var options = new FluxnovaOptions
            {
                BaseUri = new Uri("http://engine.test/engine-rest"),
                Username = "jubesvc",
                Password = "Secret1!x",
                RequestTimeout = TimeSpan.FromMilliseconds(50)
            };

            using var http = new HttpClient(new FluxnovaAdapterHangingHandler());
            var engine = new FluxnovaProcessEngine(new FluxnovaClient(http, options, clock),
                new ProcessTenantMapper());

            var act = async () => await engine.ListDefinitionsAsync("jube-1", null);

            await act.Should().ThrowAsync<ProcessEngineUnavailableException>();
        }

        [Fact]
        public async Task AfterRefusedCredentialsNoFurtherRequestIsMadeUntilTheBackOffHasPassedAsync()
        {
            var (engine, _, handler) = Create(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));

            var first = async () => await engine.ListDefinitionsAsync("jube-1", null);
            await first.Should().ThrowAsync<ProcessEngineAuthenticationException>();

            var second = async () => await engine.ListDefinitionsAsync("jube-1", null);
            await second.Should().ThrowAsync<ProcessEngineAuthenticationException>();

            handler.Requests.Should().HaveCount(1,
                "hammering a service account with a wrong password is how it gets locked out");

            clock.Advance(TimeSpan.FromSeconds(61));

            var third = async () => await engine.ListDefinitionsAsync("jube-1", null);
            await third.Should().ThrowAsync<ProcessEngineAuthenticationException>();

            handler.Requests.Should().HaveCount(2);
        }

        [Fact]
        public async Task DeployingSendsTheGuardedBytesToTheTenantAndReadsBackTheDefinitionsAsync()
        {
            var guarded = new ProcessDefinitionGuard()
                .Inspect(ProcessDocuments.Bpmn(ProcessDocuments.Plain(), "Demo", 7)).Definition!;

            var (engine, _, handler) = Create(_ => Json(HttpStatusCode.OK,
                "{\"id\":\"dep-1\",\"deployedProcessDefinitions\":{\"demo:1:x\":{\"id\":\"demo:1:x\","
                + "\"key\":\"demo\",\"version\":1,\"tenantId\":\"jube-7\",\"suspended\":false}},"
                + "\"deployedDecisionDefinitions\":null}"));

            var result = await engine.DeployAsync(guarded);

            result.DeploymentId.Should().Be("dep-1");

            result.Definitions.Should().ContainSingle().Which.Should().Be(
                new DeployedDefinition("demo:1:x", "demo", 1, "jube-7", false));

            var request = handler.Requests.Single();
            request.Uri.AbsolutePath.Should().Be("/engine-rest/deployment/create");
            request.Body.Should().Contain("tenant-id").And.Contain("jube-7");
            request.Body.Should().Contain("deploy-changed-only").And.Contain("false");
            request.Body.Should().Contain("demo.bpmn");
            request.Body.Should().Contain("jube.step.demo", "the guarded document is what is sent");
        }

        [Fact]
        public async Task StartingPostsToTheKeyAndTenantWithTypedVariablesAsync()
        {
            var (engine, _, handler) = Create(_ => Json(HttpStatusCode.OK,
                "{\"id\":\"pi-1\",\"definitionKey\":\"demo\",\"businessKey\":\"case-1\",\"tenantId\":\"jube-7\","
                + "\"ended\":false}"));

            var instance = await engine.StartAsync(new StartProcessRequest("jube-7", "demo", "case-1",
                new Dictionary<string, ProcessVariable>
                {
                    ["amount"] = ProcessVariable.Integer(250),
                    ["flag"] = ProcessVariable.Boolean(true),
                    ["note"] = ProcessVariable.Text("hello"),
                    ["payload"] = ProcessVariable.Json("{\"a\":1}")
                }));

            instance.Should().Be(new ProcessInstanceRef("pi-1", "demo", "case-1", "jube-7", false));

            var request = handler.Requests.Single();
            request.Uri.AbsolutePath.Should().Be("/engine-rest/process-definition/key/demo/tenant-id/jube-7/start");

            var body = JObject.Parse(request.Body!);
            body["businessKey"]!.Value<string>().Should().Be("case-1");
            body["variables"]!["amount"]!["type"]!.Value<string>().Should().Be("Long");
            body["variables"]!["amount"]!["value"]!.Value<long>().Should().Be(250);
            body["variables"]!["flag"]!["type"]!.Value<string>().Should().Be("Boolean");
            body["variables"]!["note"]!["type"]!.Value<string>().Should().Be("String");
            body["variables"]!["payload"]!["type"]!.Value<string>().Should().Be("Json");
            body["variables"]!["payload"]!["value"]!.Value<string>().Should().Be("{\"a\":1}");
        }

        [Fact]
        public async Task ACorrelatedMessageWithNoMatchIsFalseAndAnyOtherRefusalStillThrowsAsync()
        {
            var (matched, _, _) = Create(_ => NoContent());
            (await matched.CorrelateMessageAsync("jube-7", "m", "case-1", null)).Should().BeTrue();

            var (none, _, _) = Create(_ => Json(HttpStatusCode.BadRequest,
                "{\"type\":\"RestException\",\"message\":\"MismatchingMessageCorrelationException: Cannot correlate\"}"));

            (await none.CorrelateMessageAsync("jube-7", "m", "case-1", null)).Should().BeFalse();

            var (broken, _, _) = Create(_ => Json(HttpStatusCode.BadRequest,
                "{\"type\":\"RestException\",\"message\":\"something else\"}"));

            var act = async () => await broken.CorrelateMessageAsync("jube-7", "m", "case-1", null);

            await act.Should().ThrowAsync<ProcessEngineException>();
        }

        [Fact]
        public async Task FetchAndLockPutsTheTenantInsideEveryTopicNeverAtTheTopLevelAsync()
        {
            var (_, tasks, handler) = Create(_ => Json(HttpStatusCode.OK, "[]"));

            await tasks.FetchAndLockAsync(Fetch("jube-7"));

            var body = JObject.Parse(handler.Requests.Single().Body!);

            body["tenantIdIn"].Should().BeNull("the engine silently ignores a tenant filter outside the topic");
            body["topics"]![0]!["tenantIdIn"]![0]!.Value<string>().Should().Be("jube-7");
            body["topics"]![0]!["deserializeValues"]!.Value<bool>().Should().BeFalse();
            body["asyncResponseTimeout"]!.Value<long>().Should().Be(10_000);
            body["topics"]![0]!["lockDuration"]!.Value<long>().Should().Be(60_000);
        }

        [Fact]
        public async Task AWorkerCannotAskForATopicWithNoTenantAsync()
        {
            var (_, tasks, handler) = Create();

            var act = async () => await tasks.FetchAndLockAsync(Fetch());

            await act.Should().ThrowAsync<ArgumentException>();
            handler.Requests.Should().BeEmpty();
        }

        [Fact]
        public async Task ATaskForATenantThatWasNotAskedForIsUnlockedAndNeverReturnedAsync()
        {
            var (_, tasks, handler) = Create(request => request.RequestUri!.AbsolutePath.EndsWith("fetchAndLock")
                ? Json(HttpStatusCode.OK,
                    "[{\"id\":\"t-ok\",\"topicName\":\"jube.step.demo\",\"tenantId\":\"jube-7\"},"
                    + "{\"id\":\"t-leak\",\"topicName\":\"jube.step.demo\",\"tenantId\":\"jube-9\"}]")
                : NoContent());

            var act = async () => await tasks.FetchAndLockAsync(Fetch("jube-7"));

            await act.Should().ThrowAsync<ProcessEngineException>().WithMessage("*not asked for*");

            handler.Requests.Select(r => r.Uri.AbsolutePath).Should().Contain(
                "/engine-rest/external-task/t-leak/unlock");

            handler.Requests.Select(r => r.Uri.AbsolutePath).Should().Contain(
                "/engine-rest/external-task/t-ok/unlock",
                "a legitimate task locked in the same response is not held until its lock expires");
        }

        [Fact]
        public Task AnAnswerThatIsNotJsonIsReportedAsTheEngineBeingUnavailableAsync()
        {
            var (engine, _, _) = Create(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("<html><body>Welcome to the proxy</body></html>", Encoding.UTF8,
                    "text/html")
            });

            var act = async () => await engine.FindInstancesAsync("jube-7", null, null, 5);

            return act.Should().ThrowAsync<ProcessEngineUnavailableException>();
        }

        [Fact]
        public async Task ADateAndOtherNonJsonVariablesComeBackAsTextAndNotAsBrokenJsonAsync()
        {
            var (_, tasks, _) = Create(_ => Json(HttpStatusCode.OK,
                "[{\"id\":\"t1\",\"topicName\":\"jube.step.demo\",\"tenantId\":\"jube-7\","
                + "\"variables\":{\"due\":{\"type\":\"Date\",\"value\":\"2026-11-26T09:30:00.000+0000\"},"
                + "\"blob\":{\"type\":\"Bytes\",\"value\":\"SGVsbG8=\"},"
                + "\"doc\":{\"type\":\"Json\",\"value\":\"{\\\"a\\\":1}\"}}}]"));

            var task = (await tasks.FetchAndLockAsync(Fetch("jube-7"))).Single();

            task.Variables["due"].Type.Should().Be(ProcessVariableType.Text);
            DateTimeOffset.Parse(task.Variables["due"].Raw!, CultureInfo.InvariantCulture).Should()
                .Be(new DateTimeOffset(2026, 11, 26, 9, 30, 0, TimeSpan.Zero));
            task.Variables["blob"].Should().Be(ProcessVariable.FromWire(ProcessVariableType.Text, "SGVsbG8="));
            task.Variables["doc"].Type.Should().Be(ProcessVariableType.Json);
        }

        [Fact]
        public async Task AFetchedTaskCarriesItsLeaseIdentityAndTypedVariablesAsync()
        {
            var (_, tasks, _) = Create(_ => Json(HttpStatusCode.OK,
                "[{\"id\":\"t1\",\"topicName\":\"jube.step.demo\",\"workerId\":\"w1\",\"activityId\":\"Step\","
                + "\"activityInstanceId\":\"Step:1\",\"executionId\":\"e1\",\"processInstanceId\":\"pi-1\","
                + "\"processDefinitionKey\":\"demo\",\"businessKey\":\"case-1\",\"tenantId\":\"jube-7\","
                + "\"retries\":null,\"lockExpirationTime\":\"2026-11-17T09:53:09.840Z\","
                + "\"variables\":{\"amount\":{\"type\":\"Integer\",\"value\":250,\"valueInfo\":{}},"
                + "\"doc\":{\"type\":\"Json\",\"value\":\"{\\\"a\\\":1}\"}}}]"));

            var task = (await tasks.FetchAndLockAsync(Fetch("jube-7"))).Single();

            task.Id.Should().Be("t1");
            task.ActivityInstanceId.Should().Be("Step:1");
            task.Retries.Should().BeNull();
            task.LockExpirationTime.Should().Be(new DateTimeOffset(2026, 11, 17, 9, 53, 9, 840, TimeSpan.Zero));
            task.Variables["amount"].Should().Be(ProcessVariable.FromWire(ProcessVariableType.Integer, "250"));
            task.Variables["doc"].Raw.Should().Be("{\"a\":1}");
        }

        [Fact]
        public async Task CompletionIsClassifiedAsDoneAlreadyDoneOrLeaseLostAsync()
        {
            var (_, doneTasks, _) = Create(_ => NoContent());
            (await doneTasks.CompleteAsync("t1", "w1", null)).Should().Be(ExternalTaskCompletion.Completed);

            var (_, goneTasks, _) = Create(_ => Json(HttpStatusCode.NotFound,
                "{\"type\":\"RestException\",\"message\":\"External task with id t1 does not exist\"}"));

            (await goneTasks.CompleteAsync("t1", "w1", null)).Should().Be(ExternalTaskCompletion.AlreadyCompleted,
                "a lost response followed by a retry finds the task gone, which means it worked");

            var (_, lostTasks, _) = Create(_ => Json(HttpStatusCode.BadRequest,
                "{\"type\":\"RestException\",\"message\":\"cannot be completed by worker 'w1'. It is locked by worker 'w2'.\"}"));

            (await lostTasks.CompleteAsync("t1", "w1", null)).Should().Be(ExternalTaskCompletion.LeaseLost);

            var (_, badTasks, _) = Create(_ => Json(HttpStatusCode.BadRequest,
                "{\"type\":\"RestException\",\"message\":\"Cannot set variable\"}"));

            var act = async () => await badTasks.CompleteAsync("t1", "w1", null);

            await act.Should().ThrowAsync<ProcessEngineException>();
        }

        [Fact]
        public async Task FailureErrorAndLockExtensionUseTheEnginesOwnShapesAsync()
        {
            var (_, tasks, handler) = Create(_ => NoContent());

            await tasks.FailAsync("t1", "w1", "boom", "details", 2, TimeSpan.FromSeconds(3));
            await tasks.RaiseErrorAsync("t1", "w1", "BudgetExhausted", "stop", null);
            await tasks.ExtendLockAsync("t1", "w1", TimeSpan.FromMinutes(2));

            var failure = JObject.Parse(handler.Requests[0].Body!);
            failure["retries"]!.Value<int>().Should().Be(2);
            failure["retryTimeout"]!.Value<long>().Should().Be(3_000);
            failure["workerId"]!.Value<string>().Should().Be("w1");

            handler.Requests[1].Uri.AbsolutePath.Should().EndWith("/external-task/t1/bpmnError");
            JObject.Parse(handler.Requests[1].Body!)["errorCode"]!.Value<string>().Should().Be("BudgetExhausted");

            handler.Requests[2].Uri.AbsolutePath.Should().EndWith("/external-task/t1/extendLock");
            JObject.Parse(handler.Requests[2].Body!)["newDuration"]!.Value<long>().Should().Be(120_000);
        }

        [Fact]
        public Task ATaskAlreadyClaimedIsAConflictNotAGenericServerErrorAsync()
        {
            var (engine, _, _) = Create(_ => Json(HttpStatusCode.InternalServerError,
                "{\"type\":\"TaskAlreadyClaimedException\",\"message\":\"Task is already claimed by someone else.\"}"));

            var act = async () => await engine.ClaimTaskAsync("task-1", "jube:alice");

            return act.Should().ThrowAsync<ProcessEngineConflictException>();
        }

        [Fact]
        public async Task ReleasingATaskPostsAnUnclaimToTheTaskAsync()
        {
            var (engine, _, handler) = Create(_ => Json(HttpStatusCode.NoContent, string.Empty));

            await engine.UnclaimTaskAsync("task-1");

            handler.Requests.Should().ContainSingle().Which.Uri.AbsolutePath.Should().EndWith("/task/task-1/unclaim");
        }

        [Fact]
        public async Task CancellingAnInstanceDeletesItWithoutRunningItsListenersAsync()
        {
            var (engine, _, handler) = Create(_ => Json(HttpStatusCode.NoContent, string.Empty));

            await engine.CancelInstanceAsync("instance-1", "withdrawn");

            var request = handler.Requests.Should().ContainSingle().Which;

            request.Method.Should().Be("DELETE");
            request.Uri.AbsolutePath.Should().EndWith("/process-instance/instance-1");
            request.Uri.Query.Should().Contain("skipCustomListeners=true");
        }

        [Fact]
        public Task CancellingAnInstanceThatHasAlreadyEndedIsNotAnErrorAsync()
        {
            var (engine, _, _) = Create(_ => Json(HttpStatusCode.NotFound, "{\"message\":\"gone\"}"));

            var act = () => engine.CancelInstanceAsync("instance-1", "withdrawn");

            return act.Should().NotThrowAsync();
        }

        [Fact]
        public async Task EngineDatesInEitherFormAreReadAsTheSameInstantAsync()
        {
            var (engine, _, _) = Create(_ => Json(HttpStatusCode.OK,
                "[{\"id\":\"a\",\"processDefinitionKey\":\"demo\",\"state\":\"ACTIVE\","
                + "\"startTime\":\"2026-11-17T09:53:09.840Z\",\"durationInMillis\":5},"
                + "{\"id\":\"b\",\"processDefinitionKey\":\"demo\",\"state\":\"COMPLETED\","
                + "\"startTime\":\"2026-11-17T09:53:09.840+0000\",\"endTime\":null}]"));

            var instances = await engine.FindInstancesAsync("jube-7", "case-1", null, 10);

            instances[0].StartTime.Should().Be(instances[1].StartTime);
            instances[0].StartTime.Should().Be(new DateTimeOffset(2026, 11, 17, 9, 53, 9, 840, TimeSpan.Zero));
            instances[1].EndTime.Should().BeNull();
            instances[0].DurationMilliseconds.Should().Be(5);
        }

        [Fact]
        public async Task AnInstanceIsFoundByTheValueOfAVariableInOneQueryAndNeverByScanningCandidatesAsync()
        {
            var (engine, _, handler) = Create(_ => Json(HttpStatusCode.OK, "[{\"id\":\"found-1\"}]"));

            var id = await engine.FindInstanceIdByVariableAsync("jube-7", "review", "jubeProcessInstance",
                "0b9f1f10-0000-4000-8000-000000000001");

            id.Should().Be("found-1");
            var request = handler.Requests.Should().ContainSingle().Subject;
            request.Uri.AbsolutePath.Should().Be("/engine-rest/history/process-instance");
            request.Uri.Query.Should().Contain("variables=jubeProcessInstance_eq_0b9f1f10-0000-4000-8000-000000000001")
                .And.Contain("processDefinitionKey=review").And.Contain("tenantIdIn=jube-7");
        }

        [Fact]
        public async Task AnInstanceNoVariableMatchesIsNullAsync()
        {
            var (engine, _, _) = Create(_ => Json(HttpStatusCode.OK, "[]"));

            (await engine.FindInstanceIdByVariableAsync("jube-7", "review", "jubeProcessInstance", "x"))
                .Should().BeNull();
        }

        [Fact]
        public void LongTextVariablesAreRefusedBecauseTheEngineCannotStoreThemAndJsonIsTheWayRound()
        {
            var act = () => ProcessVariable.Text(new string('x', ProcessVariable.MaxTextCharacters + 1));

            act.Should().Throw<ArgumentException>().WithMessage("*Json*");

            ProcessVariable.Text(new string('x', ProcessVariable.MaxTextCharacters)).Raw.Should().HaveLength(2000);
        }

        [Fact]
        public async Task DecisionResultsComeBackAsTypedRowsAsync()
        {
            var (engine, _, handler) = Create(_ => Json(HttpStatusCode.OK,
                "[{\"band\":{\"type\":\"String\",\"value\":\"HIGH\",\"valueInfo\":{}}}]"));

            var rows = await engine.EvaluateDecisionAsync("jube-7", "risk_band",
                new Dictionary<string, ProcessVariable> { ["score"] = ProcessVariable.Integer(91) });

            rows.Should().ContainSingle().Which["band"].Raw.Should().Be("HIGH");

            handler.Requests.Single().Uri.AbsolutePath.Should().Be(
                "/engine-rest/decision-definition/key/risk_band/tenant-id/jube-7/evaluate");
        }

        [Fact]
        public async Task DecisionHistoryComesBackWithItsInstanceStepVersionInputsAndOutputsAsync()
        {
            var (engine, _, handler) = Create(_ => Json(HttpStatusCode.OK,
                "[{\"id\":\"d1\",\"decisionDefinitionId\":\"risk_band:4:abc\",\"decisionDefinitionKey\":\"risk_band\","
                + "\"processInstanceId\":\"p1\",\"activityId\":\"route\",\"tenantId\":\"jube-7\","
                + "\"evaluationTime\":\"2026-11-19T09:00:00.000+0000\","
                + "\"inputs\":[{\"clauseName\":\"Score\",\"type\":\"Integer\",\"value\":91}],"
                + "\"outputs\":[{\"ruleId\":\"r1\",\"variableName\":\"band\",\"type\":\"String\",\"value\":\"HIGH\"}]}]"));

            var history = await engine.ListDecisionHistoryAsync("jube-7", "risk_band",
                new DateTimeOffset(2026, 11, 19, 8, 0, 0, TimeSpan.Zero), 50);

            var item = history.Should().ContainSingle().Subject;

            item.Should().Match<DecisionEvaluation>(m => m.Id == "d1" && m.DefinitionVersion == 4
                                                                      && m.ProcessInstanceId == "p1" &&
                                                                      m.ActivityId == "route" &&
                                                                      m.TenantId == "jube-7");
            item.Inputs.Should().ContainSingle().Which.Should().Be(new DecisionInput("Score", "Integer", "91"));
            item.Outputs.Should().ContainSingle().Which.Should().Be(new DecisionOutput("r1", "band", "String", "HIGH"));

            var query = handler.Requests.Single().Uri.Query;

            query.Should().Contain("includeInputs=true").And.Contain("includeOutputs=true")
                .And.Contain("tenantIdIn=jube-7").And.Contain("decisionDefinitionKey=risk_band")
                .And.Contain("evaluatedAfter=2026-11-19T08%3A00%3A00.000%2B0000");
        }

        [Fact]
        public async Task DeletingDecisionHistoryPostsTheIdAndAMissingRecordIsHarmlessAsync()
        {
            var (engine, _, handler) = Create(_ => Json(HttpStatusCode.NotFound, "{\"message\":\"gone\"}"));

            await engine.DeleteDecisionHistoryAsync("d1");

            var request = handler.Requests.Single();

            request.Uri.AbsolutePath.Should().Be("/engine-rest/history/decision-instance/delete");
            JObject.Parse(request.Body!)["historicDecisionInstanceIds"]!.Select(t => t.Value<string>())
                .Should().Equal("d1");
        }

        [Fact]
        public async Task CountingUnfinishedInstancesAsksTheEngineForACountScopedToTheTenantAndDefinitionAsync()
        {
            var (engine, _, handler) = Create(_ => Json(HttpStatusCode.OK, "{\"count\":7}"));

            (await engine.CountUnfinishedInstancesAsync("jube-7", "review")).Should().Be(7);

            var request = handler.Requests.Should().ContainSingle().Which;

            request.Method.Should().Be("GET");
            request.Uri.AbsolutePath.Should().Be("/engine-rest/history/process-instance/count");
            request.Uri.Query.Should().Contain("tenantIdIn=jube-7").And.Contain("processDefinitionKey=review")
                .And.Contain("unfinished=true");
        }

        [Fact]
        public async Task LoadCountsInstancesIncidentsAndEachTopicsBacklogForOneTenantOnlyAsync()
        {
            var (engine, _, handler) = Create(request =>
            {
                var path = request.RequestUri!.AbsolutePath;
                var query = request.RequestUri.Query;

                return path switch
                {
                    "/engine-rest/history/process-instance/count" =>
                        Json(HttpStatusCode.OK, query.Contains("unfinished=true") ? "{\"count\":4}" : "{\"count\":9}"),
                    "/engine-rest/history/incident/count" => Json(HttpStatusCode.OK, "{\"count\":2}"),
                    "/engine-rest/external-task/count" =>
                        Json(HttpStatusCode.OK, query.Contains("notLocked=true") ? "{\"count\":3}" : "{\"count\":1}"),
                    "/engine-rest/external-task" =>
                        Json(HttpStatusCode.OK, "[{\"createTime\":\"2026-11-17T09:00:00.000+0000\"}]"),
                    _ => Json(HttpStatusCode.NotFound, "{}")
                };
            });

            var load = await engine.GetLoadAsync("jube-7", ["jube.step.a"]);

            load.ActiveInstances.Should().Be(4);
            load.CompletedLastDay.Should().Be(9);
            load.OpenIncidents.Should().Be(2);

            var backlog = load.Topics.Should().ContainSingle().Which;

            backlog.Should().BeEquivalentTo(new TopicBacklog("jube.step.a", 3, 1,
                new DateTimeOffset(2026, 11, 17, 9, 0, 0, TimeSpan.Zero)));

            handler.Requests.Should().OnlyContain(r => r.Uri.Query.Contains("tenantIdIn=jube-7"),
                "every count is filtered to the one tenant");
        }

        [Fact]
        public async Task AnIdleTopicIsNotAskedForItsOldestTaskAsync()
        {
            var (engine, _, handler) = Create(_ => Json(HttpStatusCode.OK, "{\"count\":0}"));

            var load = await engine.GetLoadAsync("jube-7", ["jube.step.idle"]);

            load.Topics.Single().OldestWaiting.Should().BeNull();
            handler.Requests.Should().NotContain(r => r.Uri.AbsolutePath == "/engine-rest/external-task");
        }

        [Fact]
        public async Task InstanceVariablesAreReadFromHistoryAsTypedValuesWithoutDeserialisationAsync()
        {
            var (engine, _, handler) = Create(_ => Json(HttpStatusCode.OK,
                "[{\"name\":\"score\",\"type\":\"Long\",\"value\":7},{\"name\":\"note\",\"type\":\"String\",\"value\":\"hi\"}]"));

            var variables = await engine.GetVariablesAsync("pi-1", 50);

            variables["score"].Should().Be(ProcessVariable.Integer(7));
            variables["note"].Should().Be(ProcessVariable.Text("hi"));

            var request = handler.Requests.Single();

            request.Uri.AbsolutePath.Should().Be("/engine-rest/history/variable-instance");
            request.Uri.Query.Should().Contain("processInstanceId=pi-1").And.Contain("deserializeValues=false")
                .And.Contain("maxResults=50");
        }

        [Fact]
        public async Task ResettingRetriesPutsTheCountOnTheExternalTaskAsync()
        {
            var (engine, _, handler) = Create(_ => NoContent());

            await engine.SetExternalTaskRetriesAsync("ext 1", 3);

            var request = handler.Requests.Single();

            request.Method.Should().Be("PUT");
            request.Uri.AbsolutePath.Should().Be("/engine-rest/external-task/ext%201/retries");
            request.Body.Should().Contain("\"retries\":3");
        }
    }
}