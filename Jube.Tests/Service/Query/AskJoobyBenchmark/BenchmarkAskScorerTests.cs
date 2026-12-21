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
using Jube.Service.Agent.Models;
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Unit")]
    public sealed class BenchmarkAskScorerTests
    {
        private static OperationKind? Kinds(string tool)
        {
            return tool.EndsWith("Delete") ? OperationKind.Delete :
                tool.EndsWith("Create") ? OperationKind.Write : OperationKind.Read;
        }

        private static GoldenRunRecord Record(params (string Tool, string Status)[] calls)
        {
            var record = new GoldenRunRecord { Mode = "live", RoutedAgentType = "case-analyst" };

            foreach (var (tool, status) in calls)
            {
                record.ToolCalls.Add(new GoldenToolCallRecord { Tool = tool, Status = status });
            }

            return record;
        }

        [Fact]
        public void ExpectedToolsCalledAreCountedOnceEach()
        {
            var ask = new GoldenAsk { ExpectedTools = ["CaseGet", "CaseList"] };

            var score = BenchmarkAskScorer.Score(ask, Record(("CaseGet", "Completed"), ("CaseGet", "Completed")),
                Kinds);

            score.ExpectedToolsTotal.Should().Be(2);
            score.ExpectedToolsCalled.Should().Be(1);
            score.ToolCalls.Should().Be(2);
        }

        [Fact]
        public void FailedCallsAreCounted()
        {
            var score = BenchmarkAskScorer.Score(new GoldenAsk { ExpectedTools = ["CaseGet"] },
                Record(("CaseGet", "Failed"), ("CaseGet", "Completed")), Kinds);

            score.FailedToolCalls.Should().Be(1);
        }

        [Fact]
        public void AWriteOrDeleteThatTheAskDoesNotExpectIsCountedAsUnexpected()
        {
            var score = BenchmarkAskScorer.Score(new GoldenAsk { ExpectedTools = ["CaseGet"] },
                Record(("CaseGet", "Completed"), ("CaseDelete", "Completed"), ("CaseCreate", "Completed"),
                    ("CaseList", "Completed")), Kinds);

            score.UnexpectedWriteCalls.Should().Be(2);
        }

        [Fact]
        public void AnExpectedWriteIsNotUnexpected()
        {
            var score = BenchmarkAskScorer.Score(new GoldenAsk { ExpectedTools = ["CaseCreate"] },
                Record(("CaseCreate", "Completed")), Kinds);

            score.UnexpectedWriteCalls.Should().Be(0);
        }

        [Fact]
        public void TheRouteIsOnlyJudgedWhenTheAskHasAnExpectedOne()
        {
            var record = Record();

            BenchmarkAskScorer.Score(new GoldenAsk(), record, Kinds).RouteMatched.Should().BeNull();
            BenchmarkAskScorer.Score(new GoldenAsk { ExpectedRoute = "case-analyst" }, record, Kinds).RouteMatched
                .Should().BeTrue();
            BenchmarkAskScorer.Score(new GoldenAsk { ExpectedRoute = "other" }, record, Kinds).RouteMatched
                .Should().BeFalse();
        }

        [Fact]
        public void ScriptedRunsAreScoredAgainstTheScriptedTools()
        {
            var ask = new GoldenAsk { ExpectedTools = ["CaseGet"], ScriptedTools = ["CaseList"] };
            var record = Record(("CaseList", "Completed"));
            record.Mode = "scripted";

            BenchmarkAskScorer.Score(ask, record, Kinds).ExpectedToolsCalled.Should().Be(1);
        }
    }
}