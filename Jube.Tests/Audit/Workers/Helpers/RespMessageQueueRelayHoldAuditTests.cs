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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Engine.Helpers;
using Jube.RespMessageQueue.Models;
using Jube.Test.Engine.Queues;
using Jube.Test.Infrastructure;
using Jube.Test.RespMessageQueue.Models;
using Xunit;

namespace Jube.Test.Audit.Workers.Helpers
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class RespMessageQueueRelayHoldAuditTests : IDisposable
    {
        public RespMessageQueueRelayHoldAuditTests()
        {
            PlatformHoldGate.Reset();
        }

        public void Dispose()
        {
            PlatformHoldGate.Reset();
        }

        [RespFact]
        public async Task AHoldLandingMidStreamStopsNewWorkAndALaterReleaseDrainsEverythingOnceInOrderAsync()
        {
            var owner = QueueProbe.NewOwner();
            var queue = TestRespMessageQueues.Queue<TestQueueMessage>(RespMessageQueueName.Process, owner);

            for (var i = 0; i < 10; i++)
            {
                await queue.EnqueueAsync(owner, new TestQueueMessage(i, "hold"), CancellationToken.None);
            }

            var processed = new ConcurrentQueue<int>();
            const string name = "WorkersRelayHoldAudit";
            using var stopping = new CancellationTokenSource();
            var relay = RespMessageQueueRelay.RunAsync(queue, 1, (batch, _) =>
                {
                    foreach (var item in batch.Items)
                    {
                        processed.Enqueue(item.Number);
                    }

                    return Task.CompletedTask;
                }, (_, _) => Task.CompletedTask, name, TestLog.NoOp,
                stopping.Token, initialBackoff: TimeSpan.FromMilliseconds(20),
                maximumBackoff: TimeSpan.FromMilliseconds(20));

            try
            {
                await QueueProbe.UntilAsync(() => Task.FromResult(processed.Count >= 3));
                PlatformHoldGate.Set(true);
                await QueueProbe.UntilAsync(() => Task.FromResult(PlatformHoldGate.ParkedUnder(name) > 0));
                var processedAtHold = processed.Count;
                for (var i = 10; i < 15; i++)
                {
                    await queue.EnqueueAsync(owner, new TestQueueMessage(i, "hold"), CancellationToken.None);
                }

                processed.Count.Should().Be(processedAtHold);
                (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(15 - processedAtHold);

                PlatformHoldGate.Set(false);
                await QueueProbe.UntilAsync(async () =>
                    processed.Count >= 15 && await QueueProbe.SettledAsync(queue, owner));
            }
            finally
            {
                PlatformHoldGate.Set(false);
                await stopping.CancelAsync();
                // ReSharper disable once MethodSupportsCancellation
                await relay.WaitAsync(TimeSpan.FromSeconds(60));
            }

            processed.ToArray().Should().Equal(Enumerable.Range(0, 15));
        }
    }
}