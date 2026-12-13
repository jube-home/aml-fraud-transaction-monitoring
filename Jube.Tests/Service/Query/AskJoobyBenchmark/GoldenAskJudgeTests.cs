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
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Unit")]
    public sealed class GoldenAskJudgeTests
    {
        private static GoldenAsk Ask()
        {
            return new GoldenAsk
            {
                Id = "GA-001", ExpectedTools = ["ToolA", "ToolB"], ScriptedTools = [],
                AcceptableStopReasons = ["Completed"],
                EffortTarget = "Proportionate", ScriptedEffort = "Minimal",
                Budget = new GoldenBudget
                    { MaxToolCalls = 3, MaxDelegations = 1, MaxRagSearches = 2, MaxModelCalls = 5 }
            };
        }

        private static GoldenRunRecord Record(string mode = "live")
        {
            return new GoldenRunRecord
            {
                Mode = mode, StopReason = "Completed", PeakHealthEffort = "Proportionate",
                ToolCalls =
                [
                    new GoldenToolCallRecord { Tool = "ToolA", Status = "Succeeded" },
                    new GoldenToolCallRecord { Tool = "ToolB", Status = "Succeeded" }
                ]
            };
        }

        [Fact]
        public void ARunThatMeetsEveryExpectationPasses()
        {
            var record = Record();

            GoldenAskJudge.Judge(Ask(), record);

            record.Passed.Should().BeTrue();
            record.Failures.Should().BeEmpty();
        }

        [Fact]
        public void AStopReasonOutsideTheAcceptableListFails()
        {
            var record = Record();
            record.StopReason = "Budget";

            GoldenAskJudge.Judge(Ask(), record);

            record.Passed.Should().BeFalse();
            record.Failures.Should().ContainSingle().Which.Should().Contain("stop reason Budget");
        }

        [Fact]
        public void AnEmptyAcceptableStopReasonListAcceptsAnyStopReason()
        {
            var ask = Ask();
            ask.AcceptableStopReasons = [];
            var record = Record();
            record.StopReason = "Budget";

            GoldenAskJudge.Judge(ask, record);

            record.Passed.Should().BeTrue();
        }

        [Fact]
        public void EachMissingExpectedToolIsAFailure()
        {
            var record = Record();
            record.ToolCalls = [];

            GoldenAskJudge.Judge(Ask(), record);

            record.Failures.Should().BeEquivalentTo("expected tool ToolA was not called",
                "expected tool ToolB was not called");
        }

        [Fact]
        public void TooManyToolCallsExceedTheBudget()
        {
            var record = Record();
            record.ToolCalls.Add(new GoldenToolCallRecord { Tool = "ToolA" });
            record.ToolCalls.Add(new GoldenToolCallRecord { Tool = "ToolA" });

            GoldenAskJudge.Judge(Ask(), record);

            record.Failures.Should().ContainSingle().Which.Should().Contain("tool calls exceed the budget of 3");
        }

        [Fact]
        public void TooManyDelegationsExceedTheBudget()
        {
            var record = Record();
            record.Delegations = 2;

            GoldenAskJudge.Judge(Ask(), record);

            record.Failures.Should().ContainSingle().Which.Should().Contain("delegations exceed the budget of 1");
        }

        [Fact]
        public void TooManyDocumentationSearchesExceedTheBudget()
        {
            var record = Record();
            record.RagSearches = 3;

            GoldenAskJudge.Judge(Ask(), record);

            record.Failures.Should().ContainSingle().Which.Should()
                .Contain("documentation searches exceed the budget of 2");
        }

        [Fact]
        public void TooManyModelCallsExceedTheBudget()
        {
            var record = Record();
            record.ModelCalls = 6;

            GoldenAskJudge.Judge(Ask(), record);

            record.Failures.Should().ContainSingle().Which.Should().Contain("model calls exceed the budget of 5");
        }

        [Fact]
        public void APeakEffortOffTheTargetFails()
        {
            var record = Record();
            record.PeakHealthEffort = "Excessive";

            GoldenAskJudge.Judge(Ask(), record);

            record.Failures.Should().ContainSingle().Which.Should()
                .Contain("peak effort Excessive is not the target Proportionate");
        }

        [Fact]
        public void ABlankPeakEffortIsNotJudged()
        {
            var record = Record();
            record.PeakHealthEffort = string.Empty;

            GoldenAskJudge.Judge(Ask(), record);

            record.Passed.Should().BeTrue();
        }

        [Fact]
        public void ScriptedRunsAreJudgedAgainstTheScriptedToolsAndTheScriptedEffort()
        {
            var ask = Ask();
            ask.ScriptedTools = ["ToolA"];
            var record = Record("scripted");
            record.ToolCalls = [new GoldenToolCallRecord { Tool = "ToolA" }];
            record.PeakHealthEffort = "Minimal";

            GoldenAskJudge.Judge(ask, record);

            record.Passed.Should().BeTrue();
        }

        [Fact]
        public void LiveRunsIgnoreTheScriptedToolsAndTheScriptedEffort()
        {
            var ask = Ask();
            ask.ScriptedTools = ["ToolA"];
            var record = Record();
            record.ToolCalls = [new GoldenToolCallRecord { Tool = "ToolA" }];
            record.PeakHealthEffort = "Minimal";

            GoldenAskJudge.Judge(ask, record);

            record.Failures.Should().Contain("expected tool ToolB was not called")
                .And.Contain("peak effort Minimal is not the target Proportionate");
        }

        [Fact]
        public void SeveralFailuresAreAllReported()
        {
            var record = Record();
            record.StopReason = "Error";
            record.ToolCalls = [];
            record.ModelCalls = 99;

            GoldenAskJudge.Judge(Ask(), record);

            record.Failures.Should().HaveCount(4);
            record.Passed.Should().BeFalse();
        }

        [Fact]
        public void TheJudgeLeavesTheFailureListOfAPassingRecordEmpty()
        {
            var record = Record();
            record.Failures = [];

            GoldenAskJudge.Judge(Ask(), record);

            record.Failures.Should().BeEmpty();
        }
    }
}