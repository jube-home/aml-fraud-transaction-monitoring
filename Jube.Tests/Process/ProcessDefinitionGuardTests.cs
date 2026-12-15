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

using System.Linq;
using FluentAssertions;
using Jube.Process.Abstractions.Models;
using Jube.Process.Guard;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessDefinitionGuardTests
    {
        private static readonly ProcessDefinitionGuard guard = new();

        [Fact]
        public void APlainProcessIsAcceptedAndCarriesItsKeyHashAndHistoryLife()
        {
            var result = guard.Inspect(ProcessDocuments.Bpmn(ProcessDocuments.Plain()));

            result.IsAccepted.Should().BeTrue(string.Join("; ", result.Findings.Select(f => f.Code + " " + f.Message)));
            result.Definition!.DefinitionKey.Should().Be("demo");
            result.Definition.HistoryTimeToLiveDays.Should().Be(7);
            result.Definition.ContentHash.Should().HaveLength(64);
            result.Definition.GuardVersion.Should().Be(ProcessDefinitionGuard.CurrentVersion);
            result.Definition.TenantRegistryId.Should().Be(1);
        }

        [Fact]
        public void ADecisionTableIsAccepted()
        {
            var result = guard.Inspect(ProcessDocuments.DmnSubmission(ProcessDocuments.Dmn));

            result.IsAccepted.Should().BeTrue(string.Join("; ", result.Findings.Select(f => f.Code + " " + f.Message)));
            result.Definition!.DefinitionKey.Should().Be("risk_band");
        }

        [Theory]
        [InlineData(
            "<bpmn:scriptTask id=\"t\" scriptFormat=\"groovy\"><bpmn:script>1+1</bpmn:script></bpmn:scriptTask>",
            "ElementNotAllowed")]
        [InlineData("<bpmn:serviceTask id=\"t\" camunda:class=\"java.lang.Object\"/>", "AttributeNotAllowed")]
        [InlineData("<bpmn:serviceTask id=\"t\" camunda:delegateExpression=\"bean\"/>", "AttributeNotAllowed")]
        [InlineData("<bpmn:serviceTask id=\"t\" camunda:expression=\"x\"/>", "AttributeNotAllowed")]
        [InlineData("<bpmn:serviceTask id=\"t\" fluxnova:class=\"java.lang.Object\"/>", "AttributeNotAllowed")]
        [InlineData("<bpmn:serviceTask id=\"t\" camunda:type=\"external\" camunda:topic=\"jube.step.x\">"
                    + "<bpmn:extensionElements><camunda:executionListener class=\"x\" event=\"start\"/>"
                    + "</bpmn:extensionElements></bpmn:serviceTask>", "ExtensionElementNotAllowed")]
        [InlineData("<bpmn:serviceTask id=\"t\" camunda:type=\"external\" camunda:topic=\"jube.step.x\">"
                    + "<bpmn:extensionElements><fluxnova:executionListener class=\"x\" event=\"start\"/>"
                    + "</bpmn:extensionElements></bpmn:serviceTask>", "ExtensionElementNotAllowed")]
        [InlineData("<bpmn:exclusiveGateway id=\"g\"/><bpmn:sequenceFlow id=\"f\" sourceRef=\"g\" targetRef=\"g\">"
                    + "<bpmn:conditionExpression xsi:type=\"bpmn:tFormalExpression\">${execution.getProcessEngine()}"
                    + "</bpmn:conditionExpression></bpmn:sequenceFlow>", "DelimiterNotAllowed")]
        [InlineData("<bpmn:serviceTask id=\"t\" implementation=\"##WebService\"/>", "AttributeNotAllowed")]
        [InlineData("<bpmn:sendTask id=\"b\"/>", "ElementNotAllowed")]
        [InlineData("<evil:thing xmlns:evil=\"http://evil.example/ns\"/>", "UnknownNamespace")]
        [InlineData("<bpmn:startEvent id=\"s\" evil:go=\"1\" xmlns:evil=\"http://evil.example/ns\"/>",
            "UnknownNamespace")]
        [InlineData("<bpmn:serviceTask id=\"t\"/>", "ServiceTaskNotAllowed")]
        [InlineData("<bpmn:serviceTask id=\"t\" camunda:type=\"external\"/>", "ServiceTaskNotAllowed")]
        [InlineData("<bpmn:serviceTask id=\"t\" camunda:type=\"external\" camunda:topic=\"other.topic\"/>",
            "ServiceTaskNotAllowed")]
        [InlineData("<bpmn:serviceTask id=\"t\" camunda:type=\"external\" camunda:topic=\"jube.nothing.x\"/>",
            "ServiceTaskNotAllowed")]
        [InlineData("<bpmn:userTask id=\"u\" camunda:formKey=\"embedded:app:forms/x.html\"/>", "FormKeyNotAllowed")]
        [InlineData("<bpmn:userTask id=\"u\" camunda:candidateGroups=\"${groups}\"/>", "DelimiterNotAllowed")]
        [InlineData("<bpmn:userTask id=\"u\" camunda:assignee=\"kermit\"/>", "AttributeNotAllowed")]
        public void EveryHostileOrUnlistedConstructIsRejectedWithItsOwnFinding(string content, string expectedCode)
        {
            var result = guard.Inspect(ProcessDocuments.Bpmn(ProcessDocuments.Process(content)));

            result.IsAccepted.Should().BeFalse();
            result.Definition.Should().BeNull("a rejected document must never yield a deployable definition");
            result.Findings.Select(f => f.Code).Should().Contain(expectedCode);
        }

        [Fact]
        public void ADoctypeIsRefusedBeforeAnyEntityIsExpanded()
        {
            var xml = "<?xml version=\"1.0\"?><!DOCTYPE d [<!ENTITY x \"boom\">]>"
                      + ProcessDocuments.Plain().Replace("<?xml version=\"1.0\" encoding=\"UTF-8\"?>", string.Empty);

            var result = guard.Inspect(ProcessDocuments.Bpmn(xml));

            result.IsAccepted.Should().BeFalse();
            result.Findings.Select(f => f.Code).Should().Contain("Malformed");
        }

        [Fact]
        public void AnExpansionBombIsRefusedWithoutBeingExpanded()
        {
            const string xml = "<?xml version=\"1.0\"?><!DOCTYPE lolz [<!ENTITY a \"aaaaaaaaaa\">"
                               + "<!ENTITY b \"&a;&a;&a;&a;&a;&a;&a;&a;&a;&a;\">]><lolz>&b;&b;&b;&b;</lolz>";

            var result = guard.Inspect(ProcessDocuments.Bpmn(xml));

            result.IsAccepted.Should().BeFalse();
        }

        [Fact]
        public void MalformedXmlIsRefused()
        {
            guard.Inspect(ProcessDocuments.Bpmn("<bpmn:definitions")).Findings.Select(f => f.Code)
                .Should().Contain("Malformed");
        }

        [Fact]
        public void AProcessingInstructionIsRefused()
        {
            var xml = ProcessDocuments.Plain().Replace("<bpmn:startEvent", "<?pi do-something?><bpmn:startEvent");

            guard.Inspect(ProcessDocuments.Bpmn(xml)).Findings.Select(f => f.Code)
                .Should().Contain("ProcessingInstructionNotAllowed");
        }

        [Fact]
        public void AnEmptyDocumentAndAWrongRootAreRefused()
        {
            guard.Inspect(ProcessDocuments.Bpmn(string.Empty)).Findings.Select(f => f.Code).Should().Contain("Empty");

            guard.Inspect(ProcessDocuments.Bpmn("<root/>")).Findings.Select(f => f.Code)
                .Should().Contain("RootNotAllowed");

            guard.Inspect(new ProcessDefinitionSubmission(1, ProcessDefinitionKind.Dmn, "x",
                    System.Text.Encoding.UTF8.GetBytes(ProcessDocuments.Plain()))).Findings.Select(f => f.Code)
                .Should().Contain("RootNotAllowed", "a BPMN document must not be accepted as a decision table");
        }

        [Theory]
        [InlineData("")]
        [InlineData("camunda:historyTimeToLive=\"0\"")]
        [InlineData("camunda:historyTimeToLive=\"99999\"")]
        [InlineData("camunda:historyTimeToLive=\"soon\"")]
        public void EveryProcessMustDeclareAHistoryLifeInRange(string attributes)
        {
            var xml = ProcessDocuments.Process("<bpmn:startEvent id=\"s\"/>", "demo", attributes);

            guard.Inspect(ProcessDocuments.Bpmn(xml)).Findings.Select(f => f.Code)
                .Should().Contain("HistoryTimeToLiveRequired");
        }

        [Fact]
        public void TheFluxnovaNamespaceIsHeldToTheSameRulesAsCamunda()
        {
            var xml = ProcessDocuments.Process(
                "<bpmn:serviceTask id=\"t\" fluxnova:type=\"external\" fluxnova:topic=\"jube.notify.email\"/>", "demo",
                "fluxnova:historyTimeToLive=\"5\"");

            var result = guard.Inspect(ProcessDocuments.Bpmn(xml));

            result.IsAccepted.Should().BeTrue(string.Join("; ", result.Findings.Select(f => f.Code)));
            result.Definition!.HistoryTimeToLiveDays.Should().Be(5);
        }

        [Fact]
        public void ExactlyOneProcessIsRequired()
        {
            const string two = ProcessDocuments.BpmnHeader
                               + "<bpmn:process id=\"a\" camunda:historyTimeToLive=\"7\"/>"
                               + "<bpmn:process id=\"b\" camunda:historyTimeToLive=\"7\"/>" +
                               ProcessDocuments.BpmnFooter;

            guard.Inspect(ProcessDocuments.Bpmn(two)).Findings.Select(f => f.Code)
                .Should().Contain("OneProcessPerDefinition");

            const string none = ProcessDocuments.BpmnHeader + ProcessDocuments.BpmnFooter;

            guard.Inspect(ProcessDocuments.Bpmn(none)).Findings.Select(f => f.Code)
                .Should().Contain("OneProcessPerDefinition");
        }

        [Theory]
        [InlineData("1bad")]
        [InlineData("has space")]
        [InlineData("a;b")]
        public void AProcessKeyMustBeSafe(string id)
        {
            var xml = ProcessDocuments.Plain(id: id);

            guard.Inspect(ProcessDocuments.Bpmn(xml)).IsAccepted.Should().BeFalse();
        }

        [Theory]
        [InlineData("")]
        [InlineData("..\\evil")]
        [InlineData("a/b")]
        public void ADefinitionNameMustBeSafe(string name)
        {
            guard.Inspect(ProcessDocuments.Bpmn(ProcessDocuments.Plain(), name)).Findings.Select(f => f.Code)
                .Should().Contain("NameNotAllowed");
        }

        [Fact]
        public void TheDocumentSizeElementCountAndDepthAreCapped()
        {
            var small = new ProcessDefinitionGuard(new GuardLimits(MaxElements: 3));

            small.Inspect(ProcessDocuments.Bpmn(ProcessDocuments.Plain())).Findings.Select(f => f.Code)
                .Should().Contain("DocumentTooLarge");

            var shallow = new ProcessDefinitionGuard(new GuardLimits(MaxDepth: 1));

            shallow.Inspect(ProcessDocuments.Bpmn(ProcessDocuments.Plain())).Findings.Select(f => f.Code)
                .Should().Contain("DocumentTooDeep");

            var tiny = new ProcessDefinitionGuard(new GuardLimits(MaxBytes: 100));

            tiny.Inspect(ProcessDocuments.Bpmn(ProcessDocuments.Plain())).Findings.Select(f => f.Code)
                .Should().Contain("DocumentTooLarge");
        }

        [Fact]
        public void ADecisionTableMayNotUseAnotherExpressionLanguage()
        {
            var xml = ProcessDocuments.Dmn.Replace("<inputExpression ",
                "<inputExpression expressionLanguage=\"groovy\" ");

            guard.Inspect(ProcessDocuments.DmnSubmission(xml)).Findings.Select(f => f.Code)
                .Should().Contain("AttributeNotAllowed");

            var scripted = ProcessDocuments.Dmn.Replace("<text>score</text>", "<text>${score}</text>");

            guard.Inspect(ProcessDocuments.DmnSubmission(scripted)).Findings.Select(f => f.Code)
                .Should().Contain("DelimiterNotAllowed");
        }

        [Fact]
        public void TheNamespaceAttributeTheEngineNeedsIsRequiredSoTheAuthorHearsAtUploadNotAtDeploy()
        {
            var bpmn = ProcessDocuments.Plain().Replace("targetNamespace=\"http://jube.test/process\"", string.Empty);

            guard.Inspect(ProcessDocuments.Bpmn(bpmn)).Findings.Select(f => f.Code)
                .Should().Contain("NamespaceAttributeRequired");

            var dmn = ProcessDocuments.Dmn.Replace("namespace=\"http://jube.test/dmn\"", string.Empty);

            guard.Inspect(ProcessDocuments.DmnSubmission(dmn)).Findings.Select(f => f.Code)
                .Should().Contain("NamespaceAttributeRequired");
        }

        [Fact]
        public void ADecisionMustDeclareAHistoryLifeToo()
        {
            var dmn = ProcessDocuments.Dmn.Replace(" camunda:historyTimeToLive=\"7\"", string.Empty);

            guard.Inspect(ProcessDocuments.DmnSubmission(dmn)).Findings.Select(f => f.Code)
                .Should().Contain("HistoryTimeToLiveRequired");
        }

        [Fact]
        public void AFindingCarriesTheLineAndColumnOfTheOffendingElement()
        {
            var xml = ProcessDocuments.Process("<bpmn:scriptTask id=\"t\"/>");

            var finding = guard.Inspect(ProcessDocuments.Bpmn(xml)).Findings.First(f => f.Code == "ElementNotAllowed");

            finding.Line.Should().BeGreaterThan(0);
            finding.Column.Should().BeGreaterThan(0);
        }

        private static ProcessDefinitionSubmission WithUserTask(string inner, string extra = "")
        {
            return ProcessDocuments.Bpmn(ProcessDocuments.Process(
                "<bpmn:startEvent id=\"s\"/><bpmn:userTask id=\"u\" name=\"Check it\" camunda:candidateGroups=\"analysts\">"
                + inner + "</bpmn:userTask><bpmn:endEvent id=\"e\" name=\"Done\"/>" + extra
                + "<bpmn:sequenceFlow id=\"f1\" sourceRef=\"s\" targetRef=\"u\"/>"
                + "<bpmn:sequenceFlow id=\"f2\" sourceRef=\"u\" targetRef=\"e\"/>"));
        }

        [Fact]
        public void AUserTaskThatSaysNothingIsAWarningThatNamesItAndDoesNotRefuseTheDocument()
        {
            var result = guard.Inspect(WithUserTask(string.Empty));

            result.IsAccepted.Should().BeTrue("a warning must not stop the document being stored");
            result.Definition.Should().NotBeNull();

            var finding = result.Findings.Should().ContainSingle().Which;

            finding.Code.Should().Be("UserTaskNeedsInstruction");
            finding.IsWarning.Should().BeTrue();
            finding.Message.Should().Contain("'u'").And.Contain("Check it");
            finding.Line.Should().BeGreaterThan(0);
        }

        [Fact]
        public void BlankDocumentationIsNoInstructionAndRealDocumentationSilencesTheWarning()
        {
            guard.Inspect(WithUserTask("<bpmn:documentation>   </bpmn:documentation>")).Findings
                .Select(f => f.Code).Should().Equal("UserTaskNeedsInstruction");

            guard.Inspect(WithUserTask("<bpmn:documentation></bpmn:documentation>")).Findings
                .Select(f => f.Code).Should().Equal("UserTaskNeedsInstruction");

            guard.Inspect(WithUserTask("<bpmn:documentation>Check the file and press Done.</bpmn:documentation>"))
                .Findings.Should().BeEmpty();
        }

        [Fact]
        public void DocumentationOnSomeOtherElementDoesNotInstructTheUserTask()
        {
            var result = guard.Inspect(WithUserTask(string.Empty,
                "<bpmn:serviceTask id=\"x\" camunda:type=\"external\" camunda:topic=\"jube.step.demo\">"
                + "<bpmn:documentation>Not for the person.</bpmn:documentation></bpmn:serviceTask>"
                + "<bpmn:boundaryEvent id=\"b\" attachedToRef=\"x\"><bpmn:errorEventDefinition/></bpmn:boundaryEvent>"));

            result.Findings.Where(f => f.IsWarning).Select(f => f.Code).Should().Equal("UserTaskNeedsInstruction");
        }

        [Fact]
        public void EveryUndocumentedUserTaskGetsItsOwnWarningAndABlockingFindingStaysBlocking()
        {
            var two = ProcessDocuments.Bpmn(ProcessDocuments.Process(
                "<bpmn:userTask id=\"a\"/><bpmn:userTask id=\"b\"><bpmn:documentation>Do b.</bpmn:documentation>"
                + "</bpmn:userTask><bpmn:userTask id=\"c\"/>"));

            var result = guard.Inspect(two);

            result.IsAccepted.Should().BeTrue();
            result.Findings.Select(f => f.Message).Should().HaveCount(2);
            result.Findings.Should().OnlyContain(f => f.IsWarning);

            var refused = guard.Inspect(WithUserTask(string.Empty, "<bpmn:scriptTask id=\"t\"/>"));

            refused.IsAccepted.Should().BeFalse();
            refused.Findings.Where(f => !f.IsWarning).Select(f => f.Code).Should().Contain("ElementNotAllowed");
        }
    }
}