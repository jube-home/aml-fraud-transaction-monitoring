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
using FluentAssertions;
using Jube.AskJooby.Governance;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Observability;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class TurnGovernorTests
    {
        private static TurnGovernor Create(
            TurnGovernorOptions options, out TurnActivityLedger ledger, out ManualTimeProvider clock,
            TokenBudget? budget = null)
        {
            clock = new ManualTimeProvider();
            ledger = new TurnActivityLedger(budget);

            return new TurnGovernor(options, ledger, budget, clock);
        }

        [Fact]
        public void ATurnWellInsideEveryLimitIsLeftAlone()
        {
            var governor = Create(TurnGovernorOptions.Default, out var ledger, out _);

            governor.RecordModelCall();
            ledger.RecordToolCall();

            governor.Assess().Level.Should().Be(TurnLevel.Normal);
            governor.HardReason.Should().BeNull();
        }

        [Fact]
        public void ReachingTheModelCallLimitIsHardAndStaysHard()
        {
            var governor = Create(new TurnGovernorOptions(MaxModelCalls: 10), out _, out _);

            for (var i = 0; i < 10; i++)
            {
                governor.RecordModelCall();
            }

            governor.Assess().Should().Be(new TurnAssessment(TurnLevel.Hard, TurnStopReason.IterationCap));

            governor.HardReason.Should().Be(TurnStopReason.IterationCap,
                "once a turn has been told to wrap up it must not be talked back into carrying on");
        }

        [Fact]
        public void ApproachingALimitSteersOnceBeforeItBecomesHard()
        {
            var governor = Create(new TurnGovernorOptions(MaxModelCalls: 10), out _, out _);

            for (var i = 0; i < 7; i++)
            {
                governor.RecordModelCall();
            }

            governor.Assess().Level.Should().Be(TurnLevel.Soft);

            governor.TryClaimSoftSteer(out var message).Should().BeTrue();
            message.Should().Contain("Answer now");

            governor.TryClaimSoftSteer(out _).Should().BeFalse(
                "the same nudge repeated on every model call would only add noise to the context");

            governor.Assess().Level.Should().Be(TurnLevel.Normal);
        }

        [Fact]
        public void ToolCallsAndSpawnsAreCountedAcrossTheWholeTurnThroughTheLedger()
        {
            var governor = Create(new TurnGovernorOptions(MaxToolCalls: 5, MaxAgentsSpawned: 2),
                out var ledger, out _);

            for (var i = 0; i < 5; i++)
            {
                ledger.RecordToolCall();
            }

            governor.Assess().Reason.Should().Be(TurnStopReason.ToolCap);

            var second = Create(new TurnGovernorOptions(MaxAgentsSpawned: 2), out var secondLedger, out _);
            secondLedger.RecordAgentCall();
            secondLedger.RecordAgentCall();

            second.Assess().Reason.Should().Be(TurnStopReason.SpawnCap);
        }

        [Fact]
        public void HandingBackTooOftenEndsTheTurn()
        {
            var governor = Create(new TurnGovernorOptions(MaxHandBacks: 3), out var ledger, out _);

            ledger.NoteHandBack();
            ledger.NoteHandBack();
            ledger.NoteHandBack();

            governor.Assess().Reason.Should().Be(TurnStopReason.HandBackCap);
        }

        [Fact]
        public void TheWallClockSteersThenStopsAndReportsTimeRemaining()
        {
            var governor = Create(new TurnGovernorOptions(RootWallClockSeconds: 100), out _, out var clock);

            governor.WallClockRemaining.Should().Be(TimeSpan.FromSeconds(100));

            clock.Advance(TimeSpan.FromSeconds(75));

            governor.Assess().Should().Be(new TurnAssessment(TurnLevel.Soft, TurnStopReason.WallClock));
            governor.WallClockRemaining.Should().Be(TimeSpan.FromSeconds(25));

            clock.Advance(TimeSpan.FromSeconds(25));

            governor.Assess().Should().Be(new TurnAssessment(TurnLevel.Hard, TurnStopReason.WallClock));
            governor.WallClockRemaining.Should().Be(TimeSpan.Zero);
        }

        [Fact]
        public void RepeatingTheSameCallSteersAtTheThresholdAndStopsOnTheNextRepeat()
        {
            var governor = Create(new TurnGovernorOptions(LoopRepeatThreshold: 3), out _, out _);

            governor.RecordToolSignature("RunSqlQuery", "{\"sql\":\"select 1\"}");
            governor.RecordToolSignature("RunSqlQuery", "{\"sql\":\"select 1\"}");

            governor.Assess().Level.Should().Be(TurnLevel.Normal);

            governor.RecordToolSignature("RunSqlQuery", "{\"sql\":\"select 1\"}");

            governor.Assess().Should().Be(new TurnAssessment(TurnLevel.Soft, TurnStopReason.LoopDetected));
            governor.TryClaimSoftSteer(out var message).Should().BeTrue();
            message.Should().Contain("repeated the same step");

            governor.RecordToolSignature("RunSqlQuery", "{\"sql\":\"select 1\"}");

            governor.Assess().Should().Be(new TurnAssessment(TurnLevel.Hard, TurnStopReason.LoopDetected),
                "a model that carries on repeating after being told to stop is the loop the turn limit exists for");
        }

        [Fact]
        public void DifferentArgumentsToTheSameToolAreNotALoop()
        {
            var governor = Create(new TurnGovernorOptions(LoopRepeatThreshold: 3), out _, out _);

            for (var i = 0; i < 10; i++)
            {
                governor.RecordToolSignature("SearchRag", "{\"query\":\"q" + i + "\"}");
            }

            governor.Assess().Level.Should().Be(TurnLevel.Normal);
        }

        [Fact]
        public void AnExhaustedTokenBudgetIsAHardStopNotAPoliteRequest()
        {
            var budget = new TokenBudget(100);
            var governor = Create(TurnGovernorOptions.Default, out _, out _, budget);

            budget.Record(150, 0);

            governor.Assess().Reason.Should().Be(TurnStopReason.Budget);
        }

        [Fact]
        public void TheFirstForcedReasonWinsAndIsNotOverwritten()
        {
            var governor = Create(TurnGovernorOptions.Default, out _, out _);

            governor.ForceStop(TurnStopReason.Idle);
            governor.ForceStop(TurnStopReason.WallClock);

            governor.HardReason.Should().Be(TurnStopReason.Idle);
            governor.Assess().Level.Should().Be(TurnLevel.Hard);
        }

        [Fact]
        public void ALimitOfZeroSwitchesThatLimitOffRatherThanTrippingImmediately()
        {
            var governor = Create(
                new TurnGovernorOptions(0, 0, 0, 0, 0, 0, LoopRepeatThreshold: 0),
                out var ledger, out var clock);

            for (var i = 0; i < 500; i++)
            {
                governor.RecordModelCall();
                ledger.RecordToolCall();
                ledger.RecordAgentCall();
                governor.RecordToolSignature("X", "same");
            }

            clock.Advance(TimeSpan.FromHours(5));

            governor.Assess().Level.Should().Be(TurnLevel.Normal);
            governor.WallClockRemaining.Should().BeNull();
        }

        [Fact]
        public void TheRetrievalSteerFiresOnceAndOnlyBeforeAnythingHasBeenSpawned()
        {
            var governor = Create(TurnGovernorOptions.Default, out _, out _);

            governor.TryClaimRetrievalSteer(false, 0).Should().BeFalse("nothing was retrieved to answer from");
            governor.TryClaimRetrievalSteer(true, 2).Should().BeFalse("specialists are already out, so it is too late");
            governor.TryClaimRetrievalSteer(true, 0).Should().BeTrue();
            governor.TryClaimRetrievalSteer(true, 0).Should()
                .BeFalse("a second bounce would stop the model delegating at all");
        }

        [Fact]
        public void CallingOnAfterEnoughEvidenceSteersOnceWithoutStopping()
        {
            var governor = Create(new TurnGovernorOptions(), out _, out _);

            for (var call = 0; call < 14; call++)
            {
                governor.TryClaimSoftSteer(out _).Should().BeFalse();
                governor.RecordToolOutcome("RunSqlQuery", false, $"result {call}", false);
            }

            governor.TryClaimSoftSteer(out var message).Should().BeTrue();
            message.Should().Contain("enough to answer");
            governor.TryClaimSoftSteer(out _).Should().BeFalse();
            governor.HardReason.Should().BeNull();
        }

        [Fact]
        public void TheRetrievalSteerCanBeSwitchedOff()
        {
            var governor = Create(new TurnGovernorOptions(SteerBeforeFirstSpawnWhenRetrieved: false),
                out _, out _);

            governor.TryClaimRetrievalSteer(true, 0).Should().BeFalse();
        }
    }
}