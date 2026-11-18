/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using FluentAssertions;
using Jube.App.Code.AskJooby;
using Jube.Data.Repository.Models;
using Jube.Process.Abstractions.Models;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyAgentTurnRunnerTests
    {
        [Fact]
        public void ThePromptNamesTheAgentCarriesTheInstructionAndAppendsTheInputsOnlyWhenThereAreSome()
        {
            var plain = AskJoobyAgentTurnRunner.PromptOf(new AgentTurnRequest(1, "alice", "Case Triage",
                "Summarise the case.", null, "process:1:2"));

            plain.Should().Contain("Case Triage").And.Contain("Summarise the case.").And.NotContain("Inputs from");

            var withInputs = AskJoobyAgentTurnRunner.PromptOf(new AgentTurnRequest(1, "alice", "Case Triage",
                "Summarise the case.", "{\"caseId\":7}", "process:1:2"));

            withInputs.Should().Contain("Inputs from the process").And.Contain("{\"caseId\":7}");
        }

        [Theory]
        [InlineData(null, false, AgentTurnStatus.Completed)]
        [InlineData((byte)AskJoobyRunStopReason.Completed, false, AgentTurnStatus.Completed)]
        [InlineData((byte)AskJoobyRunStopReason.WallClock, false, AgentTurnStatus.BudgetExhausted)]
        [InlineData((byte)AskJoobyRunStopReason.Budget, false, AgentTurnStatus.BudgetExhausted)]
        [InlineData((byte)AskJoobyRunStopReason.ToolCap, false, AgentTurnStatus.BudgetExhausted)]
        [InlineData((byte)AskJoobyRunStopReason.SoftSteer, false, AgentTurnStatus.WrapUp)]
        [InlineData((byte)AskJoobyRunStopReason.IterationCap, false, AgentTurnStatus.WrapUp)]
        [InlineData((byte)AskJoobyRunStopReason.LoopDetected, false, AgentTurnStatus.WrapUp)]
        [InlineData((byte)AskJoobyRunStopReason.GuardBlock, false, AgentTurnStatus.GuardBlocked)]
        [InlineData(null, true, AgentTurnStatus.GuardBlocked)]
        public void TheGovernorsStopReasonBecomesTheStatusTheProcessBranchesOn(byte? stopReason, bool guarded,
            AgentTurnStatus expected)
        {
            AskJoobyAgentTurnRunner.StatusOf(guarded, stopReason).Should().Be(expected);
        }
    }
}
