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
using System.Linq;
using FluentAssertions;
using Jube.AskJooby.Delegation.Models;
using Jube.AskJooby.Drift.Models;
using Jube.AskJooby.Governance;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Observability;
using Xunit;

namespace Jube.Test.AskJooby.Health
{
    [Trait("Category", "AskJooby")]
    public sealed class TurnGovernorHealthTests
    {
        private static TurnGovernor Governor(TurnGovernorOptions? options = null, TurnActivityLedger? ledger = null,
            ManualTimeProvider? clock = null)
        {
            var chosen = options ?? TurnGovernorOptions.Default;

            return new TurnGovernor(
                chosen with { Health = chosen.Health ?? new TurnHealthThresholds(HeavyRagSearches: 4, HeavyToolCalls: 10) },
                ledger ?? new TurnActivityLedger(), null, clock ?? new ManualTimeProvider());
        }

        private static void Call(TurnGovernor governor, TurnActivityLedger ledger, string tool, string? result,
            bool failed = false)
        {
            ledger.RecordToolCall();
            governor.RecordToolOutcome(tool, false, result, failed);
        }

        [Fact]
        public void ATurnThatHasDoneNothingIsOnTrackWithAllItsMetersAtZero()
        {
            var report = Governor().Health();

            report.Level.Should().Be(TurnHealthLevel.OnTrack);
            report.Effort.Should().Be(TurnEffortGrade.Proportionate);
            report.Meters.Where(m => m.Key != TurnHealthMeterKey.Depth).Should().OnlyContain(m => m.Used == 0);
        }

        [Fact]
        public void DocumentationSearchesAreCountedByNameAndNothingElseIs()
        {
            var ledger = new TurnActivityLedger();
            var governor = Governor(ledger: ledger);

            for (var i = 0; i < 7; i++)
            {
                Call(governor, ledger, "SearchRag", $"passage {i}");
            }

            Call(governor, ledger, "RunSqlQuery", "rows");

            var report = governor.Health();

            report.Meters.Single(m => m.Key == TurnHealthMeterKey.RagSearches).Used.Should().Be(7);
            report.Meters.Single(m => m.Key == TurnHealthMeterKey.ToolCalls).Used.Should().Be(8);
            report.Effort.Should().Be(TurnEffortGrade.Heavy);
            report.Reasons.Should().Contain(r => r.Code == TurnHealthReasonCode.EffortRagSearches);
        }

        [Fact]
        public void ARepeatedCallWithIdenticalArgumentsIsWasteAndAThirdOneIsARetryLoop()
        {
            var ledger = new TurnActivityLedger();
            var governor = Governor(ledger: ledger);

            governor.RecordToolSignature("RunSqlQuery", "{\"sql\":\"SELECT 1\"}");
            governor.RecordToolSignature("RunSqlQuery", "{\"sql\":\"SELECT 1\"}");

            governor.Health().Reasons.Should().NotContain(r => r.Code == TurnHealthReasonCode.RetryLoop);

            governor.RecordToolSignature("RunSqlQuery", "{\"sql\":\"SELECT 1\"}");

            governor.Health().Reasons.Should().Contain(r => r.Code == TurnHealthReasonCode.RetryLoop);
            governor.Health().Level.Should().Be(TurnHealthLevel.Watching);
        }

        [Fact]
        public void ResultsThatAddNothingAreWastedCallsAndEvenOneOfEachIsNotYetHeavy()
        {
            var ledger = new TurnActivityLedger();
            var governor = Governor(ledger: ledger);

            Call(governor, ledger, "RunSqlQuery", "same");

            for (var i = 0; i < 3; i++)
            {
                Call(governor, ledger, "RunSqlQuery", "same");
            }

            governor.Health().Effort.Should().Be(TurnEffortGrade.Proportionate);

            Call(governor, ledger, "RunSqlQuery", "Same");

            governor.Health().Effort.Should().Be(TurnEffortGrade.Heavy);
            governor.Health().Reasons.Should().Contain(r => r.Code == TurnHealthReasonCode.EffortWastedCalls);
        }

        [Fact]
        public void CallsMadeAfterThereWasEnoughEvidenceAreCountedFromTheEighthNewResult()
        {
            var ledger = new TurnActivityLedger();
            var governor = Governor(ledger: ledger);

            for (var i = 0; i < 8; i++)
            {
                Call(governor, ledger, "RunSqlQuery", $"result {i}");
            }

            governor.Health().Reasons.Should().NotContain(r => r.Code == TurnHealthReasonCode.EffortCallsAfterEvidence);

            for (var i = 8; i < 14; i++)
            {
                Call(governor, ledger, "RunSqlQuery", $"result {i}");
            }

            governor.Health().Reasons.Should().Contain(r => r.Code == TurnHealthReasonCode.EffortCallsAfterEvidence
                                                            && r.Value == 6);
        }

        [Fact]
        public void SpecialistsAndTheDepthTheyReachedAreMeteredAgainstTheLimits()
        {
            var ledger = new TurnActivityLedger();
            var governor = Governor(new TurnGovernorOptions(MaxAgentsSpawned: 10, MaxSpawnDepth: 4), ledger);

            for (var i = 0; i < 7; i++)
            {
                ledger.RecordAgentCall();
            }

            governor.NoteDepth(2);
            governor.NoteDepth(1);

            var report = governor.Health();

            report.Meters.Single(m => m.Key == TurnHealthMeterKey.Delegations).Percent.Should().Be(70);
            report.Meters.Single(m => m.Key == TurnHealthMeterKey.Depth).Used.Should().Be(2);
            report.Level.Should().Be(TurnHealthLevel.Watching);
        }

        [Fact]
        public void AnOffPlanSpecialistMakesTheTurnWatchedWhateverTheDriftModeIs()
        {
            foreach (var mode in new[] { DriftMode.Off, DriftMode.Observe, DriftMode.Steer, DriftMode.Enforce })
            {
                var ledger = new TurnActivityLedger();
                var governor = Governor(new TurnGovernorOptions(Drift: new DriftOptions(mode)), ledger);

                for (var i = 0; i < 4; i++)
                {
                    governor.RecordModelCall();
                }

                governor.RecordSpawn("assistant-admin", SpawnAlignment.OffPlan, true);
                governor.RecordToolOutcome("SpawnAgent", true, "report", false);

                var report = governor.Health();

                report.Reasons.Should().Contain(r => r.Code == TurnHealthReasonCode.OffPlanSpawns, mode.ToString());
                report.Level.Should().BeOneOf(TurnHealthLevel.Watching, TurnHealthLevel.OffTrack);
            }
        }

        [Fact]
        public void ATurnThatNamesATrainingSpecialistIsStillGradedForEffort()
        {
            var ledger = new TurnActivityLedger();
            var governor = Governor(ledger: ledger);

            governor.RecordSpawn("advanced-analytics-training-x", SpawnAlignment.None, true);

            for (var i = 0; i < 30; i++)
            {
                Call(governor, ledger, "RunSqlQuery", "poll");
            }

            var report = governor.Health();

            report.Effort.Should().Be(TurnEffortGrade.Extreme);
            report.Level.Should().Be(TurnHealthLevel.Watching);
        }

        [Fact]
        public void ATurnEndedBecauseItDriftedIsOffTrack()
        {
            var governor = Governor();

            governor.ForceStop(TurnStopReason.Drift);

            governor.Health().Level.Should().Be(TurnHealthLevel.OffTrack);
        }

        [Fact]
        public void ElapsedTimeIsMeteredAgainstTheWallClock()
        {
            var clock = new ManualTimeProvider();
            var governor = Governor(new TurnGovernorOptions(RootWallClockSeconds: 100), clock: clock);

            clock.Advance(TimeSpan.FromSeconds(95));

            var report = governor.Health();

            report.Meters.Single(m => m.Key == TurnHealthMeterKey.Elapsed).Percent.Should().Be(95);
            report.Level.Should().Be(TurnHealthLevel.OffTrack);
        }

        [Fact]
        public void HealthIsOnByDefaultAndTheSettingCanSwitchItOff()
        {
            Governor().HealthEnabled.Should().BeTrue();
            Governor(new TurnGovernorOptions(Health: new TurnHealthThresholds(Enabled: false))).HealthEnabled.Should()
                .BeFalse();
        }

        [Fact]
        public void AChangeIsReportedOnceAndAnUnchangedGradeIsNotReportedAgain()
        {
            var ledger = new TurnActivityLedger();
            var governor = Governor(ledger: ledger);

            governor.TryTakeHealthChange(out _).Should().BeFalse("a quiet turn has nothing to report");
            governor.TryTakeHealthChange(out _).Should().BeFalse();

            for (var i = 0; i < 7; i++)
            {
                Call(governor, ledger, "SearchRag", $"passage {i}");
            }

            governor.TryTakeHealthChange(out var changed).Should().BeTrue();
            changed.Effort.Should().Be(TurnEffortGrade.Heavy);
            governor.TryTakeHealthChange(out _).Should().BeFalse();
        }

        [Fact]
        public void ThePeakIsTheWorstGradeSeenEvenAfterTheTurnRecovers()
        {
            var ledger = new TurnActivityLedger();
            var governor = Governor(new TurnGovernorOptions(Drift: new DriftOptions()), ledger);

            for (var i = 0; i < 4; i++)
            {
                governor.RecordModelCall();
            }

            governor.RecordSpawn("assistant-admin", SpawnAlignment.OffPlan, true);
            governor.RecordToolOutcome("SpawnAgent", true, "report", false);
            governor.Health().Level.Should().Be(TurnHealthLevel.Watching);

            governor.PeakHealthLevel.Should().Be(TurnHealthLevel.Watching);
            governor.PeakHealthEffort.Should().Be(TurnEffortGrade.Proportionate);
        }

        [Fact]
        public void ReadingHealthNeverChangesWhatTheTurnDoesOrIsAllowedToDo()
        {
            var ledger = new TurnActivityLedger();
            var governor = Governor(ledger: ledger);

            for (var i = 0; i < 40; i++)
            {
                Call(governor, ledger, "SearchRag", $"passage {i}");
            }

            var before = governor.Assess();

            governor.Health();
            governor.Health();

            governor.Assess().Should().Be(before);
            governor.HardReason.Should().BeNull();
            ledger.ToolCalls.Should().Be(40);
        }
    }
}