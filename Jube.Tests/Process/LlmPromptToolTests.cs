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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code.AskJooby;
using Jube.AskJooby.Agents.Basic;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process.DryRun;
using Jube.Service.Process.DryRun.Models;
using Jube.Service.Process.Tools;
using Jube.Test.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Catalogue = Jube.Service.Agent.ServiceToolCatalogue.ServiceToolCatalogue;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class LlmPromptToolTests
    {
        [Fact]
        public void TheToolIsOfferedToProcessesInItsOwnGroupAndIsNoAgentTool()
        {
            var entry = ProcessToolRegistry.Default.Entry("LlmPrompt")!;

            entry.Group.Should().Be("Language model");
            entry.IsWrite.Should().BeTrue();
            entry.NativeTopic.Should().Be(ProcessTopicCatalogue.LlmPrompt);
            entry.RequiredPermissions.Should().Equal(65);
            entry.Parameters.Single(p => p.Name == "prompt").Multiline.Should().BeTrue();
            entry.Parameters.Where(p => !p.Required).Select(p => p.Name)
                .Should().Contain(ProcessNativeTools.LlmTokenInputs);
            ProcessToolGroups.Order.ToList().IndexOf("Language model")
                .Should().Be(ProcessToolGroups.Order.ToList().IndexOf("Notifications") + 1);
            Catalogue.All.Select(d => d.Name).Should().NotContain("LlmPrompt");
            AgentDefinitions.All.Keys.Should().NotContain("LlmPrompt");
        }

        [Theory]
        [InlineData("False")]
        [InlineData("True")]
        public async Task WithAskJoobyOffOrNoChatClientTheRunnerSaysSoAsync(string enabled)
        {
            var runner = new AskJoobyLlmPromptRunner(new ServiceCollection().BuildServiceProvider(),
                TestDynamicEnvironment.Create(new Dictionary<string, string> { ["EnableAskJooby"] = enabled }),
                TestLog.NoOp, null!, null!);

            var result = await runner.RunAsync(new LlmPromptRequest(1, "alice", "Summarise.", [], "text",
                "process:1:2"), CancellationToken.None);

            result.Status.Should().Be(LlmPromptStatus.Unavailable);
            result.Text.Should().Contain("not switched on");
        }

        [Theory]
        [InlineData("{\"urgency\":\"high\"}", "High")]
        [InlineData("{\"urgency\":\"low\"}", "Other")]
        [InlineData("", "Other")]
        public void TryItSimulatesTheStepFromTheSampleAnswerAndBranchesOnTheNamedValue(string sample, string end)
        {
            const string content =
                "<bpmn:startEvent id=\"s\"/>"
                + "<bpmn:serviceTask id=\"ask\" name=\"Ask\" camunda:type=\"external\" camunda:topic=\"jube.tool.LlmPrompt\">"
                + "<bpmn:extensionElements><camunda:inputOutput>"
                + "<camunda:inputParameter name=\"prompt\">Hello</camunda:inputParameter>"
                + "<camunda:inputParameter name=\"responseFormat\">json</camunda:inputParameter>"
                + "<camunda:inputParameter name=\"responseFields\">urgency</camunda:inputParameter>"
                + "</camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>"
                + "<bpmn:exclusiveGateway id=\"g\" default=\"toOther\"/>"
                + "<bpmn:endEvent id=\"high\" name=\"High\"/><bpmn:endEvent id=\"other\" name=\"Other\"/>"
                + "<bpmn:sequenceFlow id=\"a\" sourceRef=\"s\" targetRef=\"ask\"/>"
                + "<bpmn:sequenceFlow id=\"b\" sourceRef=\"ask\" targetRef=\"g\"/>"
                + "<bpmn:sequenceFlow id=\"toHigh\" sourceRef=\"g\" targetRef=\"high\"><bpmn:conditionExpression>"
                + "not empty ask_result_urgency and ask_result_urgency eq 'high'</bpmn:conditionExpression></bpmn:sequenceFlow>"
                + "<bpmn:sequenceFlow id=\"toOther\" sourceRef=\"g\" targetRef=\"other\"/>";

            var results = new Dictionary<string, string>();

            if (sample.Length > 0)
            {
                results["ask"] = sample;
            }

            var result = new ProcessDryRunner(ProcessToolRegistry.Default).Run(ProcessDocuments.Process(content),
                ProcessDryRunInput.Empty with { Results = results });

            result.Problem.Should().BeNull();
            result.Outcome.Should().Be(end);
            result.Simulated.Single().Kind.Should().Be("tool");
            result.Simulated.Single().Target.Should().Be("LlmPrompt");
            result.Variables.Should().Contain(v => v.Name == "ask_answer");
        }
    }
}
