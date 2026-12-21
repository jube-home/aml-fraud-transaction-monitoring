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

using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.RespMessageQueue.Models;
using log4net;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Engine.Helpers;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.BackgroundJobs
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class PlatformHoldShutdownTests : IDisposable
    {
        public PlatformHoldShutdownTests()
        {
            PlatformHoldGate.Reset();
            PlatformHoldShutdown.Reset();
        }

        public void Dispose()
        {
            PlatformHoldGate.Reset();
            PlatformHoldShutdown.Reset();
        }

        [Fact]
        public void WhenNotHeldNothingIsSkippedAndNothingIsLogged()
        {
            var logged = new List<string>();

            PlatformHoldShutdown.SkipsStoreWork("Probe", logged.Add).Should().BeFalse();

            logged.Should().BeEmpty();
        }

        [Fact]
        public void WhenHeldTheDrainIsSkippedAndLoggedOncePerComponent()
        {
            var logged = new List<string>();

            PlatformHoldGate.Set(true);

            PlatformHoldShutdown.SkipsStoreWork("First", logged.Add).Should().BeTrue();
            PlatformHoldShutdown.SkipsStoreWork("First", logged.Add).Should().BeTrue();
            PlatformHoldShutdown.SkipsStoreWork("Second", logged.Add).Should().BeTrue();
            PlatformHoldShutdown.SkipsStoreWork("First", logged.Add).Should().BeTrue();

            logged.Should().HaveCount(2);
            logged[0].Should().Contain("First").And.Contain("platform is held");
            logged[1].Should().Contain("Second");
        }

        [Fact]
        public void AThrowingLogNeverPreventsTheSkip()
        {
            PlatformHoldGate.Set(true);

            PlatformHoldShutdown.SkipsStoreWork("Probe", _ => throw new InvalidOperationException("log down"))
                .Should().BeTrue();
        }

        private static Task RelayAsync(RespMessageQueue<TestQueueMessage> queue, string name, ILog log,
            Action dispatched, CancellationToken stopping)
        {
            return RespMessageQueueRelay.RunAsync(queue, 1, (_, _) =>
            {
                dispatched();

                return Task.CompletedTask;
            }, (_, _) => Task.CompletedTask, name, log, stopping);
        }

        private static async Task<RespMessageQueue<TestQueueMessage>> FilledAsync(TestRespMessageQueueHost host,
            RespMessageQueueOwner owner, int count)
        {
            var queue = new RespMessageQueue<TestQueueMessage>(RespMessageQueueName.Notification, host.Connection,
                () => [owner]);

            for (var i = 0; i < count; i++)
            {
                await queue.EnqueueAsync(owner, new TestQueueMessage(i, "hold"), CancellationToken.None);
            }

            return queue;
        }

        [RespFact]
        public async Task ARelayStoppedWhileHeldWithItemsQueuedDispatchesNothingAndLogsTheSkipAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = await FilledAsync(host, owner, 5);
            var dispatched = 0;
            var log = new TestLog();
            using var stopping = new CancellationTokenSource();

            PlatformHoldGate.Set(true);
            await stopping.CancelAsync();

            await RelayAsync(queue, "ProbeRelay", log, () => Interlocked.Increment(ref dispatched), stopping.Token)
                // ReSharper disable once MethodSupportsCancellation
                .WaitAsync(TimeSpan.FromSeconds(30));

            dispatched.Should().Be(0);
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(5);
            log.Entries.Should().ContainSingle(e => e.Message.Contains("ProbeRelay")
                                                    && e.Message.Contains("drain on stop was skipped"));
        }

        [RespFact]
        public async Task ARelayParkedAtTheGateEndsWhenItsTokenIsCancelledAndDispatchesNothingAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = await FilledAsync(host, owner, 3);
            var dispatched = 0;
            using var stopping = new CancellationTokenSource();

            PlatformHoldGate.Set(true);

            var relay = RelayAsync(queue, "ProbeRelayParked", TestLog.NoOp, () => Interlocked.Increment(ref dispatched),
                stopping.Token);

            var deadline = DateTime.UtcNow.AddSeconds(30);

            while (PlatformHoldGate.ParkedUnder("ProbeRelayParked") == 0 && DateTime.UtcNow < deadline)
            {
                await Task.Delay(10, CancellationToken.None);
            }

            PlatformHoldGate.ParkedUnder("ProbeRelayParked").Should().Be(1);

            await stopping.CancelAsync();

            // ReSharper disable once MethodSupportsCancellation
            await relay.WaitAsync(TimeSpan.FromSeconds(30));

            dispatched.Should().Be(0);
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(3);
            PlatformHoldGate.ParkedUnder("ProbeRelayParked").Should().Be(0);
        }

        [Fact]
        public async Task TheStoppingTokenEndsAWaitParkedUnderItAndStaysNoneUntilBoundAsync()
        {
            PlatformHoldShutdown.Stopping.CanBeCanceled.Should().BeFalse();

            using var source = new CancellationTokenSource();

            PlatformHoldShutdown.Bind(source.Token);
            PlatformHoldGate.Set(true);

            var wait = PlatformHoldGate.WaitWithinRunAsync("StoppingProbe", PlatformHoldShutdown.Stopping).AsTask();

            // ReSharper disable once MethodSupportsCancellation
            await Task.Delay(100);
            wait.IsCompleted.Should().BeFalse();

            await source.CancelAsync();

            // ReSharper disable once MethodSupportsCancellation
            var act = async () => await wait.WaitAsync(TimeSpan.FromSeconds(30));

            await act.Should().ThrowAsync<OperationCanceledException>();
        }
    }
}