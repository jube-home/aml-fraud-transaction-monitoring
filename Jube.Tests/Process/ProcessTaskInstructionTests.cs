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
using Jube.Process.Guard;
using Jube.Service.Process;
using Jube.Service.Process.Library;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessTaskInstructionTests
    {
        private static readonly ProcessDefinitionGuard guard =
            new(tools: Jube.Service.Process.Tools.ProcessToolRegistry.Default);

        private static string Task(string inner, string properties = "")
        {
            return "<bpmn:process xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\" "
                   + "xmlns:camunda=\"http://camunda.org/schema/1.0/bpmn\" id=\"p\">"
                   + "<bpmn:userTask id=\"review\">" + inner
                   + (properties.Length == 0
                       ? string.Empty
                       : "<bpmn:extensionElements><camunda:properties>" + properties
                                                                        + "</camunda:properties></bpmn:extensionElements>")
                   + "</bpmn:userTask></bpmn:process>";
        }

        private static string Property(string name, string value)
        {
            return $"<camunda:property name=\"{name}\" value=\"{value}\"/>";
        }

        [Fact]
        public void TheInstructionIsThePlainTextOfTheDocumentationTrimmedAndWithoutTags()
        {
            var xml = Task("<bpmn:documentation>\n   Call the  customer, then\n"
                           + "&lt;b&gt;record it&lt;/b&gt; in a note.  </bpmn:documentation>");

            ProcessTaskPolicies.Parse(xml)["review"].Documentation.Should()
                .Be("Call the customer, then record it in a note.");
        }

        [Fact]
        public void AnInstructionLongerThanSixHundredCharactersIsCutAtSixHundred()
        {
            var xml = Task("<bpmn:documentation>" + new string('x', 5000) + "</bpmn:documentation>");

            ProcessTaskPolicies.Parse(xml)["review"].Documentation.Should().HaveLength(600);

            var exact = Task("<bpmn:documentation>" + new string('y', 600) + "</bpmn:documentation>");

            ProcessTaskPolicies.Parse(exact)["review"].Documentation.Should().HaveLength(600);
        }

        [Fact]
        public void ABlankOrMissingInstructionIsNullAndAStepWithNothingToSayHasNoPolicy()
        {
            ProcessTaskPolicies.Parse(Task("<bpmn:documentation>  </bpmn:documentation>")).Should().BeEmpty();
            ProcessTaskPolicies.Parse(Task(string.Empty)).Should().BeEmpty();

            ProcessTaskPolicies.Parse(Task("<bpmn:documentation>Do it.</bpmn:documentation>"))["review"]
                .Documentation.Should().Be("Do it.");
        }

        [Fact]
        public void DeclaredOutcomesAreParsedWithTheOnesThatNeedAReasonAndTheMalformedOnesAreIgnored()
        {
            var xml = Task(string.Empty,
                Property("jube.outcomes",
                    "provided:Information provided|unobtainable:Cannot obtain|escalate:Escalate to a supervisor"
                    + "|Bad Key:Nope|nolabel:|:nokey|provided:Duplicate|noseparator")
                + Property("jube.outcomeNeedsReason", "escalate, unobtainable"));

            var outcomes = ProcessTaskPolicies.Parse(xml)["review"].Outcomes;

            outcomes.Select(o => o.Key).Should().Equal("provided", "unobtainable", "escalate");
            outcomes.Select(o => o.Label).Should()
                .Equal("Information provided", "Cannot obtain", "Escalate to a supervisor");
            outcomes.Select(o => o.NeedsReason).Should().Equal(false, true, true);
        }

        [Fact]
        public void ATaskThatDeclaresNoOutcomesHasNone()
        {
            ProcessTaskPolicies.Parse(Task("<bpmn:documentation>Do it.</bpmn:documentation>"))["review"]
                .Outcomes.Should().BeEmpty();
        }

        [Fact]
        public void EveryUserTaskInTheLibraryIsInstructedInPlainWordsAndTheGuardHasNothingToWarnAbout()
        {
            var checkedTasks = 0;

            foreach (var library in ProcessLibrary.Definitions.Where(d => d.Kind == ProcessDefinitionKind.Bpmn))
            {
                var tasks = XDocument.Parse(library.Xml).Descendants()
                    .Where(e => e.Name.LocalName == "userTask").Select(e => (string)e.Attribute("id")!).ToList();

                var policies = ProcessTaskPolicies.Parse(library.Xml);

                foreach (var task in tasks)
                {
                    policies.Should().ContainKey(task, $"{library.Key}.{task}");
                    policies[task].Documentation.Should().NotBeNullOrWhiteSpace($"{library.Key}.{task}");
                    policies[task].Documentation!.Length.Should().BeLessThanOrEqualTo(600);
                    policies[task].Documentation.Should().NotContain("<").And.NotContain("$");
                    checkedTasks++;
                }

                var result = guard.Inspect(ProcessDocuments.Bpmn(library.Xml, library.Name));

                result.IsAccepted.Should().BeTrue(library.Key);
                result.Findings.Should().BeEmpty($"{library.Key} must carry no warning");
            }

            checkedTasks.Should().BeGreaterThanOrEqualTo(10);
        }

        [Fact]
        public void TheLibraryOffersOutcomesWhereAGatewayRoutesOnThemAndNowhereElse()
        {
            var information = ProcessTaskPolicies.Parse(
                ProcessLibrary.Definitions.Single(d => d.Key == ProcessLibrary.RequestInformationKey).Xml);

            information["review"].Outcomes.Select(o => o.Key).Should().Equal("satisfied", "unsatisfied");
            information.Should().ContainKey("chase");
            information["chase"].Outcomes.Should().BeEmpty();

            var escalate = ProcessTaskPolicies.Parse(
                ProcessLibrary.Definitions.Single(d => d.Key == ProcessLibrary.EscalateOnBreachKey).Xml);

            escalate["review"].Outcomes.Select(o => o.Key).Should().Equal("resolved", "escalate");
            escalate["review"].Outcomes.Single(o => o.Key == "escalate").NeedsReason.Should().BeTrue();
            escalate["review"].Outcomes.Single(o => o.Key == "resolved").NeedsReason.Should().BeFalse();

            ProcessLibrary.Definitions.Single(d => d.Key == ProcessLibrary.RequestInformationKey).Xml
                .Should().Contain("review_outcome eq 'unsatisfied'").And.Contain("targetRef=\"chase\"");

            ProcessLibrary.Definitions.Single(d => d.Key == ProcessLibrary.EscalateOnBreachKey).Xml
                .Should().Contain("review_outcome eq 'escalate'");

            foreach (var key in new[]
                     {
                         ProcessLibrary.DecisionReviewKey, ProcessLibrary.DecisionTwoReviewsKey,
                         ProcessLibrary.ApprovalReviewKey, ProcessLibrary.TriageNewCaseKey
                     })
            {
                ProcessTaskPolicies.Parse(ProcessLibrary.Definitions.Single(d => d.Key == key).Xml).Values
                    .Should().OnlyContain(p => p.Outcomes.Count == 0, $"{key} still decides by approve or reject");
            }
        }
    }
}