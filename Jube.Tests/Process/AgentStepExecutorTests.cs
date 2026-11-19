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
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class AgentStepExecutorTests
    {
        private const string Topic = "jube.agent.process-operations";

        [Fact]
        public void OnlyAgentTopicsAreHandledAndTheyRunAsTheInitiator()
        {
            var executor = new AgentStepExecutor(new ScriptedRunner(_ => Result(AgentTurnStatus.Completed)));

            executor.Handles(Topic).Should().BeTrue();
            executor.Handles("jube.agent.").Should().BeFalse();
            executor.Handles("jube.case.add-note").Should().BeFalse();
            executor.IdentityMode.Should().Be(StepIdentityMode.Initiator);
        }

        [Theory]
        [InlineData(AgentTurnStatus.Completed, StepOutcomeKind.Completed, null)]
        [InlineData(AgentTurnStatus.BudgetExhausted, StepOutcomeKind.BpmnError, ProcessErrorCodes.BudgetExhausted)]
        [InlineData(AgentTurnStatus.GuardBlocked, StepOutcomeKind.BpmnError, ProcessErrorCodes.GuardBlocked)]
        [InlineData(AgentTurnStatus.WrapUp, StepOutcomeKind.BpmnError, ProcessErrorCodes.WrapUp)]
        [InlineData(AgentTurnStatus.Unavailable, StepOutcomeKind.BpmnError, ProcessErrorCodes.AgentUnavailable)]
        public async Task EveryTurnStatusBecomesAnOutcomeADiagramCanBranchOnAsync(
            AgentTurnStatus status, StepOutcomeKind kind, string? code)
        {
            var executor = new AgentStepExecutor(new ScriptedRunner(_ => new AgentTurnResult(status, "the answer",
                new Dictionary<string, object?> { ["risk"] = "high" })));

            var outcome = await executor.ExecuteAsync(Context(Holding(82), "Summarise the case."), CancellationToken.None);

            outcome.Kind.Should().Be(kind);
            outcome.Code.Should().Be(code);
            outcome.Variables["answer"].Should().Be("the answer", "even a wrapped-up answer reaches the diagram");
            outcome.Variables["risk"].Should().Be("high");
            outcome.Variables["agentStatus"].Should().Be(status.ToString());
        }

        [Fact]
        public async Task TheRunnerGetsTheInitiatorThePromptAndTheInputsAndNothingElseAsync()
        {
            AgentTurnRequest? seen = null;
            var executor = new AgentStepExecutor(new ScriptedRunner(request =>
            {
                seen = request;

                return Result(AgentTurnStatus.Completed);
            }));

            var variables = new Dictionary<string, ProcessVariable>
            {
                ["prompt"] = ProcessVariable.Text("Summarise."),
                ["inputs"] = ProcessVariable.Json("{\"caseId\":9}"),
                ["unrelated"] = ProcessVariable.Text("not passed")
            };

            await executor.ExecuteAsync(Context(Holding(82), null, variables), CancellationToken.None);

            seen.Should().NotBeNull();
            seen!.UserName.Should().Be("initiator");
            seen.AgentType.Should().Be("process-operations");
            seen.Prompt.Should().Be("Summarise.");
            seen.InputsJson.Should().Be("{\"caseId\":9}");
            seen.CorrelationId.Should().Be("process:pi:t");
        }

        [Fact]
        public async Task AnAgentTheInitiatorMayNotUseIsRefusedWithoutRunningAsync()
        {
            var runner = new ScriptedRunner(_ => Result(AgentTurnStatus.Completed));

            var outcome = await new AgentStepExecutor(runner)
                .ExecuteAsync(Context(Holding(3), "Hello"), CancellationToken.None);

            outcome.Code.Should().Be(ProcessErrorCodes.NotPermitted);
            runner.Runs.Should().Be(0);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("   ")]
        public async Task AMissingOrBlankPromptIsRefusedWithoutRunningAsync(string? prompt)
        {
            var runner = new ScriptedRunner(_ => Result(AgentTurnStatus.Completed));

            var outcome = await new AgentStepExecutor(runner)
                .ExecuteAsync(Context(Holding(82), prompt), CancellationToken.None);

            outcome.Code.Should().Be(ProcessErrorCodes.StepRefused);
            runner.Runs.Should().Be(0);
        }

        [Fact]
        public async Task APromptThatCouldNotFitATextVariableIsRefusedAsync()
        {
            var runner = new ScriptedRunner(_ => Result(AgentTurnStatus.Completed));

            var outcome = await new AgentStepExecutor(runner).ExecuteAsync(
                Context(Holding(82), null, new Dictionary<string, ProcessVariable>
                {
                    ["prompt"] = ProcessVariable.Json("\"" + new string('x', AgentStepExecutor.MaximumPromptCharacters + 1) + "\"")
                }), CancellationToken.None);

            outcome.Code.Should().Be(ProcessErrorCodes.StepRefused);
            runner.Runs.Should().Be(0);
        }

        [Theory]
        [InlineData("VERDICT: OK\nAll good.", "OK")]
        [InlineData("\n  verdict:critical the database is down", "CRITICAL")]
        [InlineData("Verdict:   Degraded", "DEGRADED")]
        public async Task AReplyThatStartsWithAVerdictSetsTheVerdictVariableInUpperCaseAsync(string answer, string verdict)
        {
            var executor = new AgentStepExecutor(new ScriptedRunner(_ =>
                new AgentTurnResult(AgentTurnStatus.Completed, answer, new Dictionary<string, object?>())));

            var outcome = await executor.ExecuteAsync(Context(Holding(82), "Check."), CancellationToken.None);

            outcome.Variables["verdict"].Should().Be(verdict);
            outcome.Variables.Should().NotContainKey("agentVerdictFallback");
        }

        [Theory]
        [InlineData("Everything looks fine. VERDICT: OK")]
        [InlineData("Summary first\nVERDICT: OK")]
        [InlineData("VERDICT: FINE")]
        [InlineData("")]
        public async Task AReplyWithoutAVerdictOnItsFirstLineFallsBackToDegradedAndSaysSoAsync(string answer)
        {
            var executor = new AgentStepExecutor(new ScriptedRunner(_ =>
                new AgentTurnResult(AgentTurnStatus.Completed, answer, new Dictionary<string, object?>())));

            var outcome = await executor.ExecuteAsync(Context(Holding(82), "Check."), CancellationToken.None);

            outcome.Variables["verdict"].Should().Be("DEGRADED");
            outcome.Variables["agentVerdictFallback"].Should().Be(true);
        }

        private static AgentTurnResult Result(AgentTurnStatus status)
        {
            return new AgentTurnResult(status, "ok", new Dictionary<string, object?>());
        }

        private static ProcessIdentity Holding(params int[] permissions)
        {
            return new ProcessIdentity("initiator", 1, permission => Array.IndexOf(permissions, permission) >= 0);
        }

        private static StepContext Context(ProcessIdentity identity, string? prompt,
            Dictionary<string, ProcessVariable>? variables = null)
        {
            variables ??= [];

            if (prompt is not null)
            {
                variables["prompt"] = ProcessVariable.Text(prompt);
            }

            return Build(identity, variables);
        }

        private static StepContext Build(ProcessIdentity identity,
            IReadOnlyDictionary<string, ProcessVariable> variables)
        {
            var task = new ExternalTask("t", Topic, "w", "A", "ai", "ex", "pi", "review", "bk", "jube-1", null, null,
                variables);

            return new StepContext(1, task, identity, "initiator", "svc");
        }

        private sealed class ScriptedRunner(Func<AgentTurnRequest, AgentTurnResult> body) : IAgentTurnRunner
        {
            private int runs;

            public int Runs => Volatile.Read(ref runs);

            public Task<AgentTurnResult> RunAsync(AgentTurnRequest request, CancellationToken token)
            {
                Interlocked.Increment(ref runs);

                return Task.FromResult(body(request));
            }
        }
    }
}
