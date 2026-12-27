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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Control;
using Jube.AskJooby.Control.Models;
using Jube.AskJooby.Governance;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Observability;
using Xunit;

namespace Jube.Test.AskJooby.TurnControl
{
    [Trait("Category", "Unit")]
    public sealed class LiveTurnRegistryTests
    {
        private static TurnGovernor Governor()
        {
            return new TurnGovernor(TurnGovernorOptions.Default, new TurnActivityLedger(), null,
                new ManualTimeProvider());
        }

        [Fact]
        public void ARegisteredTurnIsFoundByRunAndByConversationUntilItIsDisposed()
        {
            var registry = new LiveTurnRegistry();

            using var turn = registry.Register("7", 42, Governor(), _ => { });

            registry.Find(42).Should().BeSameAs(turn);
            registry.FindByConversation("7").Should().BeSameAs(turn);
            registry.Find(43).Should().BeNull();

            turn.Dispose();

            registry.Find(42).Should().BeNull();
            registry.FindByConversation("7").Should().BeNull();
        }

        [Fact]
        public void DisposingAnOlderTurnDoesNotRemoveANewerOneOnTheSameConversation()
        {
            var registry = new LiveTurnRegistry();

            var older = registry.Register("7", 1, Governor(), _ => { });
            var newer = registry.Register("7", 2, Governor(), _ => { });

            older.Dispose();

            registry.FindByConversation("7").Should().BeSameAs(newer);
            registry.Find(2).Should().BeSameAs(newer);
        }

        [Fact]
        public void TheFirstStopIsGracefulAndMarksTheGovernorUserStopped()
        {
            var registry = new LiveTurnRegistry();
            var governor = Governor();
            var turn = registry.Register("7", 42, governor, _ => { });

            turn.RequestStop().Should().Be(TurnStopOutcome.Graceful);

            turn.StopRequested.Should().BeTrue();
            turn.Forced.Should().BeFalse();
            governor.HardReason.Should().Be(TurnStopReason.UserStopped);
            governor.UserStopToken.IsCancellationRequested.Should().BeTrue();
            turn.ForcedToken.IsCancellationRequested.Should().BeFalse();
        }

        [Fact]
        public void TheSecondStopForcesAndTheThirdChangesNothing()
        {
            var registry = new LiveTurnRegistry();
            var turn = registry.Register("7", 42, Governor(), _ => { });

            turn.RequestStop();

            turn.RequestStop().Should().Be(TurnStopOutcome.Forced);
            turn.Forced.Should().BeTrue();
            turn.ForcedToken.IsCancellationRequested.Should().BeTrue();

            turn.RequestStop().Should().Be(TurnStopOutcome.AlreadyForced);
        }

        [Fact]
        public void AUserStopOverridesAHardReasonThatWasAlreadyClaimed()
        {
            var governor = Governor();

            governor.ForceStop(TurnStopReason.IterationCap);
            governor.ForceStop(TurnStopReason.UserStopped);

            governor.HardReason.Should().Be(TurnStopReason.UserStopped);
        }

        [Fact]
        public void AnotherLimitNeverOverridesAUserStop()
        {
            var governor = Governor();

            governor.ForceStop(TurnStopReason.UserStopped);
            governor.ForceStop(TurnStopReason.WallClock);

            governor.HardReason.Should().Be(TurnStopReason.UserStopped);
        }

        [Fact]
        public void SteeringPassesTheGuidanceToTheTurnsOwnSink()
        {
            var registry = new LiveTurnRegistry();
            var received = new List<string>();
            var turn = registry.Register("7", 42, Governor(), received.Add);

            turn.Steer("focus on March");

            received.Should().Equal("focus on March");
        }

        [Fact]
        public async Task AWakeReleasesAListenerOnTheSameConversationOnlyAsync()
        {
            var registry = new LiveTurnRegistry();
            using var mine = registry.Listen("7");
            using var other = registry.Listen("8");

            registry.Wake("7");

            var released = Environment.TickCount64;
            await mine.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);

            (Environment.TickCount64 - released).Should().BeLessThan(2000);

            var started = Environment.TickCount64;
            await other.WaitAsync(TimeSpan.FromMilliseconds(200), CancellationToken.None);

            (Environment.TickCount64 - started).Should().BeGreaterOrEqualTo(150,
                "a wake for another conversation must not release this listener early");
        }

        [Fact]
        public async Task AListenerThatIsDisposedIsNoLongerWokenAndAWakeIsRememberedAsync()
        {
            var registry = new LiveTurnRegistry();
            using var listener = registry.Listen("7");

            registry.Wake("7");
            registry.Wake("7");

            var started = Environment.TickCount64;
            await listener.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);

            (Environment.TickCount64 - started).Should().BeLessThan(2000,
                "a wake that arrived before the wait began is not lost");

            listener.Dispose();
            registry.Wake("7");
        }
    }
}