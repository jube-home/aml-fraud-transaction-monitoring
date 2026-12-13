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
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.AskJooby.Agents.Basic;
using Jube.Process.Guard;
using Jube.Service.Repository.ProcessDefinition;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessElementTemplatesTests
    {
        private static readonly ProcessDefinitionGuard guard = new();

        private static JArray Templates(params (string Key, string Name)[] agents)
        {
            return JArray.Parse(ProcessElementTemplates.Build(agents));
        }

        private static string ServiceTaskDiagram(string topic)
        {
            return ProcessDocuments.Process(
                "<bpmn:startEvent id=\"s\"/><bpmn:serviceTask id=\"t\" camunda:type=\"external\" "
                + $"camunda:topic=\"{topic}\"/><bpmn:boundaryEvent id=\"b\" attachedToRef=\"t\">"
                + "<bpmn:errorEventDefinition/></bpmn:boundaryEvent>");
        }

        [Fact]
        public void TheTemplatesCoverAgentCaseNotificationAndFormStepsInTheEditorsOwnSchema()
        {
            var templates = Templates(("case-analyst", "Case analyst"));

            templates.Select(t => t["id"]!.Value<string>()).Should().Equal(
                "jube.agent", "jube.case", "jube.notify", "jube.decision", "jube.approval", "jube.caseform");

            templates.Should()
                .OnlyContain(t => t["$schema"]!.Value<string>()!.Contains("element-templates-json-schema"));
            templates.Should().OnlyContain(t => t["appliesTo"]!.HasValues && t["properties"]!.HasValues);
        }

        [Fact]
        public void EveryServiceStepIsAnExternalTaskWhoseTopicComesFromAFixedChoiceList()
        {
            var templates = Templates(("case-analyst", "Case analyst"), ("web-researcher", "Web researcher"));

            foreach (var template in templates.Where(t => t["appliesTo"]![0]!.Value<string>() == "bpmn:ServiceTask"))
            {
                var properties = (JArray)template["properties"]!;

                properties.Should().Contain(p => p["binding"]!["name"]!.Value<string>() == "camunda:type"
                                                 && p["value"]!.Value<string>() == "external");

                var topic = properties.Single(p => p["binding"]!["name"]!.Value<string>() == "camunda:topic");

                topic["type"]!.Value<string>().Should().Be("Dropdown",
                    "an author picks a topic from the list rather than typing one");
            }

            templates[0]["properties"]![1]!["choices"]!.Select(c => c["value"]!.Value<string>()).Should().Equal(
                "jube.agent.case-analyst", "jube.agent.web-researcher");
        }

        [Fact]
        public void EveryTopicATemplateCanEmitIsOneTheGuardAccepts()
        {
            var templates = Templates(("case-analyst", "Case analyst"));

            var topics = templates
                .Where(t => t["appliesTo"]![0]!.Value<string>() == "bpmn:ServiceTask")
                .SelectMany(t => ((JArray)t["properties"]!)
                    .Single(p => p["binding"]!["name"]!.Value<string>() == "camunda:topic")["choices"]!
                    .Select(c => c["value"]!.Value<string>()!))
                .ToList();

            topics.Should().NotBeEmpty();

            foreach (var topic in topics)
            {
                var result = guard.Inspect(ProcessDocuments.Bpmn(ServiceTaskDiagram(topic)));

                result.IsAccepted.Should()
                    .BeTrue($"{topic}: " + string.Join("; ", result.Findings.Select(f => f.Message)));
            }
        }

        [Fact]
        public void EveryAgentTheCatalogueCanOfferProducesATopicTheGuardAccepts()
        {
            var agents = AgentDefinitions.All.Where(a => !a.Value.IsInternal).Select(a => a.Key).ToList();

            agents.Should().NotBeEmpty();

            var templates = Templates([.. agents.Select(a => (a, a))]);

            var choices = templates[0]["properties"]![1]!["choices"]!.Select(c => c["value"]!.Value<string>()!)
                .ToList();

            choices.Should().HaveCount(agents.Count);

            foreach (var topic in choices)
            {
                guard.Inspect(ProcessDocuments.Bpmn(ServiceTaskDiagram(topic))).IsAccepted.Should().BeTrue(
                    $"an agent named like {topic} must be usable in a diagram");
            }
        }

        [Fact]
        public void TheFormTemplateConstrainsTheFormKeyToTheShapeTheGuardRequires()
        {
            var form = Templates().Single(t => t["id"]!.Value<string>() == "jube.caseform");

            var key = ((JArray)form["properties"]!).Single(p =>
                p["binding"]!["name"]!.Value<string>() == "camunda:formKey");

            var pattern = key["constraints"]!["pattern"]!["value"]!.Value<string>()!;

            Regex.IsMatch("jube-case-form:123e4567-e89b-12d3-a456-426614174000", pattern).Should().BeTrue();
            Regex.IsMatch("embedded:app:forms/x.html", pattern).Should().BeFalse();
        }
    }
}