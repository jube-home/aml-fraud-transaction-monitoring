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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs.PlatformHold;
using Xunit;

namespace Jube.Test.BackgroundJobs
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class PlatformHoldGateTests : IDisposable
    {
        public PlatformHoldGateTests()
        {
            PlatformHoldGate.Reset();
        }

        public void Dispose()
        {
            PlatformHoldGate.Reset();
        }

        [Fact]
        public void WhenNotHeldTheWaitCompletesSynchronouslyAndParksNothing()
        {
            var name = $"fast-{Guid.NewGuid():N}";
            var wait = PlatformHoldGate.WaitAsync(name, CancellationToken.None);

            wait.IsCompletedSuccessfully.Should().BeTrue();
            PlatformHoldGate.IsHeld().Should().BeFalse();
            PlatformHoldGate.Snapshot().ParkedNames.Should().NotContain(name);
        }

        [Fact]
        public async Task ManyWaitersParkWhileHeldAndAllCompleteOnReleaseAsync()
        {
            PlatformHoldGate.Set(true);

            var even = $"even-{Guid.NewGuid():N}";
            var odd = $"odd-{Guid.NewGuid():N}";

            var waiters = Enumerable.Range(0, 50)
                .Select(i => PlatformHoldGate.WaitAsync(i % 2 == 0 ? even : odd, CancellationToken.None).AsTask())
                .ToList();

            await Task.Delay(50);

            waiters.Should().OnlyContain(t => !t.IsCompleted);

            var snapshot = PlatformHoldGate.Snapshot();
            snapshot.Held.Should().BeTrue();
            snapshot.Parked.Should().BeGreaterThanOrEqualTo(50);
            snapshot.ParkedNames.Should().Contain([even, odd]);

            PlatformHoldGate.Set(false);

            await Task.WhenAll(waiters).WaitAsync(TimeSpan.FromSeconds(30));

            PlatformHoldGate.Snapshot().ParkedNames.Should().NotContain([even, odd]);
            PlatformHoldGate.LastReleasedUtc().Should().NotBeNull();
        }

        [Fact]
        public async Task CancellationWhileParkedThrowsAndUnparksAsync()
        {
            PlatformHoldGate.Set(true);
            using var cts = new CancellationTokenSource();

            var name = $"cancelled-{Guid.NewGuid():N}";
            var wait = PlatformHoldGate.WaitAsync(name, cts.Token).AsTask();

            // ReSharper disable once MethodSupportsCancellation
            await Task.Delay(50);
            PlatformHoldGate.Snapshot().ParkedNames.Should().Contain(name);

            await cts.CancelAsync();

#pragma warning disable VSTHRD003
            await ((Func<Task>)(() => wait)).Should().ThrowAsync<OperationCanceledException>();
#pragma warning restore VSTHRD003
            PlatformHoldGate.Snapshot().ParkedNames.Should().NotContain(name);
            PlatformHoldGate.IsHeld().Should().BeTrue();
        }

        [Fact]
        public void TheSnapshotCountsInvocationsInFlight()
        {
            var before = PlatformHoldGate.Snapshot().InvocationsInFlight;

            PlatformHoldGate.EnterInvoke();
            PlatformHoldGate.EnterInvoke();
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(before + 2);

            PlatformHoldGate.ExitInvoke();
            PlatformHoldGate.ExitInvoke();
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(before);
        }

        [Fact]
        public async Task HoldAndReleaseRacesNeverLoseAWaiterAsync()
        {
            var waiters = new System.Collections.Concurrent.ConcurrentBag<Task>();
            var name = $"race-{Guid.NewGuid():N}";

            var flipper = Task.Run(() =>
            {
                for (var i = 0; i < 500; i++)
                {
                    PlatformHoldGate.Set(true);
                    PlatformHoldGate.Set(false);
                }
            });

            var callers = Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
            {
                for (var i = 0; i < 500; i++)
                {
                    waiters.Add(PlatformHoldGate.WaitAsync(name, CancellationToken.None).AsTask());
                }
            })).ToList();

            await Task.WhenAll(callers.Append(flipper));

            PlatformHoldGate.Set(false);

            await Task.WhenAll(waiters).WaitAsync(TimeSpan.FromSeconds(30));

            PlatformHoldGate.Snapshot().ParkedNames.Should().NotContain(name);
        }

        [Fact]
        public async Task AWaiterWokenByAReleaseParksAgainIfTheHoldIsSetAgainAsync()
        {
            PlatformHoldGate.Set(true);

            var name = $"again-{Guid.NewGuid():N}";
            var wait = PlatformHoldGate.WaitAsync(name, CancellationToken.None).AsTask();

            await Task.Delay(50);
            PlatformHoldGate.Set(false);
            await wait.WaitAsync(TimeSpan.FromSeconds(30));

            PlatformHoldGate.Set(true);
            var second = PlatformHoldGate.WaitAsync(name, CancellationToken.None).AsTask();

            await Task.Delay(50);
            second.IsCompleted.Should().BeFalse();

            PlatformHoldGate.Set(false);
            await second.WaitAsync(TimeSpan.FromSeconds(30));
        }

        [Fact]
        public void ChangedIsRaisedOnlyOnAnActualTransition()
        {
            var seen = new List<bool>();
            var handler = seen.Add;

            PlatformHoldGate.Changed += handler;

            try
            {
                PlatformHoldGate.Set(false);
                PlatformHoldGate.Set(true);
                PlatformHoldGate.Set(true);
                PlatformHoldGate.Set(false);
                PlatformHoldGate.Set(false);
            }
            finally
            {
                PlatformHoldGate.Changed -= handler;
            }

            seen.Should().Equal(true, false);
        }

        [Fact]
        public void AThrowingHandlerNeitherBlocksTheStateChangeNorOtherHandlers()
        {
            var seen = new List<bool>();
            Action<bool> thrower = _ => throw new InvalidOperationException("handler failure");
            var recorder = seen.Add;

            PlatformHoldGate.Changed += thrower;
            PlatformHoldGate.Changed += recorder;

            try
            {
                var act = () => PlatformHoldGate.Set(true);

                act.Should().NotThrow();
                PlatformHoldGate.IsHeld().Should().BeTrue();

                PlatformHoldGate.Set(false);
                PlatformHoldGate.IsHeld().Should().BeFalse();
            }
            finally
            {
                PlatformHoldGate.Changed -= thrower;
                PlatformHoldGate.Changed -= recorder;
            }

            seen.Should().Equal(true, false);
        }

        [Fact]
        public void HandlersAreInvokedOutsideTheGateLockSoTheyMayCallBackIn()
        {
            var observed = new List<(bool Held, bool IsHeld, int Parked)>();
            Action<bool> handler = held => observed.Add((held, PlatformHoldGate.IsHeld(),
                PlatformHoldGate.Snapshot().Parked));

            PlatformHoldGate.Changed += handler;

            try
            {
                var set = Task.Run(() =>
                {
                    PlatformHoldGate.Set(true);
                    PlatformHoldGate.Set(false);
                });

#pragma warning disable VSTHRD002
                set.Wait(TimeSpan.FromSeconds(30)).Should().BeTrue();
#pragma warning restore VSTHRD002
            }
            finally
            {
                PlatformHoldGate.Changed -= handler;
            }

            observed.Select(s => s.Held).Should().Equal(true, false);
        }

        [Fact]
        public void AHandlerRemovedBeforeATransitionIsNotCalled()
        {
            var calls = 0;
            Action<bool> handler = _ => calls++;

            PlatformHoldGate.Changed += handler;
            PlatformHoldGate.Changed -= handler;

            PlatformHoldGate.Set(true);
            PlatformHoldGate.Set(false);

            calls.Should().Be(0);
        }
    }
}