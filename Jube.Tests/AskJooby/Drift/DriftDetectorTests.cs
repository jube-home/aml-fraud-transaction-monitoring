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
using Jube.AskJooby.Drift;
using Jube.AskJooby.Drift.Models;
using Xunit;

namespace Jube.Test.AskJooby.Drift
{
    [Trait("Category", "AskJooby")]
    public sealed class DriftDetectorTests
    {
        private static readonly DriftObservation Quiet = new(10, false, string.Empty, false, 0, 0, 0, 0, 0, 0, false,
            false);

        private static DriftDetector Detector(DriftMode mode, int window = 4, bool planExpected = false)
        {
            return new DriftDetector(new DriftOptions(mode, SteerWindowCalls: window, PlanExpected: planExpected));
        }

        private static DriftObservation Planned(int calls, string fingerprint = "0,0,0")
        {
            return Quiet with { ModelCalls = calls, HasPlan = true, PlanFingerprint = fingerprint };
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(1, true)]
        [InlineData(2, true)]
        public void OffPlanSpawnsFireAtTheLimitAndNotBelowIt(int offPlan, bool fires)
        {
            var verdict = Detector(DriftMode.Observe).Evaluate(Quiet with { OffPlanSpawns = offPlan });

            verdict.Signals.Contains(DriftSignal.OffPlanSpawns).Should().Be(fires);
        }

        [Theory]
        [InlineData(7, false)]
        [InlineData(8, true)]
        [InlineData(9, true)]
        public void APlanThatHasNotMovedFiresTheStallSignalAtTheLimitAndNotBelowIt(int callsSincePlan, bool fires)
        {
            var detector = Detector(DriftMode.Observe);

            detector.Evaluate(Planned(4));

            var verdict = detector.Evaluate(Planned(4 + callsSincePlan));

            verdict.Signals.Contains(DriftSignal.PlanStalled).Should().Be(fires);
        }

        [Theory]
        [InlineData(5, false)]
        [InlineData(6, true)]
        [InlineData(7, true)]
        public void ARunOfCallsThatLearnNothingFiresAtTheLimitAndNotBelowIt(int streak, bool fires)
        {
            var verdict = Detector(DriftMode.Observe)
                .Evaluate(Quiet with { NoEvidenceStreak = streak, ToolOutcomes = streak });

            verdict.Signals.Contains(DriftSignal.NoNewEvidence).Should().Be(fires);
        }

        [Theory]
        [InlineData(false, false, false)]
        [InlineData(true, false, true)]
        [InlineData(true, true, false)]
        public void NoPlanWhereOneIsDueFiresOnlyWhenThereIsNoPlan(bool due, bool hasPlan, bool fires)
        {
            var verdict = Detector(DriftMode.Observe).Evaluate(Quiet with
            {
                PlanDue = due, HasPlan = hasPlan, PlanFingerprint = hasPlan ? "0" : string.Empty
            });

            verdict.Signals.Contains(DriftSignal.NoPlan).Should().Be(fires);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void NothingFiresInTheFirstThreeModelCalls(int calls)
        {
            var verdict = Detector(DriftMode.Observe).Evaluate(Quiet with { ModelCalls = calls, OffPlanSpawns = 5 });

            verdict.Should().Be(DriftVerdict.None);
        }

        [Fact]
        public void AnExemptTurnNeverFiresWhateverItDoes()
        {
            var verdict = Detector(DriftMode.Enforce).Evaluate(Quiet with { OffPlanSpawns = 9, Exempt = true });

            verdict.Should().Be(DriftVerdict.None);
        }

        [Fact]
        public void ModeOffNeverFires()
        {
            Detector(DriftMode.Off).Evaluate(Quiet with { OffPlanSpawns = 9 }).Should().Be(DriftVerdict.None);
        }

        [Fact]
        public void ASingleSignalWhileThePlanIsAdvancingIsIgnored()
        {
            var detector = Detector(DriftMode.Observe);

            detector.Evaluate(Planned(8));

            var verdict = detector.Evaluate(Planned(9) with { OffPlanSpawns = 3 });

            verdict.Should().Be(DriftVerdict.None);
        }

        [Fact]
        public void TwoSignalsWhileThePlanIsAdvancingAreReported()
        {
            var detector = Detector(DriftMode.Observe);

            detector.Evaluate(Planned(8));

            var verdict = detector.Evaluate(Planned(9) with
            {
                OffPlanSpawns = 3, NoEvidenceStreak = 6, ToolOutcomes = 6
            });

            verdict.Signals.Should().BeEquivalentTo([DriftSignal.OffPlanSpawns, DriftSignal.NoNewEvidence]);
            verdict.Action.Should().Be(DriftAction.Observed);
        }

        [Fact]
        public void ObserveReportsADetectionOnceAndAgainOnlyWhenTheSignalsChange()
        {
            var detector = Detector(DriftMode.Observe);

            var first = detector.Evaluate(Quiet with { ModelCalls = 5, OffPlanSpawns = 1 });
            var repeat = detector.Evaluate(Quiet with { ModelCalls = 6, OffPlanSpawns = 1 });

            var wider = detector.Evaluate(Quiet with
            {
                ModelCalls = 7, OffPlanSpawns = 1, NoEvidenceStreak = 6, ToolOutcomes = 6
            });

            first.Raised.Should().BeTrue();
            repeat.Raised.Should().BeFalse();
            wider.Raised.Should().BeTrue();
            new[] { first, repeat, wider }.Should().OnlyContain(v => v.Action != DriftAction.Steer
                                                                    && v.Action != DriftAction.Stop);
        }

        [Fact]
        public void SteerModeSendsExactlyOneSteerAndNeverStops()
        {
            var detector = Detector(DriftMode.Steer);

            var actions = Enumerable.Range(5, 12)
                .Select(call => detector.Evaluate(Quiet with { ModelCalls = call, OffPlanSpawns = 2 }).Action)
                .ToList();

            actions.Count(a => a == DriftAction.Steer).Should().Be(1);
            actions.Should().NotContain(DriftAction.Stop);
            detector.SteersSent.Should().Be(1);
        }

        [Theory]
        [InlineData(3, false)]
        [InlineData(4, true)]
        [InlineData(5, true)]
        public void EnforceStopsOnlyOnceTheSteerWindowHasPassedWithoutRecovery(int callsAfterSteer, bool stops)
        {
            var detector = Detector(DriftMode.Enforce);

            detector.Evaluate(Quiet with { ModelCalls = 10, OffPlanSpawns = 2 }).Action.Should()
                .Be(DriftAction.Steer);

            var verdict = detector.Evaluate(Quiet with { ModelCalls = 10 + callsAfterSteer, OffPlanSpawns = 2 });

            (verdict.Action == DriftAction.Stop).Should().Be(stops);
        }

        [Fact]
        public void APlanStepMovingAfterTheSteerIsARecoveryAndTheTurnIsNeverStopped()
        {
            var detector = Detector(DriftMode.Enforce);

            detector.Evaluate(Planned(10, "0,0") with { OffPlanSpawns = 2, NoEvidenceStreak = 6, ToolOutcomes = 6 });

            var recovered = detector.Evaluate(Planned(11, "1,0") with
            {
                OffPlanSpawns = 2, NoEvidenceStreak = 6, ToolOutcomes = 6
            });

            var later = detector.Evaluate(Planned(15, "1,0") with
            {
                OffPlanSpawns = 2, NoEvidenceStreak = 6, ToolOutcomes = 6
            });

            recovered.Recovered.Should().BeTrue();
            later.Action.Should().NotBe(DriftAction.Stop);
        }

        [Fact]
        public void AnAlignedSpawnAfterTheSteerIsARecovery()
        {
            var detector = Detector(DriftMode.Enforce);

            detector.Evaluate(Quiet with { ModelCalls = 10, OffPlanSpawns = 2 });

            detector.Evaluate(Quiet with { ModelCalls = 11, OffPlanSpawns = 2, AlignedSpawns = 1 }).Recovered.Should()
                .BeTrue();

            detector.Evaluate(Quiet with { ModelCalls = 20, OffPlanSpawns = 2, AlignedSpawns = 1 }).Action.Should()
                .NotBe(DriftAction.Stop);
        }

        [Fact]
        public void NewEvidenceAfterTheSteerIsARecovery()
        {
            var detector = Detector(DriftMode.Enforce);

            detector.Evaluate(Quiet with { ModelCalls = 10, OffPlanSpawns = 2 });

            detector.Evaluate(Quiet with { ModelCalls = 11, OffPlanSpawns = 2, NovelEvidence = 1 }).Recovered.Should()
                .BeTrue();
        }

        [Fact]
        public void APlanReplannedWithAReasonResetsTheDetectorAndRearmsOneSteer()
        {
            var detector = Detector(DriftMode.Enforce);

            detector.Evaluate(Planned(10, "0,0") with { OffPlanSpawns = 2, NoEvidenceStreak = 6, ToolOutcomes = 6 })
                .Action.Should().Be(DriftAction.Steer);

            var replanned = detector.Evaluate(Planned(11, "0,0,0") with
            {
                OffPlanSpawns = 2, Replans = 1, PlanReasoned = true
            });

            replanned.Recovered.Should().BeTrue();

            detector.Evaluate(Planned(24, "0,0,0") with { OffPlanSpawns = 5, Replans = 1, PlanReasoned = true })
                .Action.Should().Be(DriftAction.Steer);

            detector.SteersSent.Should().Be(2);
        }

        [Fact]
        public void APlanReplannedWithoutAReasonDoesNotResetTheDetector()
        {
            var detector = Detector(DriftMode.Enforce);

            detector.Evaluate(Planned(10, "0,0") with { OffPlanSpawns = 2, NoEvidenceStreak = 6, ToolOutcomes = 6 })
                .Action.Should().Be(DriftAction.Steer);

            var replanned = detector.Evaluate(Planned(11, "0,0,0") with { OffPlanSpawns = 2, Replans = 1 });

            replanned.Recovered.Should().BeTrue("the plan moved, which is progress on its own");

            detector.Evaluate(Planned(30, "0,0,0") with { OffPlanSpawns = 2, Replans = 1 }).Action.Should()
                .NotBe(DriftAction.Steer);
        }

        [Fact]
        public void AStoppedTurnIsNotStoppedAgain()
        {
            var detector = Detector(DriftMode.Enforce);

            detector.Evaluate(Quiet with { ModelCalls = 10, OffPlanSpawns = 2 });
            detector.Evaluate(Quiet with { ModelCalls = 14, OffPlanSpawns = 2 }).Action.Should().Be(DriftAction.Stop);

            detector.Evaluate(Quiet with { ModelCalls = 15, OffPlanSpawns = 2 }).Should().Be(DriftVerdict.None);
        }

        [Fact]
        public void AReplanResetsTheOffPlanCountSoOnlyNewOffPlanSpawnsCount()
        {
            var detector = Detector(DriftMode.Observe);

            detector.Evaluate(Planned(10, "0,0") with { OffPlanSpawns = 2 });

            detector.Evaluate(Planned(11, "0,0,0") with { OffPlanSpawns = 2, Replans = 1, PlanReasoned = true });

            detector.Evaluate(Planned(12, "0,0,0") with { OffPlanSpawns = 2, Replans = 1, PlanReasoned = true })
                .Signals.Should().NotContain(DriftSignal.OffPlanSpawns);

            detector.Evaluate(Planned(13, "0,0,0") with
                {
                    OffPlanSpawns = 3, Replans = 1, PlanReasoned = true, NoEvidenceStreak = 6, ToolOutcomes = 6
                }).Signals.Should().Contain(DriftSignal.OffPlanSpawns);
        }
    }
}
