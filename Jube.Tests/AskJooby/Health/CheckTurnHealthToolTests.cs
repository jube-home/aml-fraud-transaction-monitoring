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

using System.Linq;
using FluentAssertions;
using Jube.AskJooby.Agents;
using Jube.AskJooby.Governance;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Observability;
using Jube.AskJooby.Tools.Health;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby.Health
{
    [Trait("Category", "AskJooby")]
    public sealed class CheckTurnHealthToolTests
    {
        private static (TurnGovernor Governor, TurnActivityLedger Ledger) Make(TurnGovernorOptions? options = null)
        {
            var ledger = new TurnActivityLedger();

            var chosen = options ?? TurnGovernorOptions.Default;

            return (new TurnGovernor(
                chosen with { Health = chosen.Health ?? new TurnHealthThresholds(HeavyRagSearches: 4, HeavyToolCalls: 10) }, ledger, null,
                new ManualTimeProvider()), ledger);
        }

        [Fact]
        public void AHealthyTurnGetsAShortCarryOnAnswer()
        {
            var (governor, _) = Make();

            var text = new CheckTurnHealthTool(governor).CheckTurnHealth();

            text.Should().StartWith("Level: OnTrack. Effort: Proportionate.");
            text.Should().EndWith("Next: carry on.");
            text.Split('\n').Length.Should().BeLessThan(5);
        }

        [Fact]
        public void AnExtravagantTurnIsToldWhyAndWhatToDoInOneCompactResult()
        {
            var (governor, ledger) = Make();

            for (var i = 0; i < 13; i++)
            {
                ledger.RecordToolCall();
                governor.RecordToolOutcome("SearchRag", false, $"passage {i}", false);
            }

            var text = new CheckTurnHealthTool(governor).CheckTurnHealth();

            text.Should().Contain("Level: Watching. Effort: Extreme.");
            text.Should().Contain("13 documentation searches, where 4 is already heavy.");
            text.Should().Contain("RagSearches 13/16");
            text.Should().EndWith("Next: narrow the question and stop widening the search.");
            text.Length.Should().BeLessThan(900, "a tool result is resent on every later call");
        }

        [Fact]
        public void ItListsOnlyTheMetersThatHaveALimitAndHaveBeenUsed()
        {
            var report = new TurnHealthReport(TurnHealthLevel.OnTrack, TurnEffortGrade.Proportionate,
                TurnHealthAdvice.Continue, [],
                [
                    new TurnHealthMeter(TurnHealthMeterKey.ModelCalls, 3, 150, 2),
                    new TurnHealthMeter(TurnHealthMeterKey.Tokens, 90, 0, 0),
                    new TurnHealthMeter(TurnHealthMeterKey.Depth, 0, 4, 0)
                ], "On track.");

            var text = CheckTurnHealthTool.Describe(report);

            text.Should().Contain("ModelCalls 3/150").And.NotContain("Tokens").And.NotContain("Depth");
        }

        [Theory]
        [InlineData(TurnHealthAdvice.AnswerNow, "answer now")]
        [InlineData(TurnHealthAdvice.Narrow, "narrow the question")]
        [InlineData(TurnHealthAdvice.StopDelegating, "stop sending out specialists")]
        [InlineData(TurnHealthAdvice.Continue, "carry on")]
        public void EachAdviceReadsAsOneInstruction(TurnHealthAdvice advice, string expected)
        {
            var report = new TurnHealthReport(TurnHealthLevel.Watching, TurnEffortGrade.Heavy, advice, [], [], "x");

            CheckTurnHealthTool.Describe(report).Should().Contain($"Next: {expected}");
        }

        [Fact]
        public void TheToolHasNoParametersAndIsReadOnlyByHavingNothingToWrite()
        {
            var (governor, _) = Make();

            var function = AIFunctionFactory.Create(new CheckTurnHealthTool(governor).CheckTurnHealth);

            function.Name.Should().Be(CheckTurnHealthTool.ToolName);
            (function.JsonSchema.TryGetProperty("properties", out var properties)
                ? properties.EnumerateObject().Count()
                : 0).Should().Be(0);
            function.Description.Length.Should().BeLessThan(700);
        }

        [Fact]
        public void CallingItDoesNotChangeTheTurnItIsAbout()
        {
            var (governor, ledger) = Make();

            var tool = new CheckTurnHealthTool(governor);

            tool.CheckTurnHealth();
            tool.CheckTurnHealth();

            ledger.ToolCalls.Should().Be(0);
            governor.ModelCalls.Should().Be(0);
            governor.HardReason.Should().BeNull();
        }

        [Fact]
        public void ItHasItsOwnIconAndIsNamedLikeNoOtherTool()
        {
            AgentToolIcons.Resolve(CheckTurnHealthTool.ToolName).Should().NotBe(AgentToolIcons.Default);
            CheckTurnHealthTool.ToolName.Should().Be("CheckTurnHealth");
        }

        [Fact]
        public void ItReportsTheSameGradeTheChatStreamCarries()
        {
            var (governor, ledger) = Make(new TurnGovernorOptions(MaxToolCalls: 10));

            for (var i = 0; i < 9; i++)
            {
                ledger.RecordToolCall();
            }

            var report = governor.Health();
            var text = new CheckTurnHealthTool(governor).CheckTurnHealth();

            text.Should().Contain($"Level: {report.Level}. Effort: {report.Effort}.");
            report.Reasons.Select(r => r.Text).Should().OnlyContain(reason => text.Contains(reason));
        }
    }
}