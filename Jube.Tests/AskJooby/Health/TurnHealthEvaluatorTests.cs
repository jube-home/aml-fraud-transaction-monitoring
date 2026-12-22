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

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.AskJooby.Drift.Models;
using Jube.AskJooby.Health;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Observability.Models;
using Xunit;

namespace Jube.Test.AskJooby.Health
{
    [Trait("Category", "Unit")]
    public sealed class TurnHealthEvaluatorTests
    {
        private static readonly TurnHealthLimits roomy = new(MaxModelCalls: 1000, MaxToolCalls: 1000,
            MaxRagSearches: 1000, MaxDelegations: 1000, MaxDepth: 4, TokenBudget: 0, WallClockSeconds: 0);

        private static TurnHealthInput Input(
            int modelCalls = 4, int toolCalls = 2, int ragSearches = 0, int delegations = 0, int depth = 0,
            long tokens = 0, double elapsed = 0, TurnHealthLimits? limits = null,
            IReadOnlyList<DriftSignal>? signals = null, TurnHealthRunFlag flags = TurnHealthRunFlag.None,
            int repeated = 0, int noNew = 0, bool hasPlan = false, int planSpecialistSteps = 0, int evidence = 3,
            int afterEvidence = 0, bool endedOffTrack = false, bool exempt = false, int routeStage = 0,
            bool routeDeclined = false)
        {
            return new TurnHealthInput(modelCalls, toolCalls, ragSearches, delegations, depth, tokens, elapsed,
                limits ?? roomy, signals ?? [], (int)flags, repeated, noNew, hasPlan, planSpecialistSteps, evidence,
                afterEvidence, endedOffTrack, exempt, routeStage, routeDeclined);
        }

        private static TurnHealthReport Evaluate(TurnHealthInput input, TurnHealthThresholds? thresholds = null)
        {
            return TurnHealthEvaluator.Evaluate(input,
                thresholds ?? new TurnHealthThresholds(HeavyRagSearches: 4, HeavyToolCalls: 10));
        }

        [Fact]
        public void ANormalShortTurnIsOnTrackAndProportionateWithNothingToSay()
        {
            var report = Evaluate(Input());

            report.Level.Should().Be(TurnHealthLevel.OnTrack);
            report.Effort.Should().Be(TurnEffortGrade.Proportionate);
            report.Advice.Should().Be(TurnHealthAdvice.Continue);
            report.Reasons.Should().BeEmpty();
            report.Summary.Should().Be("On track.");
        }

        [Fact]
        public void ATurnWithNothingYetHasSevenMeters()
        {
            Evaluate(Input()).Meters.Select(m => m.Key).Should().Equal(
                TurnHealthMeterKey.ModelCalls, TurnHealthMeterKey.ToolCalls, TurnHealthMeterKey.RagSearches,
                TurnHealthMeterKey.Delegations, TurnHealthMeterKey.Depth, TurnHealthMeterKey.Tokens,
                TurnHealthMeterKey.Elapsed);
        }

        public static TheoryData<string, int, TurnHealthLevel> BudgetEdges()
        {
            var data = new TheoryData<string, int, TurnHealthLevel>();

            foreach (var meter in new[]
                         { "ModelCalls", "ToolCalls", "RagSearches", "Delegations", "Tokens", "Elapsed" })
            {
                data.Add(meter, 59, TurnHealthLevel.OnTrack);
                data.Add(meter, 60, TurnHealthLevel.Watching);
                data.Add(meter, 89, TurnHealthLevel.Watching);
                data.Add(meter, 90, TurnHealthLevel.OffTrack);
                data.Add(meter, 100, TurnHealthLevel.OffTrack);
            }

            return data;
        }

        [Theory]
        [MemberData(nameof(BudgetEdges))]
        public void AnyLimitIsWatchedAtSixtyPercentAndOffTrackAtNinety(string meter, int percent,
            TurnHealthLevel expected)
        {
            var limits = new TurnHealthLimits(100, 100, 100, 100, 4, 100, 100);

            var input = meter switch
            {
                "ModelCalls" => Input(modelCalls: percent, limits: limits),
                "ToolCalls" => Input(toolCalls: percent, limits: limits),
                "RagSearches" => Input(ragSearches: percent, limits: limits),
                "Delegations" => Input(delegations: percent, limits: limits),
                "Tokens" => Input(tokens: percent, limits: limits),
                _ => Input(elapsed: percent, limits: limits)
            };

            var report = Evaluate(input, new TurnHealthThresholds(HeavyRagSearches: 1000, HeavyToolCalls: 1000,
                HeavyDelegations: 1000, HeavyTokensPerEvidence: 1_000_000));

            report.Level.Should().Be(expected, meter);

            if (expected == TurnHealthLevel.OnTrack)
            {
                return;
            }

            var reason = report.Reasons.Single(r => r.Code == TurnHealthReasonCode.BudgetNearLimit);

            reason.Subject.Should().Be(meter);
            reason.Severity.Should().Be(expected);
        }

        [Fact]
        public void TheThresholdsComeFromTheSettingsNotFromTheCode()
        {
            var limits = new TurnHealthLimits(100, 100, 100, 100, 4, 0, 0);
            var thresholds = new TurnHealthThresholds(WatchPercent: 30, OffTrackPercent: 50);

            Evaluate(Input(modelCalls: 29, limits: limits), thresholds).Level.Should().Be(TurnHealthLevel.OnTrack);
            Evaluate(Input(modelCalls: 30, limits: limits), thresholds).Level.Should().Be(TurnHealthLevel.Watching);
            Evaluate(Input(modelCalls: 50, limits: limits), thresholds).Level.Should().Be(TurnHealthLevel.OffTrack);
        }

        [Fact]
        public void ReachingTheDepthCeilingIsNotByItselfAGradeBecauseSpecialistsOfSpecialistsAreNormal()
        {
            var report = Evaluate(Input(depth: 4, limits: roomy));

            report.Level.Should().Be(TurnHealthLevel.OnTrack);
            report.Meters.Single(m => m.Key == TurnHealthMeterKey.Depth).Percent.Should().Be(100);
        }

        [Fact]
        public void AMeterWithNoLimitNeverGrades()
        {
            Evaluate(Input(tokens: 9_000_000, elapsed: 99999, evidence: 1000)).Level.Should()
                .Be(TurnHealthLevel.OnTrack);
        }

        [Theory]
        [InlineData(DriftSignal.OffPlanSpawns, TurnHealthReasonCode.OffPlanSpawns)]
        [InlineData(DriftSignal.PlanStalled, TurnHealthReasonCode.PlanStalled)]
        [InlineData(DriftSignal.NoNewEvidence, TurnHealthReasonCode.NoNewEvidence)]
        [InlineData(DriftSignal.NoPlan, TurnHealthReasonCode.NoPlan)]
        public void OneDriftSignalIsWatchingAndNamesItsReason(DriftSignal signal, TurnHealthReasonCode code)
        {
            var report = Evaluate(Input(signals: [signal]));

            report.Level.Should().Be(TurnHealthLevel.Watching);
            report.Reasons.Should().ContainSingle(r => r.Code == code);
        }

        [Fact]
        public void TwoDriftSignalsTogetherAreOffTrackAndTheAdviceIsToAnswer()
        {
            var report = Evaluate(Input(signals: [DriftSignal.OffPlanSpawns, DriftSignal.NoNewEvidence]));

            report.Level.Should().Be(TurnHealthLevel.OffTrack);
            report.Advice.Should().Be(TurnHealthAdvice.AnswerNow);
            report.Reasons.Should().OnlyContain(r => r.Severity == TurnHealthLevel.OffTrack);
        }

        [Fact]
        public void ARepeatedSignalCountsOnce()
        {
            Evaluate(Input(signals: [DriftSignal.NoPlan, DriftSignal.NoPlan])).Level.Should()
                .Be(TurnHealthLevel.Watching);
        }

        [Theory]
        [InlineData(AgentRoutingStage.Model)]
        [InlineData(AgentRoutingStage.Default)]
        [InlineData(AgentRoutingStage.Safeguard)]
        public void AGuessedRouteIsNamedAsAReasonWithoutDowngradingTheTurn(AgentRoutingStage stage)
        {
            var report = Evaluate(Input(routeStage: (int)stage));

            report.Reasons.Select(r => r.Code).Should().Contain(TurnHealthReasonCode.RouteUncertain);
            report.Level.Should().Be(TurnHealthLevel.OnTrack);
        }

        [Theory]
        [InlineData(AgentRoutingStage.Pattern)]
        [InlineData(AgentRoutingStage.Embedding)]
        [InlineData(AgentRoutingStage.Pinned)]
        public void ARouteDecidedByARuleOrByMeaningIsNotFlagged(AgentRoutingStage stage)
        {
            Evaluate(Input(routeStage: (int)stage)).Reasons.Select(r => r.Code).Should()
                .NotContain(TurnHealthReasonCode.RouteUncertain);
        }

        [Fact]
        public void ASpecialistThatSaidItWasOutOfScopeMakesTheTurnWatching()
        {
            var report = Evaluate(Input(routeStage: (int)AgentRoutingStage.Embedding, routeDeclined: true));

            report.Reasons.Select(r => r.Code).Should().Contain(TurnHealthReasonCode.RouteDeclined);
            report.Level.Should().Be(TurnHealthLevel.Watching);
        }

        [Fact]
        public void AnExemptTurnIgnoresDriftSignalsButIsStillGradedForEffort()
        {
            var report = Evaluate(Input(signals: [DriftSignal.OffPlanSpawns, DriftSignal.PlanStalled],
                toolCalls: 90, ragSearches: 40, exempt: true));

            report.Effort.Should().Be(TurnEffortGrade.Extreme);
            report.Level.Should().Be(TurnHealthLevel.Watching);
        }

        [Theory]
        [InlineData(TurnHealthRunFlag.RetryLoop, TurnHealthReasonCode.RetryLoop)]
        [InlineData(TurnHealthRunFlag.FanOut, TurnHealthReasonCode.FanOut)]
        [InlineData(TurnHealthRunFlag.Bounce, TurnHealthReasonCode.Bounce)]
        [InlineData(TurnHealthRunFlag.GuardBlock, TurnHealthReasonCode.GuardBlock)]
        [InlineData(TurnHealthRunFlag.AnomalousFinish, TurnHealthReasonCode.AnomalousFinish)]
        [InlineData(TurnHealthRunFlag.OffAsk, TurnHealthReasonCode.OffAsk)]
        [InlineData(TurnHealthRunFlag.NotWhatIAsked, TurnHealthReasonCode.NotWhatIAsked)]
        [InlineData(TurnHealthRunFlag.Drift, TurnHealthReasonCode.DriftRecorded)]
        public void EachHealthBadgeOfTheRunMakesTheTurnWatchedWithItsOwnReason(TurnHealthRunFlag flag,
            TurnHealthReasonCode code)
        {
            var report = Evaluate(Input(flags: flag));

            report.Level.Should().Be(TurnHealthLevel.Watching);
            report.Reasons.Should().ContainSingle(r => r.Code == code);
        }

        [Fact]
        public void TheDriftBadgeAddsNothingWhenTheSignalsThemselvesAreKnown()
        {
            var report = Evaluate(Input(flags: TurnHealthRunFlag.Drift, signals: [DriftSignal.PlanStalled]));

            report.Reasons.Should().NotContain(r => r.Code == TurnHealthReasonCode.DriftRecorded);
        }

        [Fact]
        public void ATurnEndedForMovingAwayIsOffTrack()
        {
            var report = Evaluate(Input(endedOffTrack: true));

            report.Level.Should().Be(TurnHealthLevel.OffTrack);
            report.Reasons.Should().Contain(r => r.Code == TurnHealthReasonCode.EndedOffTrack);
        }

        public static TheoryData<string, int, int, TurnEffortGrade> EffortEdges()
        {
            var data = new TheoryData<string, int, int, TurnEffortGrade>();

            foreach (var (signal, heavy) in new[]
                     {
                         ("RagSearches", 4), ("ToolCalls", 10), ("Delegations", 4), ("Wasted", 4),
                         ("AfterEvidence", 6), ("SpawnsOverPlan", 2)
                     })
            {
                data.Add(signal, heavy, heavy - 1, TurnEffortGrade.Proportionate);
                data.Add(signal, heavy, heavy, TurnEffortGrade.Heavy);
                data.Add(signal, heavy, heavy * 2 - 1, TurnEffortGrade.Heavy);
                data.Add(signal, heavy, heavy * 2, TurnEffortGrade.Extreme);
            }

            return data;
        }

        private static TurnHealthInput EffortInput(string signal, int value)
        {
            return signal switch
            {
                "RagSearches" => Input(ragSearches: value),
                "ToolCalls" => Input(toolCalls: value),
                "Delegations" => Input(delegations: value),
                "Wasted" => Input(noNew: value),
                "AfterEvidence" => Input(afterEvidence: value),
                _ => Input(delegations: value, hasPlan: true, planSpecialistSteps: 0)
            };
        }

        [Theory]
        [MemberData(nameof(EffortEdges))]
        public void EachEffortSignalIsHeavyAtItsThresholdAndExtremeAtTwiceIt(string signal, int heavy, int value,
            TurnEffortGrade expected)
        {
            var thresholds = new TurnHealthThresholds(HeavyRagSearches: 4, HeavyToolCalls: 10,
                HeavyDelegations: signal == "SpawnsOverPlan" ? 1000 : 4);

            var report = Evaluate(EffortInput(signal, value), thresholds);

            report.Effort.Should().Be(expected, $"{signal} {value} of heavy {heavy}");
        }

        [Fact]
        public void RepeatedCallsAndResultsThatAddedNothingAreTheSameWasteAndTheLargerCounts()
        {
            Evaluate(Input(repeated: 4, noNew: 1)).Effort.Should().Be(TurnEffortGrade.Heavy);
            Evaluate(Input(repeated: 1, noNew: 4)).Effort.Should().Be(TurnEffortGrade.Heavy);
            Evaluate(Input(repeated: 3, noNew: 3)).Effort.Should().Be(TurnEffortGrade.Proportionate);
        }

        [Theory]
        [InlineData(3, 119_999, TurnEffortGrade.Proportionate)]
        [InlineData(3, 120_000, TurnEffortGrade.Heavy)]
        [InlineData(3, 239_999, TurnEffortGrade.Heavy)]
        [InlineData(3, 240_000, TurnEffortGrade.Extreme)]
        public void TokensForEachPieceOfEvidenceAreGradedOnceThereHasBeenEnoughOfTheTurnToJudge(int evidence,
            long tokens, TurnEffortGrade expected)
        {
            Evaluate(Input(modelCalls: 5, tokens: tokens, evidence: evidence)).Effort.Should().Be(expected);
        }

        [Fact]
        public void TokensAreNotJudgedBeforeThirdModelCallAndNoEvidenceCountsAsOne()
        {
            Evaluate(Input(modelCalls: 2, tokens: 900_000, evidence: 0)).Effort.Should()
                .Be(TurnEffortGrade.Proportionate);
            Evaluate(Input(modelCalls: 3, tokens: 40_000, evidence: 0)).Effort.Should().Be(TurnEffortGrade.Heavy);
        }

        [Fact]
        public void SpawnsBeyondThePlanAreOnlyJudgedWhenThereIsAPlan()
        {
            var thresholds = new TurnHealthThresholds(HeavyRagSearches: 4, HeavyToolCalls: 10, HeavyDelegations: 1000);

            Evaluate(Input(delegations: 9), thresholds).Effort.Should().Be(TurnEffortGrade.Proportionate);
            Evaluate(Input(delegations: 5, hasPlan: true, planSpecialistSteps: 3), thresholds).Effort.Should()
                .Be(TurnEffortGrade.Heavy);
            Evaluate(Input(delegations: 5, hasPlan: true, planSpecialistSteps: 4), thresholds).Effort.Should()
                .Be(TurnEffortGrade.Proportionate);
        }

        [Fact]
        public void ThreeHeavySignalsAtOnceMakeTheTurnExtremeEvenIfNoneIsExtremeOnItsOwn()
        {
            var report = Evaluate(Input(ragSearches: 6, toolCalls: 15, delegations: 4));

            report.Effort.Should().Be(TurnEffortGrade.Extreme);
            report.Reasons.Count(r => r.Code is TurnHealthReasonCode.EffortRagSearches
                or TurnHealthReasonCode.EffortToolCalls or TurnHealthReasonCode.EffortDelegations).Should().Be(3);
        }

        [Fact]
        public void TwoHeavySignalsStayHeavy()
        {
            Evaluate(Input(ragSearches: 4, toolCalls: 10)).Effort.Should().Be(TurnEffortGrade.Heavy);
        }

        [Fact]
        public void TheExtremeMultipleIsASetting()
        {
            var thresholds = new TurnHealthThresholds(HeavyRagSearches: 4, HeavyToolCalls: 10, ExtremeMultiplier: 3.0);

            Evaluate(Input(ragSearches: 8), thresholds).Effort.Should().Be(TurnEffortGrade.Heavy);
            Evaluate(Input(ragSearches: 12), thresholds).Effort.Should().Be(TurnEffortGrade.Extreme);
        }

        [Fact]
        public void AMultipleBelowOneIsReadAsOneSoAHeavyTurnIsAlsoExtreme()
        {
            Evaluate(Input(ragSearches: 4), new TurnHealthThresholds(HeavyRagSearches: 4, HeavyToolCalls: 10,
                ExtremeMultiplier: 0.2)).Effort.Should()
                .Be(TurnEffortGrade.Extreme);
        }

        [Fact]
        public void HeavyEffortAloneMakesATurnWatchedNotOffTrackAndAnExtremeTurnThatAnswersIsStillOnlyWatched()
        {
            var heavy = Evaluate(Input(ragSearches: 4));
            var extreme = Evaluate(Input(ragSearches: 8));

            heavy.Level.Should().Be(TurnHealthLevel.Watching);
            extreme.Level.Should().Be(TurnHealthLevel.Watching);
            extreme.Effort.Should().Be(TurnEffortGrade.Extreme);
        }

        [Fact]
        public void ExtremeEffortWithAnyDriftSignalIsOffTrack()
        {
            var report = Evaluate(Input(ragSearches: 8, signals: [DriftSignal.NoNewEvidence]));

            report.Level.Should().Be(TurnHealthLevel.OffTrack);
        }

        [Fact]
        public void AnOnTrackProportionateTurnIsToldToCarryOn()
        {
            var report = Evaluate(Input());

            report.Level.Should().Be(TurnHealthLevel.OnTrack);
            report.Effort.Should().Be(TurnEffortGrade.Proportionate);
            report.Advice.Should().Be(TurnHealthAdvice.Continue);
        }

        [Fact]
        public void TooManySpecialistsAreToldToStopDelegating()
        {
            Evaluate(Input(delegations: 4)).Advice.Should().Be(TurnHealthAdvice.StopDelegating);
            Evaluate(Input(signals: [DriftSignal.OffPlanSpawns])).Advice.Should().Be(TurnHealthAdvice.StopDelegating);
        }

        [Fact]
        public void WideSearchingIsToldToNarrow()
        {
            Evaluate(Input(ragSearches: 7)).Advice.Should().Be(TurnHealthAdvice.Narrow);
            Evaluate(Input(signals: [DriftSignal.NoNewEvidence])).Advice.Should().Be(TurnHealthAdvice.Narrow);
        }

        [Fact]
        public void ANearlyUsedUpLimitIsToldToAnswerNow()
        {
            var limits = new TurnHealthLimits(100, 1000, 1000, 1000, 4, 0, 0);

            Evaluate(Input(modelCalls: 95, limits: limits)).Advice.Should().Be(TurnHealthAdvice.AnswerNow);
        }

        [Fact]
        public void TheSummaryNamesTheLevelTheEffortAndWhatToDo()
        {
            Evaluate(Input(ragSearches: 7)).Summary.Should().Be(
                "Watching, effort Heavy. Narrow the question and stop widening the search.");

            Evaluate(Input(signals: [DriftSignal.OffPlanSpawns, DriftSignal.PlanStalled])).Summary.Should().StartWith(
                "Off track.");
        }

        [Fact]
        public void ReasonsComeMostSeriousFirst()
        {
            var report = Evaluate(Input(signals: [DriftSignal.OffPlanSpawns, DriftSignal.PlanStalled],
                ragSearches: 7, flags: TurnHealthRunFlag.OffAsk));

            report.Reasons.Select(r => r.Severity).Should().BeInDescendingOrder();
        }

        [Fact]
        public void ThePeakKeepsTheWorseOfTwoGrades()
        {
            TurnHealthEvaluator.Peak(TurnHealthLevel.Watching, TurnHealthLevel.OffTrack).Should()
                .Be(TurnHealthLevel.OffTrack);
            TurnHealthEvaluator.Peak(TurnHealthLevel.OffTrack, TurnHealthLevel.OnTrack).Should()
                .Be(TurnHealthLevel.OffTrack);
            TurnHealthEvaluator.Peak(TurnEffortGrade.Heavy, TurnEffortGrade.Extreme).Should()
                .Be(TurnEffortGrade.Extreme);
        }

        [Fact]
        public void TheSameInputAlwaysGivesTheSameReport()
        {
            var input = Input(ragSearches: 8, signals: [DriftSignal.PlanStalled], flags: TurnHealthRunFlag.RetryLoop);

            var first = Evaluate(input);
            var second = Evaluate(input);

            second.Level.Should().Be(first.Level);
            second.Reasons.Select(r => r.Code).Should().Equal(first.Reasons.Select(r => r.Code));
            second.Summary.Should().Be(first.Summary);
        }
    }
}