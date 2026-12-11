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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class LlmStepExecutorTests
    {
        [Fact]
        public void OnlyTheLanguageModelTopicIsHandledAndItRunsAsTheRunAsUser()
        {
            var executor = new LlmStepExecutor(Runner(LlmPromptStatus.Completed, "ok"));

            executor.Handles(ProcessTopicCatalogue.LlmPrompt).Should().BeTrue();
            executor.Handles("jube.tool.LlmPrompt").Should().BeFalse();
            executor.IdentityMode.Should().Be(StepIdentityMode.RunAs);
        }

        [Fact]
        public async Task WithoutTheAskJoobyPermissionNothingIsAskedAsync()
        {
            var runner = Runner(LlmPromptStatus.Completed, "ok");

            var outcome = await new LlmStepExecutor(runner)
                .ExecuteAsync(Context(false, ("prompt", "Hello")), CancellationToken.None);

            outcome.Code.Should().Be(ProcessErrorCodes.NotPermitted);
            runner.Runs.Should().Be(0);
        }

        [Theory]
        [InlineData(null, null, null)]
        [InlineData("   ", null, null)]
        [InlineData("Hello", "xml", null)]
        [InlineData("Hello", "json", "ok,not a name")]
        [InlineData("Hello [@nothing@]", null, null)]
        public async Task ABadRequestIsRefusedWithoutAskingAsync(string? prompt, string? format, string? fields)
        {
            var runner = Runner(LlmPromptStatus.Completed, "ok");
            var inputs = new List<(string, string)>();

            if (prompt is not null)
            {
                inputs.Add(("prompt", prompt));
            }

            if (format is not null)
            {
                inputs.Add(("responseFormat", format));
            }

            if (fields is not null)
            {
                inputs.Add(("responseFields", fields));
            }

            var outcome = await new LlmStepExecutor(runner)
                .ExecuteAsync(Context(true, [.. inputs]), CancellationToken.None);

            outcome.Code.Should().Be(ProcessErrorCodes.StepRefused);
            runner.Runs.Should().Be(0);
        }

        [Fact]
        public async Task TheRunnerGetsTheFilledPromptItsValuesAndTheCorrelationIdAsync()
        {
            LlmPromptRequest? seen = null;
            var runner = new LlmStepExecutorScriptedRunner(request =>
            {
                seen = request;

                return new LlmPromptResult(LlmPromptStatus.Completed, "ok", new Dictionary<string, object?>());
            });

            await new LlmStepExecutor(runner).ExecuteAsync(
                Context(true, ("prompt", "Status is [@status@]."), ("status", "Open")), CancellationToken.None);

            seen!.Prompt.Should().Be("Status is Open.");
            seen.Values.Should().Equal("Open");
            seen.ResponseFormat.Should().Be("text");
            seen.UserName.Should().Be("runas");
            seen.CorrelationId.Should().Be("process:pi:t");
        }

        [Theory]
        [InlineData(LlmPromptStatus.Completed, StepOutcomeKind.Completed, null)]
        [InlineData(LlmPromptStatus.BudgetExhausted, StepOutcomeKind.BpmnError, ProcessErrorCodes.BudgetExhausted)]
        [InlineData(LlmPromptStatus.GuardBlocked, StepOutcomeKind.BpmnError, ProcessErrorCodes.GuardBlocked)]
        [InlineData(LlmPromptStatus.Unavailable, StepOutcomeKind.BpmnError, ProcessErrorCodes.AgentUnavailable)]
        [InlineData(LlmPromptStatus.Failed, StepOutcomeKind.BpmnError, ProcessErrorCodes.StepRefused)]
        public async Task EveryStatusBecomesAnOutcomeADiagramCanBranchOnAsync(
            LlmPromptStatus status, StepOutcomeKind kind, string? code)
        {
            var outcome = await new LlmStepExecutor(Runner(status, "the answer"))
                .ExecuteAsync(Context(true, ("prompt", "Hello")), CancellationToken.None);

            outcome.Kind.Should().Be(kind);
            outcome.Code.Should().Be(code);
            outcome.Variables["answer"].Should().Be("the answer");
            outcome.Variables["llmStatus"].Should().Be(status.ToString());
            outcome.Variables["conversationId"].Should().Be(7);
        }

        [Fact]
        public async Task AJsonAnswerSavesTheObjectAndOnlyTheNamedValuesAsync()
        {
            var outcome = await new LlmStepExecutor(Runner(LlmPromptStatus.Completed,
                    "{\"summary\":\"s\",\"urgency\":\"high\",\"unasked\":1,\"nested\":{\"a\":1}}"))
                .ExecuteAsync(Context(true, ("prompt", "Hello"), ("responseFormat", "json"),
                    ("responseFields", "urgency, absent, nested")), CancellationToken.None);

            outcome.Kind.Should().Be(StepOutcomeKind.Completed);
            outcome.Variables["result"].Should().BeOfType<JObject>();
            outcome.Variables["result_urgency"].Should().Be("high");
            outcome.Variables["result_absent"].Should().BeNull();
            outcome.Variables["result_nested"].Should().Be("{\"a\":1}");
            outcome.Variables.Should().NotContainKey("result_unasked");
        }

        [Theory]
        [InlineData("not json")]
        [InlineData("[1,2]")]
        public async Task AnAnswerThatIsNotAJsonObjectRefusesAndKeepsTheAnswerAsync(string answer)
        {
            var outcome = await new LlmStepExecutor(Runner(LlmPromptStatus.Completed, answer))
                .ExecuteAsync(Context(true, ("prompt", "Hello"), ("responseFormat", "json")),
                    CancellationToken.None);

            outcome.Code.Should().Be(ProcessErrorCodes.StepRefused);
            outcome.Variables["answer"].Should().Be(answer);
        }

        private static LlmStepExecutorScriptedRunner Runner(LlmPromptStatus status, string text)
        {
            return new LlmStepExecutorScriptedRunner(_ => new LlmPromptResult(status, text,
                new Dictionary<string, object?> { ["conversationId"] = 7 }));
        }

        private static StepContext Context(bool permitted, params (string Name, string Value)[] inputs)
        {
            var variables = new Dictionary<string, ProcessVariable>(StringComparer.Ordinal);

            foreach (var (name, value) in inputs)
            {
                variables[name] = ProcessVariable.Text(value);
            }

            var identity = new ProcessIdentity("runas", 1, permission => permitted && permission == 65);

            return new StepContext(1,
                new ExternalTask("t", ProcessTopicCatalogue.LlmPrompt, "w", "A", "ai", "ex", "pi", "review", "bk",
                    "jube-1", null, null, variables), identity, "initiator", "runas");
        }
    }
}
