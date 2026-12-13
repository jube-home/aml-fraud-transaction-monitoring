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
using System.Linq;
using FluentAssertions;
using Jube.AskJooby.Health.Models;
using Jube.Data.Query.GetAskJoobyRunMonitorTurnFactsQuery;
using Jube.Data.Repository.Models;
using Jube.Dto.Query.AskJoobyRunMonitor;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.Query.AskJoobyRunMonitor;
using Jube.Service.Query.AskJoobyRunMonitor.Models;
using Xunit;
using Jube.Data.Query.Models;

namespace Jube.Test.AskJooby.RunMonitor
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyRunMonitorTurnHealthTests
    {
        private static readonly DateTime start = new(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);

        private static GetAskJoobyRunMonitorTurnFactsQueryRunDto Run(int id, int? parent = null,
            string agent = "general",
            int depth = 0, byte? stop = 1, long? duration = 20_000)
        {
            return new GetAskJoobyRunMonitorTurnFactsQueryRunDto
            {
                Id = id, ParentRunId = parent, RootRunId = 1, AgentType = agent, Depth = depth, StopReasonId = stop,
                DurationMs = duration, CreatedDate = start
            };
        }

        private static AskJoobyRunMonitorTurnToolCallDto Call(int id, string tool, string? result,
            string arguments = "", int run = 1, byte status = 1)
        {
            return new AskJoobyRunMonitorTurnToolCallDto
            {
                Id = id, RunId = run, ToolName = tool, Arguments = arguments, Result = result, StatusId = status,
                CreatedDate = start.AddSeconds(id)
            };
        }

        private static List<GetAskJoobyRunMonitorTurnFactsQueryModelCallDto> Models(int count, int tokens = 1000)
        {
            return
            [
                .. Enumerable.Range(1, count).Select(i => new GetAskJoobyRunMonitorTurnFactsQueryModelCallDto
                {
                    Id = i, RunId = 1, InputTokens = tokens, OutputTokens = 100
                })
            ];
        }

        private static AskJoobyRunPathResult Path(int delegated = 0)
        {
            return new AskJoobyRunPathResult(new AskJoobyRunMonitorPathDto(),
                new Dictionary<int, AskJoobyRunPathAlignment>(),
                0, delegated, delegated);
        }

        private static TurnHealthReport Evaluate(IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryRunDto> runs,
            IReadOnlyList<AskJoobyRunMonitorTurnToolCallDto> calls, int modelCalls = 4,
            IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryEventDto>? events = null,
            AskJoobyRunHealthFlag flags = AskJoobyRunHealthFlag.None, byte? stop = 1)
        {
            var root = runs[0];

            root.StopReasonId = stop;

            return AskJoobyRunMonitorTurnHealth.Evaluate(root, runs, calls, Models(modelCalls), events ?? [], Path(),
                flags, start.AddMinutes(5));
        }

        [Fact]
        public void AShortTurnWithOneQueryIsOnTrackAndProportionate()
        {
            var report = Evaluate([Run(1)], [Call(1, "RunSqlQuery", "42 rows")], 2);

            report.Level.Should().Be(TurnHealthLevel.OnTrack);
            report.Effort.Should().Be(TurnEffortGrade.Proportionate);
        }

        [Fact]
        public void ATurnThatSearchedTheDocumentationThirteenTimesIsExtremeEvenThoughItCompleted()
        {
            var calls = Enumerable.Range(1, 13).Select(i => Call(i, "SearchRag", $"passage {i}")).ToList();

            var report = Evaluate([Run(1)], calls, 14, stop: 1);

            report.Effort.Should().Be(TurnEffortGrade.Extreme);
            report.Level.Should().Be(TurnHealthLevel.Watching);
            report.Reasons.Should().Contain(r => r.Code == TurnHealthReasonCode.EffortRagSearches && r.Value == 13);
        }

        [Fact]
        public void ThePlanToolIsNotAToolCallAndTheGradeMatchesWhatTheGovernorCounts()
        {
            var calls = Enumerable.Range(1, 14).Select(i => Call(i, "WritePlan", $"plan {i}")).ToList();

            var report = Evaluate([Run(1)], calls);

            report.Meters.Single(m => m.Key == TurnHealthMeterKey.ToolCalls).Used.Should().Be(0);
        }

        [Fact]
        public void SpecialistsAndTheDepthTheyReachedComeFromTheRunTree()
        {
            List<GetAskJoobyRunMonitorTurnFactsQueryRunDto> runs =
            [
                Run(1),
                .. Enumerable.Range(2, 8).Select(i => Run(i, 1, "case-analyst", i == 9 ? 2 : 1))
            ];

            var report = Evaluate(runs, [Call(1, "SpawnAgent", "report")], 10);

            report.Meters.Single(m => m.Key == TurnHealthMeterKey.Delegations).Used.Should().Be(8);
            report.Meters.Single(m => m.Key == TurnHealthMeterKey.Depth).Used.Should().Be(2);
            report.Effort.Should().Be(TurnEffortGrade.Extreme);
        }

        [Fact]
        public void IdenticalCallsAndResultsThatAddedNothingAreWaste()
        {
            var calls = Enumerable.Range(1, 6)
                .Select(i => Call(i, "RunSqlQuery", "same result", "{\"sql\":\"SELECT 1\"}")).ToList();

            var report = Evaluate([Run(1)], calls);

            report.Reasons.Should().Contain(r => r.Code == TurnHealthReasonCode.EffortWastedCalls);
            report.Effort.Should().Be(TurnEffortGrade.Heavy);
        }

        [Fact]
        public void AFailedCallIsAWastedCallEvenWithAFreshResult()
        {
            List<AskJoobyRunMonitorTurnToolCallDto> calls =
            [
                Call(1, "RunSqlQuery", "ok"),
                .. Enumerable.Range(2, 4).Select(i => Call(i, "RunSqlQuery", $"error {i}", status: 2))
            ];

            Evaluate([Run(1)], calls).Reasons.Should().Contain(r => r.Code == TurnHealthReasonCode.EffortWastedCalls);
        }

        [Fact]
        public void DriftSignalsComeFromTheRecordedDetectionEvents()
        {
            var oneSignal = new List<GetAskJoobyRunMonitorTurnFactsQueryEventDto>
            {
                new()
                {
                    KindId = (short)AskJoobyTurnEventKind.DriftDetected,
                    DetailJson = "{\"signals\":[\"OffPlanSpawns\"]}"
                }
            };

            var twoSignals = new List<GetAskJoobyRunMonitorTurnFactsQueryEventDto>
            {
                new()
                {
                    KindId = (short)AskJoobyTurnEventKind.DriftDetected,
                    DetailJson = "{\"signals\":[\"OffPlanSpawns\"]}"
                },
                new()
                {
                    KindId = (short)AskJoobyTurnEventKind.DriftDetected,
                    DetailJson = "{\"signals\":[\"OffPlanSpawns\",\"NoNewEvidence\"]}"
                }
            };

            Evaluate([Run(1)], [Call(1, "RunSqlQuery", "a")], 4, oneSignal).Level.Should().Be(TurnHealthLevel.Watching);
            Evaluate([Run(1)], [Call(1, "RunSqlQuery", "a")], 4, twoSignals).Level.Should()
                .Be(TurnHealthLevel.OffTrack);
        }

        [Fact]
        public void ABrokenEventPayloadIsIgnoredNotFatal()
        {
            List<GetAskJoobyRunMonitorTurnFactsQueryEventDto> events =
            [
                new() { KindId = (short)AskJoobyTurnEventKind.DriftDetected, DetailJson = "{not json" },
                new() { KindId = (short)AskJoobyTurnEventKind.DriftDetected, DetailJson = null }
            ];

            Evaluate([Run(1)], [Call(1, "RunSqlQuery", "a")], 4, events).Level.Should().Be(TurnHealthLevel.OnTrack);
        }

        [Fact]
        public void ATurnEndedForDriftIsOffTrack()
        {
            Evaluate([Run(1)], [Call(1, "RunSqlQuery", "a")], stop: 16).Level.Should().Be(TurnHealthLevel.OffTrack);
        }

        [Fact]
        public void TheHealthBadgesOfTheRunReachTheGrade()
        {
            var report = Evaluate([Run(1)], [Call(1, "RunSqlQuery", "a")], flags: AskJoobyRunHealthFlag.OffAsk
                | AskJoobyRunHealthFlag.WrapUp | AskJoobyRunHealthFlag.Steered);

            report.Reasons.Select(r => r.Code).Should().Equal(TurnHealthReasonCode.OffAsk);
        }

        [Fact]
        public void ATrainingTurnIsStillGradedForEffort()
        {
            List<GetAskJoobyRunMonitorTurnFactsQueryRunDto> runs =
                [Run(1), Run(2, 1, "advanced-analytics-training-gbm", 1)];
            var calls = Enumerable.Range(1, 40).Select(i => Call(i, "RunSqlQuery", "poll")).ToList();

            Evaluate(runs, calls).Effort.Should().Be(TurnEffortGrade.Extreme);
        }

        [Fact]
        public void ATurnThatFollowsAGraphIsStillGradedForEffort()
        {
            var calls = Enumerable.Range(1, 40).Select(i => Call(i, "RunSqlQuery", "poll")).ToList();

            calls.Add(Call(41, "GetGraphWorkflow", "graph"));

            Evaluate([Run(1)], calls).Effort.Should().Be(TurnEffortGrade.Extreme);
        }

        [Fact]
        public void TheTokensAreTheInputAndOutputOfEveryModelCall()
        {
            var report = Evaluate([Run(1)], [Call(1, "RunSqlQuery", "a")], 3);

            report.Meters.Single(m => m.Key == TurnHealthMeterKey.Tokens).Used.Should().Be(3300);
        }

        [Fact]
        public void ALiveTurnMeasuresItsTimeFromNowAndAFinishedOneFromItsDuration()
        {
            var live = Run(1, duration: null);

            var finished = Run(1, duration: 20_000);

            AskJoobyRunMonitorTurnHealth.Evaluate(live, [live], [], Models(1), [], Path(), AskJoobyRunHealthFlag.None,
                start.AddSeconds(100)).Meters.Single(m => m.Key == TurnHealthMeterKey.Elapsed).Used.Should().Be(100);

            AskJoobyRunMonitorTurnHealth.Evaluate(finished, [finished], [], Models(1), [], Path(),
                    AskJoobyRunHealthFlag.None, start.AddSeconds(100)).Meters
                .Single(m => m.Key == TurnHealthMeterKey.Elapsed)
                .Used.Should().Be(20);
        }

        [Fact]
        public void AStoredPeakOnlyEverRaisesTheComputedPeak()
        {
            AskJoobyRunMonitorTurnBuilder.Peak(TurnHealthLevel.OnTrack, (byte)TurnHealthLevel.OffTrack).Should()
                .Be(TurnHealthLevel.OffTrack);
            AskJoobyRunMonitorTurnBuilder.Peak(TurnHealthLevel.Watching, (byte)TurnHealthLevel.OnTrack).Should()
                .Be(TurnHealthLevel.Watching);
            AskJoobyRunMonitorTurnBuilder.Peak(TurnHealthLevel.Watching, null).Should().Be(TurnHealthLevel.Watching);
            AskJoobyRunMonitorTurnBuilder.Peak(TurnHealthLevel.Watching, 99).Should().Be(TurnHealthLevel.Watching);
            AskJoobyRunMonitorTurnBuilder.Peak(TurnEffortGrade.Proportionate, (byte)TurnEffortGrade.Extreme).Should()
                .Be(TurnEffortGrade.Extreme);
            AskJoobyRunMonitorTurnBuilder.Peak(TurnEffortGrade.Heavy, 0).Should().Be(TurnEffortGrade.Heavy);
        }
    }
}