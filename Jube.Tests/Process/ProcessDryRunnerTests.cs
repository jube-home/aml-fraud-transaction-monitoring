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

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Service.Process.DryRun;
using Jube.Service.Process.DryRun.Models;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessDryRunnerTests
    {
        private static readonly ProcessDryRunner runner = new(new ProcessDryRunnerFixedTools());

        private static ProcessDryRunResult Run(string content, IReadOnlyDictionary<string, object?>? variables = null,
            Dictionary<string, string>? choices = null, Dictionary<string, string>? results = null,
            params string[] failing)
        {
            return runner.Run(ProcessDocuments.Process(content), new ProcessDryRunInput(
                variables ?? new Dictionary<string, object?>(), choices ?? new Dictionary<string, string>(),
                results ?? new Dictionary<string, string>(), failing.ToHashSet()));
        }

        private static string Flow(string id, string from, string to, string condition = "", string name = "")
        {
            var body = condition.Length == 0
                ? string.Empty
                : $"<bpmn:conditionExpression xsi:type=\"bpmn:tFormalExpression\">{condition}</bpmn:conditionExpression>";

            return
                $"<bpmn:sequenceFlow id=\"{id}\" name=\"{name}\" sourceRef=\"{from}\" targetRef=\"{to}\">{body}</bpmn:sequenceFlow>";
        }

        private static string Task(string id, string topic, string inputs = "")
        {
            var extension = inputs.Length == 0
                ? string.Empty
                : $"<bpmn:extensionElements><camunda:inputOutput>{inputs}</camunda:inputOutput></bpmn:extensionElements>";

            return
                $"<bpmn:serviceTask id=\"{id}\" name=\"{id} step\" camunda:type=\"external\" camunda:topic=\"{topic}\">{extension}</bpmn:serviceTask>";
        }

        private static string Approval(string outcomes = "approve:Approve|reject:Reject", string extra = "")
        {
            return "<bpmn:userTask id=\"review\" name=\"Review\" camunda:candidateGroups=\"Reviewers\">"
                   + "<bpmn:documentation>Read the request.</bpmn:documentation><bpmn:extensionElements><camunda:properties>"
                   + $"<camunda:property name=\"jube.outcomes\" value=\"{outcomes}\"/>{extra}</camunda:properties></bpmn:extensionElements></bpmn:userTask>";
        }

        private const string Branching =
            "<bpmn:startEvent id=\"s\" name=\"Start\"/>"
            + "<bpmn:exclusiveGateway id=\"g\" name=\"Rejected?\" default=\"toOk\"/>"
            + "<bpmn:endEvent id=\"okEnd\" name=\"Approved\"/><bpmn:endEvent id=\"noEnd\" name=\"Rejected\"/>";

        private static string ReviewProcess()
        {
            return Branching + Approval()
                             + Flow("a", "s", "review") + Flow("b", "review", "g")
                             + Flow("toNo", "g", "noEnd", "not empty review_outcome and review_outcome eq 'reject'",
                                 "Rejected")
                             + Flow("toOk", "g", "okEnd", "", "Approved");
        }

        [Fact]
        public void ADefaultRunTakesTheFirstOutcomeAndWalksToTheEndWithASentencePerStep()
        {
            var result = Run(ReviewProcess());

            result.Completed.Should().BeTrue();
            result.Outcome.Should().Be("Approved");
            result.OutcomeElementId.Should().Be("okEnd");
            result.Steps.Select(s => s.ElementId).Should().Equal("s", "review", "g", "okEnd");
            result.Steps.Should().OnlyContain(s => s.Sentence.Length > 10);
            result.FlowsTaken.Should().Equal("a", "b", "toOk");
            result.Variables.Should().Contain(v => v.Name == "review_outcome" && v.Value == "approve");
            result.Unreached.Select(u => u.ElementId).Should().Equal("noEnd");
            result.Decisions.Should()
                .ContainSingle(d => d.ElementId == "review" && d.Kind == "task" && d.Used == "approve")
                .Which.Options.Select(o => o.Key).Should().Equal("approve", "reject");
        }

        [Fact]
        public void ACallerChoiceSteersTheGatewayAndTheSentenceSaysWhy()
        {
            var result = Run(ReviewProcess(), choices: new Dictionary<string, string> { ["review"] = "reject" });

            result.Outcome.Should().Be("Rejected");
            result.FlowsTaken.Should().Equal("a", "b", "toNo");
            result.Steps.Single(s => s.ElementId == "g").Sentence.Should().Contain("Rejected").And.Contain("was true");
            result.Steps.Single(s => s.ElementId == "g").FlowId.Should().Be("toNo");
        }

        [Fact]
        public void AChoiceTheTaskDoesNotOfferStopsTheWalkWithAFinding()
        {
            var result = Run(ReviewProcess(), choices: new Dictionary<string, string> { ["review"] = "maybe" });

            result.Completed.Should().BeFalse();
            result.Problem!.Code.Should().Be("ChoiceNotOffered");
            result.Problem.ElementId.Should().Be("review");
            result.Problem.Message.Should().Contain("approve, reject");
        }

        [Fact]
        public void AnOutcomeThatNeedsAReasonGetsASimulatedReason()
        {
            var content =
                Branching + Approval(extra: "<camunda:property name=\"jube.outcomeNeedsReason\" value=\"reject\"/>")
                          + Flow("a", "s", "review") + Flow("b", "review", "g")
                          + Flow("toNo", "g", "noEnd", "review_outcome eq 'reject'") + Flow("toOk", "g", "okEnd");

            var result = Run(content, choices: new Dictionary<string, string> { ["review"] = "reject" });

            result.Variables.Should().Contain(v => v.Name == "review_reason");
        }

        [Fact]
        public void AnUnevaluableConditionStopsTheWalkAndNamesTheFlowAndTheReason()
        {
            var content = Branching + Flow("a", "s", "g")
                                    + Flow("toNo", "g", "noEnd", "missingVariable eq 'x'", "Rejected")
                                    + Flow("toOk", "g", "okEnd");

            var result = Run(content);

            result.Completed.Should().BeFalse();
            result.Problem!.Code.Should().Be("ConditionNotEvaluated");
            result.Problem.ElementId.Should().Be("g");
            result.Problem.Message.Should().Contain("Rejected").And.Contain("missingVariable");
        }

        [Fact]
        public void AGatewayWithNoTrueConditionAndNoDefaultStopsTheWalk()
        {
            var content = "<bpmn:startEvent id=\"s\"/><bpmn:exclusiveGateway id=\"g\"/><bpmn:endEvent id=\"e\"/>"
                          + Flow("a", "s", "g") + Flow("b", "g", "e", "1 eq 2") + Flow("c", "g", "e", "1 eq 3");

            var result = Run(content);

            result.Problem!.Code.Should().Be("NoBranchTaken");
        }

        [Fact]
        public void StartVariablesDriveTheConditions()
        {
            var content = "<bpmn:startEvent id=\"s\"/><bpmn:exclusiveGateway id=\"g\" default=\"low\"/>"
                          + "<bpmn:endEvent id=\"high\" name=\"High\"/><bpmn:endEvent id=\"lowEnd\" name=\"Low\"/>"
                          + Flow("a", "s", "g") + Flow("hi", "g", "high", "priority ge 3") + Flow("low", "g", "lowEnd");

            Run(content, new Dictionary<string, object?> { ["priority"] = 4L }).Outcome.Should().Be("High");
            Run(content, new Dictionary<string, object?> { ["priority"] = 1L }).Outcome.Should().Be("Low");
        }

        [Fact]
        public void AParallelGatewayForksAndTheJoinWaitsForEveryBranch()
        {
            var content = "<bpmn:startEvent id=\"s\"/><bpmn:parallelGateway id=\"fork\"/>"
                          + Task("one", "jube.step.one") + Task("two", "jube.step.two")
                          + "<bpmn:parallelGateway id=\"join\" name=\"Both done\"/><bpmn:endEvent id=\"e\" name=\"Finished\"/>"
                          + Flow("f0", "s", "fork") + Flow("f1", "fork", "one") + Flow("f2", "fork", "two")
                          + Flow("f3", "one", "join") + Flow("f4", "two", "join") + Flow("f5", "join", "e");

            var result = Run(content);

            result.Completed.Should().BeTrue();
            result.Outcome.Should().Be("Finished");
            result.Steps.Count(s => s.ElementId == "join").Should().Be(1);
            result.Steps.Single(s => s.ElementId == "join").Sentence.Should().Contain("waited for all 2 branches");
            result.Unreached.Should().BeEmpty();
        }

        [Fact]
        public void AParallelJoinThatCanNeverCompleteIsReported()
        {
            var content = "<bpmn:startEvent id=\"s\"/><bpmn:exclusiveGateway id=\"g\"/>"
                          + "<bpmn:parallelGateway id=\"join\" name=\"Stuck join\"/><bpmn:endEvent id=\"e\"/>"
                          + "<bpmn:serviceTask id=\"x\" camunda:type=\"external\" camunda:topic=\"jube.step.x\"/>"
                          + Flow("f0", "s", "g") + Flow("f1", "g", "join") + Flow("f2", "g", "x", "1 eq 2")
                          + Flow("f3", "x", "join") + Flow("f4", "join", "e");

            var result = Run(content);

            result.Completed.Should().BeFalse();
            result.Problem!.Code.Should().Be("JoinNeverCompletes");
            result.Problem.ElementId.Should().Be("join");
        }

        [Fact]
        public void AnInclusiveGatewayTakesEveryTrueBranchAndFallsBackToItsDefault()
        {
            var content = "<bpmn:startEvent id=\"s\"/><bpmn:inclusiveGateway id=\"g\" default=\"dflt\"/>"
                          + "<bpmn:endEvent id=\"a\" name=\"A\"/><bpmn:endEvent id=\"b\" name=\"B\"/><bpmn:endEvent id=\"d\" name=\"D\"/>"
                          + Flow("f0", "s", "g") + Flow("toA", "g", "a", "n gt 1") + Flow("toB", "g", "b", "n gt 2")
                          + Flow("dflt", "g", "d");

            var both = Run(content, new Dictionary<string, object?> { ["n"] = 5L });

            both.FlowsTaken.Should().Contain(["toA", "toB"]).And.NotContain("dflt");

            var none = Run(content, new Dictionary<string, object?> { ["n"] = 0L });

            none.FlowsTaken.Should().Contain("dflt").And.NotContain("toA");
        }

        [Fact]
        public void AnEventBasedGatewayTakesTheCallersChoiceOfTimerOrMessage()
        {
            var header = ProcessDocuments.BpmnHeader.Replace("</bpmn:definitions>", string.Empty)
                         + "<bpmn:message id=\"m\" name=\"info-received\"/>";

            var body = "<bpmn:process id=\"demo\" isExecutable=\"true\" camunda:historyTimeToLive=\"7\">"
                       + "<bpmn:startEvent id=\"s\"/><bpmn:eventBasedGateway id=\"wait\" name=\"Reply?\"/>"
                       + "<bpmn:intermediateCatchEvent id=\"reply\" name=\"Reply\"><bpmn:messageEventDefinition messageRef=\"m\"/></bpmn:intermediateCatchEvent>"
                       + "<bpmn:intermediateCatchEvent id=\"silence\" name=\"3 days\"><bpmn:timerEventDefinition><bpmn:timeDuration>P3D</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:intermediateCatchEvent>"
                       + "<bpmn:endEvent id=\"gotIt\" name=\"Got it\"/><bpmn:endEvent id=\"gaveUp\" name=\"Gave up\"/>"
                       + Flow("f0", "s", "wait") + Flow("f1", "wait", "reply") + Flow("f2", "wait", "silence")
                       + Flow("f3", "reply", "gotIt") + Flow("f4", "silence", "gaveUp")
                       + "</bpmn:process></bpmn:definitions>";

            var byMessage = runner.Run(header + body, ProcessDryRunInput.Empty);

            byMessage.Outcome.Should().Be("Got it");
            byMessage.Decisions.Single().Options.Select(o => o.Label).Should()
                .Contain(l => l.Contains("message info-received")).And.Contain(l => l.Contains("timer P3D"));

            var byTimer = runner.Run(header + body, ProcessDryRunInput.Empty with
            {
                Choices = new Dictionary<string, string> { ["wait"] = "silence" }
            });

            byTimer.Outcome.Should().Be("Gave up");
            byTimer.Steps.Select(s => s.Sentence).Should().Contain(t => t.Contains("timer P3D"));

            runner.Run(header + body, ProcessDryRunInput.Empty with
            {
                Choices = new Dictionary<string, string> { ["wait"] = "nonsense" }
            }).Problem!.Code.Should().Be("ChoiceNotOffered");
        }

        [Fact]
        public void ATimerBoundaryOnAPersonStepIsTakenOnlyWhenTheCallerChoosesIt()
        {
            var content = Branching + Approval()
                                    + "<bpmn:boundaryEvent id=\"late\" name=\"7 days\" attachedToRef=\"review\"><bpmn:timerEventDefinition><bpmn:timeDuration>P7D</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:boundaryEvent>"
                                    + "<bpmn:endEvent id=\"expired\" name=\"Expired\"/>"
                                    + Flow("a", "s", "review") + Flow("b", "review", "g") + Flow("c", "late", "expired")
                                    + Flow("toNo", "g", "noEnd", "review_outcome eq 'reject'") +
                                    Flow("toOk", "g", "okEnd");

            Run(content).Outcome.Should().Be("Approved");

            var expired = Run(content, choices: new Dictionary<string, string> { ["review"] = "boundary:late" });

            expired.Outcome.Should().Be("Expired");
            expired.Steps.Select(s => s.ElementId).Should().Contain("late");
            expired.Decisions.Single().Options.Select(o => o.Key).Should().Contain("boundary:late");
        }

        [Fact]
        public void AnErrorBoundaryIsTakenOnlyWhenTheCallerMarksTheStepAsFailing()
        {
            var content = "<bpmn:startEvent id=\"s\"/>" + Task("work", "jube.step.work")
                                                        + "<bpmn:boundaryEvent id=\"err\" attachedToRef=\"work\"><bpmn:errorEventDefinition/></bpmn:boundaryEvent>"
                                                        + "<bpmn:endEvent id=\"fine\" name=\"Fine\"/><bpmn:endEvent id=\"broken\" name=\"Broken\"/>"
                                                        + Flow("a", "s", "work") + Flow("b", "work", "fine") +
                                                        Flow("c", "err", "broken");

            Run(content).Outcome.Should().Be("Fine");

            var failing = Run(content, failing: "work");

            failing.Outcome.Should().Be("Broken");
            failing.Steps.Select(s => s.Sentence).Should().Contain(t => t.Contains("fails, as you asked"));
        }

        [Fact]
        public void AFailingStepWithNoErrorBoundaryStopsTheWalk()
        {
            var content = "<bpmn:startEvent id=\"s\"/>" + Task("work", "jube.step.work") + "<bpmn:endEvent id=\"e\"/>"
                          + Flow("a", "s", "work") + Flow("b", "work", "e");

            Run(content, failing: "work").Problem!.Code.Should().Be("StepFailed");
        }

        [Fact]
        public void AToolStepIsSimulatedWithItsResolvedArgumentsAccessKindAndSuppliedResult()
        {
            var content = "<bpmn:startEvent id=\"s\"/>"
                          + Task("note", "jube.tool.CaseNoteInsert",
                              "<camunda:inputParameter name=\"caseId\" jube:variable=\"caseId\"/>"
                              + "<camunda:inputParameter name=\"note\">Reviewed by hand</camunda:inputParameter>"
                              + "<camunda:inputParameter name=\"bad\" jube:variable=\"nope\"/>")
                          + Task("read", "jube.tool.CaseGet") + Task("odd", "jube.tool.Unknown")
                          + "<bpmn:exclusiveGateway id=\"g\" default=\"toEnd\"/><bpmn:endEvent id=\"hit\" name=\"Hit\"/><bpmn:endEvent id=\"endNo\" name=\"No\"/>"
                          + Flow("a", "s", "note") + Flow("b", "note", "read") + Flow("c", "read", "odd")
                          + Flow("d", "odd", "g") + Flow("toHit", "g", "hit", "read_ok eq true")
                          + Flow("toEnd", "g", "endNo");

            var result = Run(content, new Dictionary<string, object?> { ["caseId"] = 42L },
                results: new Dictionary<string, string> { ["note"] = "{\"id\":9}", ["read"] = "{\"x\":1}" });

            result.Completed.Should().BeTrue();
            result.Outcome.Should().Be("Hit");
            result.Simulated.Select(x => (x.ElementId, x.Access)).Should()
                .Equal(("note", "Write"), ("read", "Read"), ("odd", "Unknown"));

            var note = result.Simulated.Single(x => x.ElementId == "note");

            note.Kind.Should().Be("tool");
            note.Target.Should().Be("CaseNoteInsert");
            note.Result.Should().Be("{\"id\":9}");
            note.Arguments.Should().Contain(a => a.Name == "caseId" && a.Value == "42")
                .And.Contain(a => a.Name == "note" && a.Value == "Reviewed by hand")
                .And.Contain(a => a.Name == "bad" && a.Value.StartsWith("(could not be worked out"));
            result.Steps.Single(s => s.ElementId == "note").Sentence.Should().Contain("it changes data").And
                .Contain("Nothing is run");
            result.Variables.Should().Contain(v => v.Name == "note_ok" && v.Value == "true")
                .And.Contain(v => v.Name == "note_result" && v.Value == "{\"id\":9}");
            result.Variables.Should().Contain(v => v.Name == "odd_result" && v.Value == "{}");
        }

        [Fact]
        public void AnInvalidSimulatedResultStopsTheWalk()
        {
            var content = "<bpmn:startEvent id=\"s\"/>" + Task("work", "jube.tool.CaseGet") +
                          "<bpmn:endEvent id=\"e\"/>"
                          + Flow("a", "s", "work") + Flow("b", "work", "e");

            Run(content, results: new Dictionary<string, string> { ["work"] = "{not json" })
                .Problem!.Code.Should().Be("SimulatedResultInvalid");
        }

        [Fact]
        public void NoticesAndAgentsAreRecordedAsWouldHappenAndAnAgentVerdictIsAppliedUnderTheStepPrefix()
        {
            var content = "<bpmn:startEvent id=\"s\"/>"
                          + Task("tell", "jube.notify.email",
                              "<camunda:inputParameter name=\"subject\">Hello</camunda:inputParameter>")
                          + Task("ask", "jube.agent.platform-ops",
                              "<camunda:inputParameter name=\"prompt\">Check</camunda:inputParameter>")
                          + "<bpmn:exclusiveGateway id=\"g\" default=\"fallback\"/><bpmn:endEvent id=\"ok\" name=\"OK\"/><bpmn:endEvent id=\"other\" name=\"Other\"/>"
                          + Flow("a", "s", "tell") + Flow("b", "tell", "ask") + Flow("c", "ask", "g")
                          + Flow("toOk", "g", "ok", "ask_verdict eq 'OK'") + Flow("fallback", "g", "other");

            var result = Run(content, results: new Dictionary<string, string> { ["ask"] = "{\"verdict\":\"OK\"}" });

            result.Outcome.Should().Be("OK");
            result.Steps.Single(s => s.ElementId == "tell").Sentence.Should().Contain("would send").And
                .Contain("Nothing is sent");
            result.Steps.Single(s => s.ElementId == "ask").Sentence.Should()
                .Contain("would ask the agent platform-ops");
            result.Simulated.Select(x => x.Kind).Should().Equal("notify", "agent");
        }

        [Fact]
        public void ABusinessRuleTaskIsRecordedAndKeepsTheSuppliedAnswerInItsResultVariable()
        {
            var content = "<bpmn:startEvent id=\"s\"/>"
                          + "<bpmn:businessRuleTask id=\"rule\" name=\"Find the queue\" camunda:decisionRef=\"routing\" camunda:decisionRefBinding=\"latest\" camunda:mapDecisionResult=\"singleEntry\" camunda:resultVariable=\"queue\"/>"
                          + "<bpmn:exclusiveGateway id=\"g\" default=\"standard\"/><bpmn:endEvent id=\"senior\" name=\"Senior\"/><bpmn:endEvent id=\"std\" name=\"Standard\"/>"
                          + Flow("a", "s", "rule") + Flow("b", "rule", "g") +
                          Flow("toSenior", "g", "senior", "queue eq 'senior'")
                          + Flow("standard", "g", "std");

            var answered = Run(content, results: new Dictionary<string, string> { ["rule"] = "\"senior\"" });

            answered.Outcome.Should().Be("Senior");
            answered.Simulated.Single().Should()
                .Match<ProcessDryRunSimulated>(x => x.Kind == "decision-table" && x.Target == "routing");

            var unanswered = Run(content);

            unanswered.Problem!.Code.Should().Be("ConditionNotEvaluated");
            unanswered.Steps.Single(s => s.ElementId == "rule").Sentence.Should().Contain("stays unset");
        }

        [Fact]
        public void ACallActivityAndASubProcessAreRecordedAndNotEntered()
        {
            var content =
                "<bpmn:startEvent id=\"s\"/><bpmn:callActivity id=\"call\" name=\"Child\" calledElement=\"child-process\"/>"
                + "<bpmn:subProcess id=\"sub\" name=\"Inner\"><bpmn:startEvent id=\"innerStart\"/><bpmn:endEvent id=\"innerEnd\"/>"
                + "<bpmn:sequenceFlow id=\"in1\" sourceRef=\"innerStart\" targetRef=\"innerEnd\"/></bpmn:subProcess>"
                + "<bpmn:endEvent id=\"e\"/>" + Flow("a", "s", "call") + Flow("b", "call", "sub") +
                Flow("c", "sub", "e");

            var result = Run(content);

            result.Completed.Should().BeTrue();
            result.Steps.Single(s => s.ElementId == "call").Sentence.Should()
                .Contain("would start the process 'child-process'");
            result.Steps.Single(s => s.ElementId == "sub").Sentence.Should().Contain("not walked");
            result.Unreached.Should().BeEmpty();
        }

        [Fact]
        public void ATerminateEndEventStopsEveryOtherBranch()
        {
            var content = "<bpmn:startEvent id=\"s\"/><bpmn:parallelGateway id=\"fork\"/>"
                          + "<bpmn:endEvent id=\"kill\" name=\"Killed\"><bpmn:terminateEventDefinition/></bpmn:endEvent>"
                          + Task("other", "jube.step.other") + "<bpmn:endEvent id=\"late\"/>"
                          + Flow("f0", "s", "fork") + Flow("f1", "fork", "kill") + Flow("f2", "fork", "other") +
                          Flow("f3", "other", "late");

            var result = Run(content);

            result.Outcome.Should().Be("Killed");
            result.Unreached.Select(u => u.ElementId).Should().Contain(["other", "late"]);
        }

        [Fact]
        public void ALoopWithNothingChangingIsDetectedAndReportedBeforeTheStepCap()
        {
            var content = "<bpmn:startEvent id=\"s\"/>" + Task("work", "jube.step.work")
                                                        + "<bpmn:exclusiveGateway id=\"g\"/><bpmn:endEvent id=\"e\"/>"
                                                        + Flow("a", "s", "work") + Flow("b", "work", "g") +
                                                        Flow("again", "g", "work", "1 eq 1");

            var result = Run(content);

            result.Completed.Should().BeFalse();
            result.Problem!.Code.Should().Be("LoopDetected");
            result.Steps.Count.Should().BeLessThan(ProcessDryRunner.MaximumSteps);
        }

        [Fact]
        public void ALoopThatKeepsGrowingMoreBranchesIsStoppedByTheStepCap()
        {
            var content =
                "<bpmn:startEvent id=\"s\"/><bpmn:exclusiveGateway id=\"m\"/><bpmn:parallelGateway id=\"fork\"/>"
                + Flow("a", "s", "m") + Flow("b", "m", "fork") + Flow("c", "fork", "m") + Flow("d", "fork", "m");

            var result = Run(content);

            result.Completed.Should().BeFalse();
            result.Problem!.Code.Should().Be("TooManySteps");
            result.Problem.Message.Should().Contain(ProcessDryRunner.MaximumSteps.ToString());
        }

        [Fact]
        public void ALoopThatEventuallyExitsFinishes()
        {
            var content = Branching.Replace("<bpmn:exclusiveGateway id=\"g\" name=\"Rejected?\" default=\"toOk\"/>",
                              string.Empty)
                          + Approval("again:Again|stop:Stop") + "<bpmn:exclusiveGateway id=\"g\" default=\"toOk\"/>"
                          + Flow("a", "s", "review") + Flow("b", "review", "g")
                          + Flow("toNo", "g", "noEnd", "review_outcome eq 'never'") + Flow("toOk", "g", "okEnd");

            Run(content).Completed.Should().BeTrue();
        }

        [Fact]
        public void ADiagramWithNoStartEventOrBrokenXmlIsReportedNotThrown()
        {
            runner.Run("not xml at all", ProcessDryRunInput.Empty).Problem!.Code.Should().Be("NotReadable");
            runner.Run(ProcessDocuments.Process("<bpmn:endEvent id=\"e\"/>"), ProcessDryRunInput.Empty)
                .Problem!.Code.Should().Be("NotReadable");
        }

        [Fact]
        public void ADoctypeIsNotProcessed()
        {
            const string hostile =
                "<?xml version=\"1.0\"?><!DOCTYPE x [<!ENTITY a \"b\">]><bpmn:definitions xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\"/>";

            runner.Run(hostile, ProcessDryRunInput.Empty).Problem!.Code.Should().Be("NotReadable");
        }

        [Fact]
        public void AnArrowToNowhereIsReported()
        {
            var content = "<bpmn:startEvent id=\"s\"/>" + Flow("a", "s", "ghost");

            Run(content).Problem!.Code.Should().Be("BrokenFlow");
        }

        [Fact]
        public void VariablesAreReportedInNameOrderAndLongValuesAreShortened()
        {
            var content = "<bpmn:startEvent id=\"s\"/><bpmn:endEvent id=\"e\"/>" + Flow("a", "s", "e");

            var result = Run(content, new Dictionary<string, object?>
            {
                ["zeta"] = 1L,
                ["alpha"] = new string('x', 2_000),
                ["mid"] = null,
                ["flag"] = false
            });

            result.Variables.Select(v => v.Name).Should().Equal("alpha", "flag", "mid", "zeta");
            result.Variables[0].Value.Length.Should().BeLessThan(600);
            result.Variables.Single(v => v.Name == "mid").Value.Should().Be("null");
            result.Variables.Single(v => v.Name == "flag").Value.Should().Be("false");
        }
    }
}