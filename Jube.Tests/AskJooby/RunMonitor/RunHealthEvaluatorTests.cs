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

using System;
using System.Collections.Generic;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyConversation;
using Jube.Service.AskJoobyConversation.Models;
using Xunit;

namespace Jube.Test.AskJooby.RunMonitor
{
    [Trait("Category", "Unit")]
    public sealed class RunHealthEvaluatorTests
    {
        private static readonly DateTime baseTime = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        private static AskJoobyRun Run(int id, string agent, int? parent = null, int depth = 0,
            string? result = "done")
        {
            return new AskJoobyRun
            {
                Id = id, AgentType = agent, ParentAskJoobyRunId = parent, Depth = depth, Result = result,
                CreatedDate = baseTime
            };
        }

        private static List<AskJoobyToolCall> Calls(int runId, string tool, string arguments, int count)
        {
            var calls = new List<AskJoobyToolCall>();

            for (var i = 0; i < count; i++)
            {
                calls.Add(new AskJoobyToolCall
                {
                    Id = runId * 100 + i, AskJoobyRunId = runId, ToolName = tool, Arguments = arguments,
                    CreatedDate = baseTime
                });
            }

            return calls;
        }

        [Fact]
        public void AQuietTurnRaisesNoFlag()
        {
            var report = RunHealthEvaluator.Evaluate([Run(1, "general")], Calls(1, "SearchRag", "{\"q\":\"a\"}", 2),
                [], [], []);

            report.Flags.Should().Be(AskJoobyRunHealthFlag.None);
            report.Findings.Should().BeEmpty();
            report.TotalFlags.Should().Be(0);
        }

        [Fact]
        public void IdenticalCallsAtTheThresholdRaiseARetryLoopFindingAndOneBelowDoesNot()
        {
            var atLimit = RunHealthEvaluator.Evaluate([Run(1, "general")],
                Calls(1, "SearchRag", "{\"q\":\"a\"}", RunHealthEvaluator.RetryLoopThreshold), [], [], []);
            var below = RunHealthEvaluator.Evaluate([Run(1, "general")],
                Calls(1, "SearchRag", "{\"q\":\"a\"}", RunHealthEvaluator.RetryLoopThreshold - 1), [], [], []);

            atLimit.Flags.Should().Be(AskJoobyRunHealthFlag.RetryLoop);
            atLimit.Findings.Should().ContainSingle().Which.Should()
                .Be(new RunHealthFinding(AskJoobyRunHealthFlag.RetryLoop, 1, "SearchRag",
                    RunHealthEvaluator.RetryLoopThreshold));
            below.Flags.Should().Be(AskJoobyRunHealthFlag.None);
        }

        [Fact]
        public void ABounceBackToTheGrandparentAgentIsFlagged()
        {
            var report = RunHealthEvaluator.Evaluate(
                [Run(1, "general"), Run(2, "case-analyst-trend", 1, 1), Run(3, "general", 2, 2)], [], [], [], []);

            report.Flags.Should().Be(AskJoobyRunHealthFlag.Bounce);
            report.HandoffBounces.Should().ContainSingle().Which.Should().Contain("Run #3 (general)");
        }

        [Fact]
        public void MoreThanFiveChildrenIsFanOutAndExactlyFiveIsNot()
        {
            var runs = new List<AskJoobyRun> { Run(1, "general") };

            for (var i = 0; i < RunHealthEvaluator.FanOutThreshold; i++)
            {
                runs.Add(Run(10 + i, "worker", 1, 1));
            }

            RunHealthEvaluator.Evaluate(runs, [], [], [], []).Flags.Should().Be(AskJoobyRunHealthFlag.None);

            runs.Add(Run(99, "worker", 1, 1));

            var report = RunHealthEvaluator.Evaluate(runs, [], [], [], []);

            report.Flags.Should().Be(AskJoobyRunHealthFlag.FanOut);
            report.Findings.Should().ContainSingle().Which.Count.Should().Be(RunHealthEvaluator.FanOutThreshold + 1);
        }

        [Fact]
        public void EffortWithoutAResultAnAnomalousFinishAndARoutingFallbackAreAllReported()
        {
            var models = new List<AskJoobyModelCall>();

            for (var i = 0; i < RunHealthEvaluator.EffortfulModelCallThreshold; i++)
            {
                models.Add(new AskJoobyModelCall
                {
                    Id = i + 1, AskJoobyRunId = 1,
                    FinishReasonId = i == 0 ? (byte)AskJoobyFinishReason.Length : (byte)AskJoobyFinishReason.Stop
                });
            }

            var report = RunHealthEvaluator.Evaluate([Run(1, "general", result: null)], [], models,
                [new AskJoobyRouting { Id = 1, Stage = 3 }], []);

            report.Flags.Should().Be(AskJoobyRunHealthFlag.EffortNoOutput | AskJoobyRunHealthFlag.AnomalousFinish
                                                                          | AskJoobyRunHealthFlag.RoutingFallback);
            report.RoutingFallbackCount.Should().Be(1);
            report.TotalFlags.Should().Be(2, "routing fallback is a rate in the audit, not a flagged item");
        }

        [Fact]
        public void ARuleThatFiresThreeTimesIsAGuardBlockFinding()
        {
            var rejections = new List<AskJoobyAgentGuardRejection>();

            for (var i = 0; i < RunHealthEvaluator.GuardRejectionClusterThreshold; i++)
            {
                rejections.Add(new AskJoobyAgentGuardRejection { RuleName = "topic-boundary" });
            }

            var report = RunHealthEvaluator.Evaluate([Run(1, "general")], [], [], [], rejections);

            report.Flags.Should().Be(AskJoobyRunHealthFlag.GuardBlock);
            report.GuardClusters.Should().ContainSingle().Which.Should().Contain("topic-boundary");
        }

        [Fact]
        public void TheAuditMarkdownAndTheMonitorAgreeOnTheCountOfFlaggedItems()
        {
            var calls = Calls(1, "SearchRag", "{\"q\":\"a\"}", 3);
            var runs = new List<AskJoobyRun> { Run(1, "general", result: null) };

            var report = RunHealthEvaluator.Evaluate(runs, calls, [], [], []);
            var markdown = AskJoobyChatAuditHealthSignals.BuildMarkdownSection(runs, calls, [], [], []);

            report.TotalFlags.Should().Be(1);
            markdown.Should().Contain("1 signal(s) flagged");
        }
    }
}