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
using System.Linq;
using FluentAssertions;
using Jube.Process.Guard;
using Jube.Service.Process;
using Jube.Service.Process.Library;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessStartFormDeclarationTests
    {
        private const string Guid1 = "7d2f6b3e-4c19-4f0a-9a52-3b8e1d6c5a47";

        private static readonly ProcessDefinitionGuard guard = new();

        private static string Document(string startForm, string? variables = null, string perTask = "")
        {
            var properties = (startForm.Length == 0
                                 ? string.Empty
                                 : $"<camunda:property name=\"jube.startForm\" value=\"{startForm}\"/>")
                             + (variables is null
                                 ? string.Empty
                                 : $"<camunda:property name=\"jube.startFormVariables\" value=\"{variables}\"/>");

            var extension = properties.Length == 0
                ? string.Empty
                : $"<bpmn:extensionElements><camunda:properties>{properties}</camunda:properties></bpmn:extensionElements>";

            return ProcessDocuments.Process(extension + "<bpmn:startEvent id=\"s\"/>"
                                                      + "<bpmn:userTask id=\"u\" camunda:candidateGroups=\"analysts\"><bpmn:documentation>Do it.</bpmn:documentation>"
                                                      + perTask + "</bpmn:userTask><bpmn:endEvent id=\"e\"/>"
                                                      + "<bpmn:sequenceFlow id=\"f1\" sourceRef=\"s\" targetRef=\"u\"/>"
                                                      + "<bpmn:sequenceFlow id=\"f2\" sourceRef=\"u\" targetRef=\"e\"/>");
        }

        [Fact]
        public void TheStartFormAndItsVariablesAreReadFromThePropertiesOfTheProcess()
        {
            var declaration = ProcessStartForm.Parse(Document(Guid1, "to=To|note=Note"))!;

            declaration.FormGuid.Should().Be(Guid.Parse(Guid1));
            declaration.Mappings.Select(m => (m.Variable, m.Field)).Should().Equal(("to", "To"), ("note", "Note"));
        }

        [Fact]
        public void AProcessWithoutAStartFormOrWithAFormOnATaskInsteadHasNone()
        {
            ProcessStartForm.Parse(Document(string.Empty)).Should().BeNull();
            ProcessStartForm.Parse(Document(string.Empty, "to=To")).Should().BeNull();

            var onTask = Document(string.Empty, null, "<bpmn:extensionElements><camunda:properties>"
                                                      + $"<camunda:property name=\"jube.startForm\" value=\"{Guid1}\"/>"
                                                      + "</camunda:properties></bpmn:extensionElements>");

            ProcessStartForm.Parse(onTask).Should().BeNull();
            ProcessStartForm.Parse("not xml").Should().BeNull();
        }

        [Fact]
        public void AFormWithoutVariablesCollectsNothingIntoTheProcess()
        {
            ProcessStartForm.Parse(Document(Guid1))!.Mappings.Should().BeEmpty();
        }

        [Fact]
        public void TheGuardAcceptsAStartFormAndItsVariables()
        {
            var result = guard.Inspect(ProcessDocuments.Bpmn(Document(Guid1, "to=To|note=Note")));

            result.IsAccepted.Should().BeTrue(string.Join("; ", result.Findings.Select(f => f.Code + " " + f.Message)));
        }

        [Theory]
        [InlineData("not-a-guid", null, "StartFormNotAllowed")]
        [InlineData("7d2f6b3e-4c19-4f0a-9a52-3b8e1d6c5a47x", null, "StartFormNotAllowed")]
        [InlineData(Guid1, "bad name=To", "StartFormVariablesNotAllowed")]
        [InlineData(Guid1, "jubeThing=To", "StartFormVariablesNotAllowed")]
        [InlineData(Guid1, "to=To|to=Other", "StartFormVariablesNotAllowed")]
        [InlineData(Guid1, "to", "StartFormVariablesNotAllowed")]
        [InlineData(Guid1, "to=", "StartFormVariablesNotAllowed")]
        public void TheGuardRefusesAStartFormThatIsNotAGuidAndVariablesThatBreakTheRules(
            string startForm, string? variables, string expected)
        {
            var result = guard.Inspect(ProcessDocuments.Bpmn(Document(startForm, variables)));

            result.IsAccepted.Should().BeFalse();
            result.Findings.Select(f => f.Code).Should().Contain(expected);
        }

        [Fact]
        public void TheGuardRefusesMoreThanTwentyStartFormVariables()
        {
            var twenty = string.Join('|', Enumerable.Range(1, 20).Select(i => $"v{i}=F{i}"));
            var tooMany = twenty + "|v21=F21";

            guard.Inspect(ProcessDocuments.Bpmn(Document(Guid1, twenty))).IsAccepted.Should().BeTrue();
            guard.Inspect(ProcessDocuments.Bpmn(Document(Guid1, tooMany))).Findings.Select(f => f.Code)
                .Should().Contain("StartFormVariablesNotAllowed");
        }

        [Fact]
        public void TheGuardRefusesAStartFormPropertyOnATaskBecauseItBelongsOnTheProcess()
        {
            const string onTask = "<bpmn:extensionElements><camunda:properties>"
                                  + $"<camunda:property name=\"jube.startForm\" value=\"{Guid1}\"/>"
                                  + "</camunda:properties></bpmn:extensionElements>";

            var result = guard.Inspect(ProcessDocuments.Bpmn(Document(string.Empty, null, onTask)));

            result.IsAccepted.Should().BeFalse();
            result.Findings.Select(f => f.Code).Should().Contain("StartFormNotAllowed");
        }

        [Fact]
        public void ThePlatformHealthReviewAsksForItsRecipientsOnItsStartFormAndStillPassesTheGuard()
        {
            var library = ProcessLibrary.Definitions.Single(d => d.Key == ProcessLibrary.PlatformHealthReviewKey);
            var result = guard.Inspect(ProcessDocuments.Bpmn(library.Xml));

            result.IsAccepted.Should().BeTrue(string.Join("; ", result.Findings.Select(f => f.Code + " " + f.Message)));

            var declaration = ProcessStartForm.Parse(library.Xml)!;

            declaration.FormGuid.Should().Be(Guid.Parse(ProcessLibrary.PlatformHealthStartFormGuid));
            declaration.Mappings.Select(m => (m.Variable, m.Field)).Should().Equal(("to", "to"));
        }

        [Fact]
        public void TheValuesOfAStartFormReachTheProcessWithTheirTypes()
        {
            var mappings = ProcessFormVariables.Parse("to=to|count=Count|ratio=Ratio|ok=Ok");

            var values = ProcessFormVariables.CollectValues(mappings,
                new System.Collections.Generic.Dictionary<string, object?>
                {
                    ["to"] = "ops@example.invalid",
                    ["Count"] = 3,
                    ["Ratio"] = 0.5,
                    ["Ok"] = true
                }, Infrastructure.TestLog.NoOp);

            values["to"].Should().Be("ops@example.invalid");
            values["count"].Should().Be(3L);
            values["ratio"].Should().Be(0.5);
            values["ok"].Should().Be(true);
        }
    }
}