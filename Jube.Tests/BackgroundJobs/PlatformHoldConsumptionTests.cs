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
using System.Collections.Concurrent;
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
    public sealed class PlatformHoldConsumptionTests : IDisposable
    {
        private readonly ConcurrentQueue<string> calls = new();
        private readonly ConcurrentQueue<Exception> errors = new();

        public PlatformHoldConsumptionTests()
        {
            PlatformHoldGate.Reset();
        }

        public void Dispose()
        {
            PlatformHoldGate.Reset();
        }

        private PlatformHoldConsumption Create(Action? consume = null, Action? cancel = null)
        {
            return new PlatformHoldConsumption(
                () =>
                {
                    calls.Enqueue("consume");
                    consume?.Invoke();
                },
                () =>
                {
                    calls.Enqueue("cancel");
                    cancel?.Invoke();
                },
                errors.Enqueue);
        }

        private static async Task UntilAsync(Func<bool> condition)
        {
            var deadline = DateTime.UtcNow.AddSeconds(30);

            while (!condition())
            {
                if (DateTime.UtcNow > deadline)
                {
                    throw new TimeoutException("The condition was not met.");
                }

                await Task.Delay(10, CancellationToken.None);
            }
        }

        [Fact]
        public void StartingWhenNotHeldConsumesOnceAtOnce()
        {
            var consumption = Create();

            consumption.Start();

            try
            {
                calls.Should().Equal("consume");
                consumption.Consuming.Should().BeTrue();
            }
            finally
            {
                consumption.Stop();
            }
        }

        [Fact]
        public async Task StartingWhileHeldDoesNotConsumeUntilTheReleaseAsync()
        {
            PlatformHoldGate.Set(true);

            var consumption = Create();

            consumption.Start();

            try
            {
                calls.Should().BeEmpty();
                consumption.Consuming.Should().BeFalse();

                PlatformHoldGate.Set(false);

                await UntilAsync(() => consumption.Consuming);

                calls.Should().Equal("consume");
            }
            finally
            {
                consumption.Stop();
            }
        }

        [Fact]
        public async Task AHoldCancelsTheConsumerAndTheReleaseConsumesAgainAsync()
        {
            var consumption = Create();

            consumption.Start();

            try
            {
                PlatformHoldGate.Set(true);
                await UntilAsync(() => !consumption.Consuming);

                PlatformHoldGate.Set(false);
                await UntilAsync(() => consumption.Consuming);

                calls.Should().Equal("consume", "cancel", "consume");
            }
            finally
            {
                consumption.Stop();
            }
        }

        [Fact]
        public void ReconcilingWithoutAChangeDoesNothing()
        {
            var consumption = Create();

            consumption.Start();
            consumption.Reconcile();
            consumption.Reconcile();

            try
            {
                calls.Should().Equal("consume");
            }
            finally
            {
                consumption.Stop();
            }
        }

        [Fact]
        public async Task RapidHoldReleaseHoldSettlesOnCancelledWithAlternatingCallsAsync()
        {
            var consumption = Create();

            consumption.Start();

            try
            {
                PlatformHoldGate.Set(true);
                PlatformHoldGate.Set(false);
                PlatformHoldGate.Set(true);

                await UntilAsync(() => !consumption.Consuming);
                consumption.Reconcile();

                consumption.Consuming.Should().BeFalse();
                Alternates([.. calls]).Should().BeTrue();
                calls.Last().Should().Be("cancel");
            }
            finally
            {
                consumption.Stop();
            }
        }

        [Fact]
        public async Task RapidReleaseHoldReleaseSettlesOnConsumingAsync()
        {
            PlatformHoldGate.Set(true);

            var consumption = Create();

            consumption.Start();

            try
            {
                PlatformHoldGate.Set(false);
                PlatformHoldGate.Set(true);
                PlatformHoldGate.Set(false);

                await UntilAsync(() => consumption.Consuming);
                consumption.Reconcile();

                consumption.Consuming.Should().BeTrue();
                Alternates([.. calls]).Should().BeTrue();
                calls.Last().Should().Be("consume");
            }
            finally
            {
                consumption.Stop();
            }
        }

        [Fact]
        public async Task ManyThreadsTogglingTheHoldNeverConsumeTwiceInARowAndEndInStepWithTheGateAsync()
        {
            var consumption = Create();

            consumption.Start();

            try
            {
                var tasks = Enumerable.Range(0, 8).Select(t => Task.Run(() =>
                {
                    for (var i = 0; i < 200; i++)
                    {
                        PlatformHoldGate.Set((i + t) % 2 == 0);
                        consumption.Reconcile();
                    }
                })).ToArray();

                await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(60), CancellationToken.None);

                PlatformHoldGate.Set(true);
                await UntilAsync(() => !consumption.Consuming);
                consumption.Reconcile();

                consumption.Consuming.Should().BeFalse();

                PlatformHoldGate.Set(false);
                await UntilAsync(() => consumption.Consuming);
                consumption.Reconcile();

                consumption.Consuming.Should().BeTrue();
                Alternates([.. calls]).Should().BeTrue();
                errors.Should().BeEmpty();
            }
            finally
            {
                consumption.Stop();
            }
        }

        [Fact]
        public void StoppingCancelsOnceAndLaterChangesAreIgnored()
        {
            var consumption = Create();

            consumption.Start();
            consumption.Stop();
            consumption.Stop();

            PlatformHoldGate.Set(true);
            consumption.Reconcile();
            PlatformHoldGate.Set(false);
            consumption.Reconcile();

            calls.Should().Equal("consume", "cancel");
            consumption.Consuming.Should().BeFalse();
        }

        [Fact]
        public async Task StoppingWhileHeldDoesNotCancelASecondTimeAsync()
        {
            var consumption = Create();

            consumption.Start();

            PlatformHoldGate.Set(true);
            await UntilAsync(() => !consumption.Consuming);

            consumption.Stop();

            calls.Should().Equal("consume", "cancel");
        }

        [Fact]
        public void AStopThatRacesAReconcileNeverLeavesTheConsumerRunning()
        {
            for (var round = 0; round < 50; round++)
            {
                PlatformHoldGate.Reset();

                var local = new ConcurrentQueue<string>();
                var consumption = new PlatformHoldConsumption(() => local.Enqueue("consume"),
                    () => local.Enqueue("cancel"), errors.Enqueue);

                consumption.Start();

                var toggler = Task.Run(() =>
                {
                    PlatformHoldGate.Set(true);
                    consumption.Reconcile();
                    PlatformHoldGate.Set(false);
                    consumption.Reconcile();
                });

                consumption.Stop();
#pragma warning disable VSTHRD002
                toggler.Wait(TimeSpan.FromSeconds(30)).Should().BeTrue();
#pragma warning restore VSTHRD002

                Thread.Sleep(5);

                consumption.Consuming.Should().BeFalse();
                local.Last().Should().Be("cancel");
                Alternates([.. local]).Should().BeTrue();
            }
        }

        [Fact]
        public void AFailureToConsumeAtStartPropagatesAndIsRetriedOnTheNextChange()
        {
            var fail = true;
            var consumption = Create(() =>
            {
                // ReSharper disable once AccessToModifiedClosure
                if (fail)
                {
                    throw new InvalidOperationException("broker away");
                }
            });

            var act = consumption.Start;

            act.Should().Throw<InvalidOperationException>();
            consumption.Consuming.Should().BeFalse();

            fail = false;
            consumption.Reconcile();

            try
            {
                consumption.Consuming.Should().BeTrue();
                errors.Should().BeEmpty();
            }
            finally
            {
                consumption.Stop();
            }
        }

        [Fact]
        public void AFailureToCancelIsReportedAndRetriedOnTheNextReconcile()
        {
            var fail = true;
            var consumption = Create(cancel: () =>
            {
                // ReSharper disable once AccessToModifiedClosure
                if (fail)
                {
                    throw new InvalidOperationException("channel closed");
                }
            });

            consumption.Start();

            try
            {
                PlatformHoldGate.Set(true);
                consumption.Reconcile();

                errors.Should().NotBeEmpty();
                consumption.Consuming.Should().BeTrue();

                fail = false;
                consumption.Reconcile();

                consumption.Consuming.Should().BeFalse();
            }
            finally
            {
                consumption.Stop();
            }
        }

        [Fact]
        public void AFailureToCancelOnStopIsReportedAndNeverThrown()
        {
            var consumption = Create(cancel: () => throw new InvalidOperationException("channel closed"));

            consumption.Start();

            var act = consumption.Stop;

            act.Should().NotThrow();
            errors.Should().ContainSingle();
        }

        private static bool Alternates(IReadOnlyList<string> sequence)
        {
            return !sequence.Where((value, i) => value != (i % 2 == 0 ? "consume" : "cancel")).Any();
        }
    }
}