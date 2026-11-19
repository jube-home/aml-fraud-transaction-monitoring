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
using Jube.Process.Guard;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessBusinessDueGuardTests
    {
        private readonly ProcessDefinitionGuard guard = new();

        private static string Document(string properties, string task = "userTask")
        {
            return ProcessDocuments.Process(
                "<bpmn:startEvent id=\"s\"/>"
                + $"<bpmn:{task} id=\"u\" camunda:candidateGroups=\"analysts\">"
                + "<bpmn:documentation>Review the case and press Done.</bpmn:documentation>"
                + "<bpmn:extensionElements><camunda:properties>" + properties
                + "</camunda:properties></bpmn:extensionElements></bpmn:" + task + ">"
                + "<bpmn:endEvent id=\"e\" name=\"Done\"/>"
                + "<bpmn:sequenceFlow id=\"f1\" sourceRef=\"s\" targetRef=\"u\"/>"
                + "<bpmn:sequenceFlow id=\"f2\" sourceRef=\"u\" targetRef=\"e\"/>");
        }

        private static string Property(string name, string value)
        {
            return $"<camunda:property name=\"{name}\" value=\"{value}\"/>";
        }

        [Theory]
        [InlineData("PT8H")]
        [InlineData("P2D")]
        [InlineData("PT90M")]
        [InlineData("P365D")]
        public void AWorkingHoursDueTimeOnAUserTaskIsAccepted(string duration)
        {
            var result = guard.Inspect(ProcessDocuments.Bpmn(Document(Property("jube.dueBusiness", duration))));

            result.IsAccepted.Should().BeTrue(string.Join("; ", result.Findings.Select(f => f.Code + " " + f.Message)));
        }

        [Theory]
        [InlineData("soon")]
        [InlineData("PT0S")]
        [InlineData("-PT1H")]
        [InlineData("P366D")]
        [InlineData("")]
        public void AWorkingHoursDueTimeThatIsNotAPositiveReasonableDurationIsRefused(string duration)
        {
            var result = guard.Inspect(ProcessDocuments.Bpmn(Document(Property("jube.dueBusiness", duration))));

            result.IsAccepted.Should().BeFalse();
            result.Findings.Select(f => f.Code).Should().Contain("DueBusinessNotAllowed");
        }

        [Fact]
        public void ADueTimeInWallClockAndInWorkingHoursOnOneStepIsRefusedInEitherOrder()
        {
            foreach (var properties in new[]
                     {
                         Property("jube.due", "PT1H") + Property("jube.dueBusiness", "PT8H"),
                         Property("jube.dueBusiness", "PT8H") + Property("jube.due", "PT1H")
                     })
            {
                var result = guard.Inspect(ProcessDocuments.Bpmn(Document(properties)));

                result.IsAccepted.Should().BeFalse();
                result.Findings.Select(f => f.Code).Should().Contain("DueBusinessConflict");
            }
        }

        [Fact]
        public void TwoStepsMayEachChooseADifferentKindOfDueTime()
        {
            var xml = ProcessDocuments.Process(
                "<bpmn:startEvent id=\"s\"/>"
                + "<bpmn:userTask id=\"a\" camunda:candidateGroups=\"analysts\"><bpmn:documentation>First.</bpmn:documentation>"
                + "<bpmn:extensionElements><camunda:properties>" + Property("jube.due", "PT1H")
                + "</camunda:properties></bpmn:extensionElements></bpmn:userTask>"
                + "<bpmn:userTask id=\"b\" camunda:candidateGroups=\"analysts\"><bpmn:documentation>Second.</bpmn:documentation>"
                + "<bpmn:extensionElements><camunda:properties>" + Property("jube.dueBusiness", "PT8H")
                + "</camunda:properties></bpmn:extensionElements></bpmn:userTask>"
                + "<bpmn:endEvent id=\"e\" name=\"Done\"/>"
                + "<bpmn:sequenceFlow id=\"f1\" sourceRef=\"s\" targetRef=\"a\"/>"
                + "<bpmn:sequenceFlow id=\"f2\" sourceRef=\"a\" targetRef=\"b\"/>"
                + "<bpmn:sequenceFlow id=\"f3\" sourceRef=\"b\" targetRef=\"e\"/>");

            var result = guard.Inspect(ProcessDocuments.Bpmn(xml));

            result.IsAccepted.Should().BeTrue(string.Join("; ", result.Findings.Select(f => f.Code + " " + f.Message)));
        }

        [Fact]
        public void AWorkingHoursDueTimeOnAnythingButAUserTaskIsRefused()
        {
            var xml = ProcessDocuments.Process(
                "<bpmn:startEvent id=\"s\"/>"
                + "<bpmn:serviceTask id=\"t\" camunda:type=\"external\" camunda:topic=\"jube.step.demo\">"
                + "<bpmn:documentation>Does the step.</bpmn:documentation>"
                + "<bpmn:extensionElements><camunda:properties>" + Property("jube.dueBusiness", "PT8H")
                + "</camunda:properties></bpmn:extensionElements></bpmn:serviceTask>"
                + "<bpmn:boundaryEvent id=\"b\" attachedToRef=\"t\"><bpmn:errorEventDefinition/></bpmn:boundaryEvent>"
                + "<bpmn:endEvent id=\"e\" name=\"Done\"/><bpmn:endEvent id=\"e2\" name=\"Failed\"/>"
                + "<bpmn:sequenceFlow id=\"f1\" sourceRef=\"s\" targetRef=\"t\"/>"
                + "<bpmn:sequenceFlow id=\"f2\" sourceRef=\"t\" targetRef=\"e\"/>"
                + "<bpmn:sequenceFlow id=\"f3\" sourceRef=\"b\" targetRef=\"e2\"/>");

            var result = guard.Inspect(ProcessDocuments.Bpmn(xml));

            result.IsAccepted.Should().BeFalse();
            result.Findings.Select(f => f.Code).Should().Contain("DueBusinessNotAllowed");
        }
    }
}
