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
using Jube.Engine.Helpers;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using Jube.Test.RespMessageQueue.Models;
using Xunit;

namespace Jube.Test.Engine.Helpers
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class RespMessageQueueRelayTests : IDisposable
    {
        private static readonly TimeSpan patience = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan shortBackoff = TimeSpan.FromMilliseconds(20);

        public RespMessageQueueRelayTests()
        {
            PlatformHoldGate.Reset();
        }

        public void Dispose()
        {
            PlatformHoldGate.Reset();
        }

        private static RespMessageQueue<TestQueueMessage> Queue(TestRespMessageQueueHost host,
            RespMessageQueueOwner owner)
        {
            return new RespMessageQueue<TestQueueMessage>(RespMessageQueueName.Archive, host.Connection,
                () => [owner]);
        }

        private static async Task FillAsync(RespMessageQueue<TestQueueMessage> queue, RespMessageQueueOwner owner,
            int count)
        {
            for (var i = 0; i < count; i++)
            {
                await queue.EnqueueAsync(owner, new TestQueueMessage(i, "relay"), CancellationToken.None);
            }
        }

        private static Task RelayAsync(RespMessageQueue<TestQueueMessage> queue, string name,
            Func<RespMessageQueueBatch<TestQueueMessage>, CancellationToken, Task> work, CancellationToken stopping,
            Func<IReadOnlyList<byte[]>, CancellationToken, Task>? deadLetter = null, TimeSpan? drainBudget = null)
        {
            return RespMessageQueueRelay.RunAsync(queue, 2, work, deadLetter ?? ((_, _) => Task.CompletedTask), name,
                TestLog.NoOp, stopping, drainBudget, shortBackoff, shortBackoff);
        }

        private static async Task<bool> NothingLeftAsync(TestRespMessageQueueHost host,
            RespMessageQueue<TestQueueMessage> queue, RespMessageQueueOwner owner)
        {
            var processing = await host.Database.SetMembersAsync("Mq:Processing");
            var marker = $"{{{owner.TenantRegistryId}:";

            return await queue.CountAsync(owner, CancellationToken.None) == 0
                   && !processing.Any(a => a.ToString().Contains(marker));
        }

        private static async Task UntilAsync(Func<Task<bool>> condition)
        {
            var deadline = DateTime.UtcNow + patience;

            while (!await condition())
            {
                DateTime.UtcNow.Should().BeBefore(deadline, "the condition should have become true");
                await Task.Delay(20, CancellationToken.None);
            }
        }

        [RespFact]
        public async Task EveryItemIsDeliveredOnceAndAcknowledgedAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);
            await FillAsync(queue, owner, 7);
            var seen = new ConcurrentQueue<int>();
            using var stopping = new CancellationTokenSource();

            var relay = RelayAsync(queue, "ProbeDelivery", (batch, _) =>
            {
                foreach (var item in batch.Items)
                {
                    seen.Enqueue(item.Number);
                }

                return Task.CompletedTask;
            }, stopping.Token);

            await UntilAsync(async () => seen.Count >= 7 && await NothingLeftAsync(host, queue, owner));
            await stopping.CancelAsync();
            await relay.WaitAsync(patience, CancellationToken.None);

            seen.Should().Equal(Enumerable.Range(0, 7));
        }

        [RespFact]
        public async Task AFailingOwnerBacksOffWithoutDelayingTheOtherOwnersOfTheQueueAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var failing = TestRespMessageQueueHost.NewOwner();
            var healthy = TestRespMessageQueueHost.NewOwner();
            var queue = new RespMessageQueue<TestQueueMessage>(RespMessageQueueName.Archive, host.Connection,
                () => [failing, healthy]);
            await FillAsync(queue, failing, 1);
            await FillAsync(queue, healthy, 1);
            var attempts = 0;
            var delivered = new ConcurrentQueue<int>();
            using var stopping = new CancellationTokenSource();

            var relay = RespMessageQueueRelay.RunAsync(queue, 1, (batch, _) =>
                {
                    if (batch.Owner == failing)
                    {
                        // ReSharper disable once AccessToModifiedClosure
                        Interlocked.Increment(ref attempts);

                        throw new TimeoutException("the destination is down");
                    }

                    foreach (var item in batch.Items)
                    {
                        delivered.Enqueue(item.Number);
                    }

                    return Task.CompletedTask;
                }, (_, _) => Task.CompletedTask, "ProbeOwnerBackoff", TestLog.NoOp,
                stopping.Token, initialBackoff: TimeSpan.FromSeconds(30), maximumBackoff: TimeSpan.FromSeconds(30));

            await UntilAsync(() => Task.FromResult(Volatile.Read(ref attempts) >= 1));
            await FillAsync(queue, healthy, 3);

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            await UntilAsync(() => Task.FromResult(delivered.Count >= 4));
            stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(10));
            Volatile.Read(ref attempts).Should().Be(1);

            await stopping.CancelAsync();
            await relay.WaitAsync(patience, CancellationToken.None);
        }

        [RespFact]
        public async Task WorkThatFailsAndThenSucceedsLosesNothingAndKeepsTheOrderAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);
            await FillAsync(queue, owner, 5);
            var done = new ConcurrentQueue<int>();
            var failures = 0;
            using var stopping = new CancellationTokenSource();

            var relay = RelayAsync(queue, "ProbeRetry", (batch, _) =>
            {
                if (Interlocked.Increment(ref failures) <= 3)
                {
                    throw new TimeoutException("the endpoint is down");
                }

                foreach (var item in batch.Items)
                {
                    done.Enqueue(item.Number);
                }

                return Task.CompletedTask;
            }, stopping.Token);

            await UntilAsync(async () => done.Count >= 5 && await NothingLeftAsync(host, queue, owner));
            await stopping.CancelAsync();
            await relay.WaitAsync(patience, CancellationToken.None);

            done.Should().Equal(Enumerable.Range(0, 5));
        }

        [RespFact]
        public async Task AStopLetsTheBatchInHandFinishAndAcknowledgesItAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);
            await FillAsync(queue, owner, 4);
            var started = new TaskCompletionSource();
            var release = new TaskCompletionSource();
            using var stopping = new CancellationTokenSource();

            var relay = RelayAsync(queue, "ProbeStopFinish", async (_, _) =>
            {
                started.TrySetResult();
#pragma warning disable VSTHRD003
                await release.Task;
#pragma warning restore VSTHRD003
            }, stopping.Token);

            await started.Task.WaitAsync(patience, CancellationToken.None);
            await stopping.CancelAsync();
            release.SetResult();
            await relay.WaitAsync(patience, CancellationToken.None);

            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(2);
            var rest = await queue.TryDequeueAsync(owner, 10, CancellationToken.None);
            rest.Items.Select(s => s.Number).Should().Equal(2, 3);
            await queue.AckAsync(rest, CancellationToken.None);
        }

        [RespFact]
        public async Task AStopWhoseDrainTimeRunsOutReturnsTheBatchToTheHeadAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);
            await FillAsync(queue, owner, 4);
            var started = new TaskCompletionSource();
            using var stopping = new CancellationTokenSource();

            var relay = RelayAsync(queue, "ProbeStopCancel", async (_, token) =>
            {
                started.TrySetResult();
                await Task.Delay(Timeout.Infinite, token);
            }, stopping.Token, drainBudget: TimeSpan.FromMilliseconds(200));

            await started.Task.WaitAsync(patience, CancellationToken.None);
            await stopping.CancelAsync();
            await relay.WaitAsync(patience, CancellationToken.None);

            var all = await queue.TryDequeueAsync(owner, 10, CancellationToken.None);
            all.Items.Select(s => s.Number).Should().Equal(0, 1, 2, 3);
            await queue.AckAsync(all, CancellationToken.None);
        }

        [RespFact]
        public async Task AHoldEngagedWhileTheLoopIsIdleParksItBeforeItTakesAnythingAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);
            var worked = 0;
            using var stopping = new CancellationTokenSource();

            var relay = RelayAsync(queue, "ProbeRelayHold", (_, _) =>
            {
                Interlocked.Increment(ref worked);

                return Task.CompletedTask;
            }, stopping.Token);

            await Task.Delay(300, CancellationToken.None);
            PlatformHoldGate.Set(true);
            await UntilAsync(() => Task.FromResult(PlatformHoldGate.ParkedUnder("ProbeRelayHold") == 1));
            await FillAsync(queue, owner, 2);
            await Task.Delay(500, CancellationToken.None);

            worked.Should().Be(0);
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(2);

            PlatformHoldGate.Set(false);
            await UntilAsync(async () => worked > 0 && await NothingLeftAsync(host, queue, owner));
            await stopping.CancelAsync();
            await relay.WaitAsync(patience, CancellationToken.None);
        }

        [RespFact]
        public async Task UnreadableBodiesAreHandedOverBeforeTheBatchIsAcknowledgedAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);
            await FillAsync(queue, owner, 2);
            var listKey = $"Mq:{{{owner.TenantRegistryId}:{owner.EntityAnalysisModelGuid:N}}}:Archive";
            var id = (await host.Database.ListGetByIndexAsync(listKey, 0)).ToString();
            byte[] garbage = [0xc1, 0xc1];
            await host.Database.StringSetAsync($"{listKey}:Body:{id}", garbage);
            var handed = new ConcurrentQueue<byte[]>();
            var attempts = 0;
            using var stopping = new CancellationTokenSource();

            var relay = RelayAsync(queue, "ProbeUnreadable", (_, _) => Task.CompletedTask, stopping.Token,
                (bodies, _) =>
                {
                    if (Interlocked.Increment(ref attempts) == 1)
                    {
                        throw new TimeoutException("the dead letter store is down");
                    }

                    foreach (var body in bodies)
                    {
                        handed.Enqueue(body);
                    }

                    return Task.CompletedTask;
                });

            await UntilAsync(async () => !handed.IsEmpty && await NothingLeftAsync(host, queue, owner));
            await stopping.CancelAsync();
            await relay.WaitAsync(patience, CancellationToken.None);

            handed.Should().ContainSingle().Which.Should().Equal(garbage);
            attempts.Should().Be(2);
        }
    }
}