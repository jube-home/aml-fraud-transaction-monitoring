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
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Process.Guard;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessToolGuardTests
    {
        private static readonly ProcessDefinitionGuard guard = new(tools: new FakeCatalogue());

        private static string ToolProcess(string inputs, string topic = "jube.tool.CaseNoteInsert", bool boundary = true)
        {
            return ProcessDocuments.Process(
                "<bpmn:startEvent id=\"s\"/>"
                + $"<bpmn:serviceTask id=\"t\" name=\"Add note\" camunda:type=\"external\" camunda:topic=\"{topic}\">"
                + "<bpmn:documentation>Adds a note to the case.</bpmn:documentation>"
                + $"<bpmn:extensionElements><camunda:inputOutput>{inputs}</camunda:inputOutput></bpmn:extensionElements>"
                + "</bpmn:serviceTask>"
                + (boundary
                    ? "<bpmn:boundaryEvent id=\"b\" attachedToRef=\"t\"><bpmn:errorEventDefinition/></bpmn:boundaryEvent>"
                      + "<bpmn:endEvent id=\"e2\" name=\"Failed\"/><bpmn:sequenceFlow id=\"f3\" sourceRef=\"b\" targetRef=\"e2\"/>"
                    : string.Empty)
                + "<bpmn:endEvent id=\"e\" name=\"Done\"/>"
                + "<bpmn:sequenceFlow id=\"f1\" sourceRef=\"s\" targetRef=\"t\"/>"
                + "<bpmn:sequenceFlow id=\"f2\" sourceRef=\"t\" targetRef=\"e\"/>");
        }

        private static IEnumerable<string> Codes(GuardResult result)
        {
            return result.Findings.Select(f => f.Code);
        }

        [Fact]
        public void AToolStepWithItsRequiredInputsAndASavedResultIsAccepted()
        {
            var result = guard.Inspect(ProcessDocuments.Bpmn(ToolProcess(
                "<camunda:inputParameter name=\"caseId\">${caseId}</camunda:inputParameter>"
                + "<camunda:inputParameter name=\"text\">Looked at it</camunda:inputParameter>"
                + "<camunda:outputParameter name=\"note\">${t_result}</camunda:outputParameter>")));

            result.IsAccepted.Should().BeTrue(string.Join("; ", result.Findings.Select(f => f.Code + " " + f.Message)));
            result.Findings.Should().BeEmpty();
            result.Definition!.Topics.Should().Contain("jube.tool.CaseNoteInsert");
        }

        [Fact]
        public void AToolThatIsNotInTheRegistryIsRefusedAndSoIsAnyToolWhenThereIsNoRegistry()
        {
            var document = ProcessDocuments.Bpmn(ToolProcess(string.Empty, "jube.tool.DeleteEverything"));

            Codes(guard.Inspect(document)).Should().Contain("ToolNotAllowed");
            Codes(new ProcessDefinitionGuard().Inspect(ProcessDocuments.Bpmn(ToolProcess(string.Empty))))
                .Should().Contain("ToolNotAllowed");
        }

        [Fact]
        public void AnInputTheToolDoesNotTakeAMissingRequiredInputAndARepeatedInputAreEachRefused()
        {
            Codes(guard.Inspect(ProcessDocuments.Bpmn(ToolProcess(
                    "<camunda:inputParameter name=\"caseId\">1</camunda:inputParameter>"
                    + "<camunda:inputParameter name=\"surprise\">x</camunda:inputParameter>"))))
                .Should().Contain("ToolInputUnknown");

            var missing = guard.Inspect(ProcessDocuments.Bpmn(ToolProcess(string.Empty)));

            Codes(missing).Should().Contain("ToolInputMissing");
            missing.Findings.First(f => f.Code == "ToolInputMissing").Message.Should().Contain("'t'").And.Contain("caseId");

            Codes(guard.Inspect(ProcessDocuments.Bpmn(ToolProcess(
                    "<camunda:inputParameter name=\"caseId\">1</camunda:inputParameter>"
                    + "<camunda:inputParameter name=\"caseId\">2</camunda:inputParameter>"))))
                .Should().Contain("ToolInputDuplicate");
        }

        [Fact]
        public void AResultMayBeSavedUnderOnePlainNameOnly()
        {
            const string input = "<camunda:inputParameter name=\"caseId\">1</camunda:inputParameter>";

            Codes(guard.Inspect(ProcessDocuments.Bpmn(ToolProcess(
                    input + "<camunda:outputParameter name=\"a\">${t_result}</camunda:outputParameter>"
                    + "<camunda:outputParameter name=\"b\">${t_result}</camunda:outputParameter>"))))
                .Should().Contain("ToolOutputNotAllowed");

            Codes(guard.Inspect(ProcessDocuments.Bpmn(ToolProcess(
                    input + "<camunda:outputParameter name=\"not valid\">${t_result}</camunda:outputParameter>"))))
                .Should().Contain("ToolOutputNotAllowed");
        }

        [Fact]
        public void AnInputExpressionIsHeldToTheSameGrammarAsAnyOther()
        {
            Codes(guard.Inspect(ProcessDocuments.Bpmn(ToolProcess(
                    "<camunda:inputParameter name=\"caseId\">${T(java.lang.Runtime).getRuntime()}</camunda:inputParameter>"))))
                .Should().Contain("ExpressionNotAllowed");
        }

        [Fact]
        public void AToolStepNeedsAnErrorPathLikeAnyOtherStepThatCanBeRefused()
        {
            Codes(guard.Inspect(ProcessDocuments.Bpmn(ToolProcess(
                    "<camunda:inputParameter name=\"caseId\">1</camunda:inputParameter>", boundary: false))))
                .Should().Contain("ErrorBoundaryRequired");
        }

        [Fact]
        public void EveryUndocumentedElementIsAWarningThatNamesIt()
        {
            const string raw = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>"
                               + "<bpmn:definitions xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\" "
                               + "xmlns:camunda=\"http://camunda.org/schema/1.0/bpmn\" id=\"d\" targetNamespace=\"x\">"
                               + "<bpmn:process id=\"quiet\" isExecutable=\"true\" camunda:historyTimeToLive=\"7\">"
                               + "<bpmn:startEvent id=\"s\"/>"
                               + "<bpmn:serviceTask id=\"t\" camunda:type=\"external\" camunda:topic=\"jube.step.x\"/>"
                               + "<bpmn:boundaryEvent id=\"b\" attachedToRef=\"t\"><bpmn:errorEventDefinition/></bpmn:boundaryEvent>"
                               + "<bpmn:exclusiveGateway id=\"g\"/>"
                               + "<bpmn:intermediateCatchEvent id=\"w\"><bpmn:timerEventDefinition>"
                               + "<bpmn:timeDuration>P1D</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:intermediateCatchEvent>"
                               + "<bpmn:endEvent id=\"e\"/><bpmn:endEvent id=\"e2\" name=\"Named\"/>"
                               + "<bpmn:sequenceFlow id=\"f1\" sourceRef=\"s\" targetRef=\"t\"/>"
                               + "<bpmn:sequenceFlow id=\"f2\" sourceRef=\"t\" targetRef=\"g\"/>"
                               + "<bpmn:sequenceFlow id=\"f3\" sourceRef=\"g\" targetRef=\"w\"/>"
                               + "<bpmn:sequenceFlow id=\"f4\" name=\"Named flow\" sourceRef=\"g\" targetRef=\"e\"/>"
                               + "<bpmn:sequenceFlow id=\"f5\" sourceRef=\"w\" targetRef=\"e2\"/>"
                               + "<bpmn:sequenceFlow id=\"f6\" sourceRef=\"b\" targetRef=\"e2\"/>"
                               + "</bpmn:process></bpmn:definitions>";

            var result = guard.Inspect(ProcessDocuments.Bpmn(raw));

            result.IsAccepted.Should().BeTrue();

            var warnings = result.Findings.Where(f => f.IsWarning).ToList();

            warnings.Select(f => f.Code).Should().BeEquivalentTo(
            [
                "ProcessNeedsPurpose", "StepNeedsDocumentation", "GatewayNeedsDocumentation",
                "TimerNeedsDocumentation", "EndEventNeedsOutcome", "GatewayFlowNeedsName"
            ]);

            warnings.Single(f => f.Code == "StepNeedsDocumentation").Message.Should().Contain("'t'");
            warnings.Single(f => f.Code == "GatewayNeedsDocumentation").Message.Should().Contain("'g'");
            warnings.Single(f => f.Code == "TimerNeedsDocumentation").Message.Should().Contain("'w'");
            warnings.Single(f => f.Code == "EndEventNeedsOutcome").Message.Should().Contain("'e'");
            warnings.Single(f => f.Code == "GatewayFlowNeedsName").Message.Should().Contain("'f3'");
            warnings.Single(f => f.Code == "ProcessNeedsPurpose").Message.Should().Contain("'quiet'");
        }

        private sealed class FakeCatalogue : IProcessToolCatalogue
        {
            public ProcessToolSpec? Find(string toolName)
            {
                return toolName switch
                {
                    "CaseNoteInsert" => new ProcessToolSpec(toolName, true,
                    [
                        new ProcessToolParameterSpec("caseId", true), new ProcessToolParameterSpec("text", false)
                    ]),
                    _ => null
                };
            }
        }
    }
}
