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
using System.Xml.Linq;
using FluentAssertions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process.Library;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessLibraryStepNotesTests
    {
        private static readonly XNamespace bpmn = "http://www.omg.org/spec/BPMN/20100524/MODEL";

        private static readonly string[] steps =
        [
            "startEvent", "endEvent", "userTask", "manualTask", "serviceTask", "sendTask", "scriptTask",
            "businessRuleTask", "callActivity", "subProcess", "intermediateCatchEvent", "intermediateThrowEvent",
            "boundaryEvent", "exclusiveGateway", "inclusiveGateway", "parallelGateway", "eventBasedGateway",
            "receiveTask"
        ];

        [Fact]
        public void EveryStepOfEveryLibraryProcessExplainsItselfInTheDiagram()
        {
            var checkedSteps = 0;

            foreach (var library in ProcessLibrary.Definitions.Where(d => d.Kind == ProcessDefinitionKind.Bpmn))
            {
                var elements = XDocument.Parse(library.Xml).Descendants()
                    .Where(e => e.Name.Namespace == bpmn && steps.Contains(e.Name.LocalName));

                foreach (var element in elements)
                {
                    var note = element.Element(bpmn + "documentation")?.Value ?? string.Empty;

                    note.Should()
                        .NotBeNullOrWhiteSpace($"{library.Key}.{(string?)element.Attribute("id")} has no description");
                    note.Length.Should().BeLessThanOrEqualTo(600, $"{library.Key}.{(string?)element.Attribute("id")}");
                    checkedSteps++;
                }
            }

            checkedSteps.Should().BeGreaterThan(250);
        }

        [Fact]
        public void AFailureRouteSaysItIsAFailureRouteAndAStartSaysWhatStartsIt()
        {
            var xml = XDocument.Parse(ProcessLibrary.Definitions.Single(d => d.Key == ProcessLibrary.DecisionReviewKey)
                .Xml);

            xml.Descendants(bpmn + "boundaryEvent").Single(e => (string?)e.Attribute("id") == "applyFailed")
                .Element(bpmn + "documentation")!.Value.Should().Be(ProcessLibraryNotes.StepFailed);

            xml.Descendants(bpmn + "startEvent").Single().Element(bpmn + "documentation")!.Value
                .Should().StartWith("A decision request is made on a case");
        }

        [Fact]
        public void AnEndingNamesWhatHappenedInThePlainWordsOfTheAuthor()
        {
            var xml = XDocument.Parse(ProcessLibrary.Definitions.Single(d => d.Key == ProcessLibrary.DecisionReviewKey)
                .Xml);

            xml.Descendants(bpmn + "endEvent").Single(e => (string?)e.Attribute("id") == "doneExpired")
                .Element(bpmn + "documentation")!.Value.Should().Contain("expired");
        }
    }
}