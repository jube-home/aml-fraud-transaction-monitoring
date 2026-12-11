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
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Exceptions;
using Jube.RespMessageQueue.Models;
using Jube.ResilientRespConnection;
using Jube.Test.Infrastructure;
using Jube.Test.RespMessageQueue.Models;
using MessagePack;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.RespMessageQueue
{
    [Trait("Category", "Unit")]
    [Collection("RespMessageQueue")]
    public sealed class RespMessageQueueTests
    {
        private static readonly TimeSpan patience = TimeSpan.FromSeconds(30);

        private static RespMessageQueue<TestQueueMessage> Queue(TestRespMessageQueueHost host,
            params RespMessageQueueOwner[] owners)
        {
            return new RespMessageQueue<TestQueueMessage>(RespMessageQueueName.Archive, host.Connection, () => owners);
        }

        private static async Task FillAsync(RespMessageQueue<TestQueueMessage> queue, RespMessageQueueOwner owner,
            int count)
        {
            for (var i = 0; i < count; i++)
            {
                await queue.EnqueueAsync(owner, new TestQueueMessage(i, $"message {i}"), CancellationToken.None);
            }
        }

        private static string ListKey(RespMessageQueueOwner owner)
        {
            return $"Mq:{{{owner.TenantRegistryId}:{owner.EntityAnalysisModelGuid:N}}}:Archive";
        }

        private static async Task<string[]> IdsAsync(IDatabase database, string key)
        {
            return [.. (await database.ListRangeAsync(key)).Select(s => s.ToString())];
        }

        [Fact]
        public void TheKeysCarryOneHashTagPerQueueAndAnOwnerWithoutAModelIsTaggedByTenant()
        {
            var modelGuid = Guid.NewGuid();

            RespMessageQueueKeys.List(new RespMessageQueueOwner(7, modelGuid), RespMessageQueueName.Archive)
                .Should().Be($"Mq:{{7:{modelGuid:N}}}:Archive");
            RespMessageQueueKeys.List(new RespMessageQueueOwner(7, null), RespMessageQueueName.Tag)
                .Should().Be("Mq:{7}:Tag");
        }

        [RespFact]
        public async Task AnEnqueueLeavesOneIdInTheListAndAStringBodyBesideItAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);

            await FillAsync(queue, owner, 1);

            var ids = await IdsAsync(host.Database, ListKey(owner));
            ids.Should().ContainSingle();
            var bodyKey = $"{ListKey(owner)}:Body:{ids[0]}";
            (await host.Database.KeyTypeAsync(bodyKey)).Should().Be(RedisType.String);
            (await host.Database.KeyTypeAsync(ListKey(owner))).Should().Be(RedisType.List);
        }

        [RespFact]
        public async Task ItemsComeBackEqualAndInOrderAndTheCountFollowsAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);

            await FillAsync(queue, owner, 25);
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(25);

            var first = await queue.TryDequeueAsync(owner, 10, CancellationToken.None);
            var rest = await queue.TryDequeueAsync(owner, 100, CancellationToken.None);

            first.Items.Should().Equal(Enumerable.Range(0, 10).Select(i => new TestQueueMessage(i, $"message {i}")));
            rest.Items.Select(s => s.Number).Should().Equal(Enumerable.Range(10, 15));
            first.Owner.Should().Be(owner);
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(0);

            await queue.AckAsync(first, CancellationToken.None);
            await queue.AckAsync(rest, CancellationToken.None);
        }

        [RespFact]
        public async Task ADequeuedBatchIsHeldInItsProcessingListUntilTheAckRemovesEverythingAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);
            await FillAsync(queue, owner, 3);
            var queued = await IdsAsync(host.Database, ListKey(owner));

            var batch = await queue.TryDequeueAsync(owner, 10, CancellationToken.None);

            batch.ProcessingKey.Should().StartWith($"{ListKey(owner)}:Processing:{host.Connection.ConsumerId:N}:");
            (await IdsAsync(host.Database, batch.ProcessingKey)).Should().Equal(queued);
            (await host.Database.ListLengthAsync(ListKey(owner))).Should().Be(0);
            (await host.Database.SetContainsAsync("Mq:Processing", batch.ProcessingKey)).Should().BeTrue();
            (await host.Database.KeyExistsAsync($"Mq:Consumer:{host.Connection.ConsumerId:N}")).Should().BeTrue();

            await queue.AckAsync(batch, CancellationToken.None);

            (await host.Database.KeyExistsAsync(batch.ProcessingKey)).Should().BeFalse();
            (await host.Database.SetContainsAsync("Mq:Processing", batch.ProcessingKey)).Should().BeFalse();

            foreach (var id in queued)
            {
                (await host.Database.KeyExistsAsync($"{ListKey(owner)}:Body:{id}")).Should().BeFalse();
            }
        }

        [RespFact]
        public async Task ANackWithRequeuePutsTheBatchBackAtTheHeadInOrderAndKeepsTheBodiesAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);
            await FillAsync(queue, owner, 8);
            var queued = await IdsAsync(host.Database, ListKey(owner));

            var batch = await queue.TryDequeueAsync(owner, 5, CancellationToken.None);
            await queue.NackAsync(batch, true, CancellationToken.None);

            (await IdsAsync(host.Database, ListKey(owner))).Should().Equal(queued);
            (await host.Database.KeyExistsAsync(batch.ProcessingKey)).Should().BeFalse();
            (await host.Database.SetContainsAsync("Mq:Processing", batch.ProcessingKey)).Should().BeFalse();

            var again = await queue.TryDequeueAsync(owner, 100, CancellationToken.None);
            again.Items.Select(s => s.Number).Should().Equal(Enumerable.Range(0, 8));
            await queue.AckAsync(again, CancellationToken.None);
        }

        [RespFact]
        public async Task ANackWithoutRequeueRemovesTheBatchAndItsBodiesAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);
            await FillAsync(queue, owner, 3);

            var batch = await queue.TryDequeueAsync(owner, 2, CancellationToken.None);
            await queue.NackAsync(batch, false, CancellationToken.None);

            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(1);
            (await host.Database.KeyExistsAsync(batch.ProcessingKey)).Should().BeFalse();

            foreach (var id in batch.Ids)
            {
                (await host.Database.KeyExistsAsync($"{ListKey(owner)}:Body:{id}")).Should().BeFalse();
            }
        }

        [RespFact]
        public async Task TryDequeueOnAnEmptyQueueReturnsAnEmptyBatchAndLeavesNothingAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);

            var batch = await queue.TryDequeueAsync(owner, 5, CancellationToken.None);

            batch.IsEmpty.Should().BeTrue();
            batch.Items.Should().BeEmpty();
            (await host.Database.KeyExistsAsync(batch.ProcessingKey)).Should().BeFalse();
            (await host.Database.SetContainsAsync("Mq:Processing", batch.ProcessingKey)).Should().BeFalse();
        }

        [RespFact]
        public async Task AnIdWithoutABodyIsLeftOutLoggedAndStillAcknowledgedAsync()
        {
            var log = new TestLog();
            await using var host = TestRespMessageQueueHost.Create(log);
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);
            await FillAsync(queue, owner, 3);
            var ids = await IdsAsync(host.Database, ListKey(owner));
            await host.Database.KeyDeleteAsync($"{ListKey(owner)}:Body:{ids[1]}");

            var batch = await queue.TryDequeueAsync(owner, 10, CancellationToken.None);

            batch.Items.Select(s => s.Number).Should().Equal(0, 2);
            batch.Ids.Should().Equal(ids);
            batch.Bodies.Should().HaveCount(2);
            log.Entries.Should().ContainSingle(e => e.Level == "ERROR" && e.Message.Contains(ids[1]));

            await queue.AckAsync(batch, CancellationToken.None);
            (await host.Database.KeyExistsAsync(batch.ProcessingKey)).Should().BeFalse();
        }

        [RespFact]
        public async Task ABodyThatCannotBeReadArrivesInUnreadableAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);
            await FillAsync(queue, owner, 2);
            var ids = await IdsAsync(host.Database, ListKey(owner));
            byte[] garbage = [0xc1, 0xc1, 0xc1];
            await host.Database.StringSetAsync($"{ListKey(owner)}:Body:{ids[0]}", garbage);

            var batch = await queue.TryDequeueAsync(owner, 10, CancellationToken.None);

            batch.Items.Select(s => s.Number).Should().Equal(1);
            batch.Unreadable.Should().ContainSingle().Which.Should().Equal(garbage);
            await queue.AckAsync(batch, CancellationToken.None);
        }

        [RespFact]
        public async Task DequeueReturnsWhatIsEnqueuedWhileItWaitsAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);

            var waiting = queue.DequeueAsync(10, CancellationToken.None);
            await Task.Delay(300);
            waiting.IsCompleted.Should().BeFalse();

            await FillAsync(queue, owner, 1);

            var batch = await waiting.WaitAsync(patience);
            batch.Items.Should().ContainSingle();
            batch.Owner.Should().Be(owner);
            await queue.AckAsync(batch, CancellationToken.None);
        }

        [RespFact]
        public async Task DequeueEndsWhenItsTokenIsCancelledAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var queue = Queue(host, TestRespMessageQueueHost.NewOwner());
            using var stopping = new CancellationTokenSource();

            var waiting = queue.DequeueAsync(10, stopping.Token);
            await stopping.CancelAsync();

            var act = async () => await waiting.WaitAsync(patience, CancellationToken.None);
            await act.Should().ThrowAsync<OperationCanceledException>();
        }

        [RespFact]
        public async Task ABusyOwnerDoesNotStarveAQuietOneAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var busy = TestRespMessageQueueHost.NewOwner();
            var quiet = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, busy, quiet);
            await FillAsync(queue, busy, 20);
            await FillAsync(queue, quiet, 1);

            var first = await queue.DequeueAsync(1, CancellationToken.None).WaitAsync(patience);
            var second = await queue.DequeueAsync(1, CancellationToken.None).WaitAsync(patience);

            new[] { first.Owner, second.Owner }.Should().BeEquivalentTo([busy, quiet]);
            await queue.AckAsync(first, CancellationToken.None);
            await queue.AckAsync(second, CancellationToken.None);
        }

        [RespFact]
        public async Task AnOwnerAddedWhileDequeueWaitsIsSeenOnTheNextLookAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owners = new List<RespMessageQueueOwner>();
            var queue = new RespMessageQueue<TestQueueMessage>(RespMessageQueueName.Archive, host.Connection,
                () => [.. owners]);
            var late = TestRespMessageQueueHost.NewOwner();
            await FillAsync(queue, late, 1);

            var waiting = queue.DequeueAsync(1, CancellationToken.None);
            await Task.Delay(300);
            waiting.IsCompleted.Should().BeFalse();

            owners.Add(late);

            var batch = await waiting.WaitAsync(patience);
            batch.Owner.Should().Be(late);
            await queue.AckAsync(batch, CancellationToken.None);
        }

        [RespFact]
        public async Task ConsumersRunningTogetherNeverReceiveTheSameItemAsync()
        {
            await using var first = TestRespMessageQueueHost.Create();
            await using var second = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var seeder = Queue(first, owner);
            await FillAsync(seeder, owner, 600);
            var received = new ConcurrentBag<int>();

            await Task.WhenAll(DrainAsync(Queue(first, owner)), DrainAsync(Queue(first, owner)),
                DrainAsync(Queue(second, owner)), DrainAsync(Queue(second, owner))).WaitAsync(patience);

            received.Order().Should().Equal(Enumerable.Range(0, 600));
            return;

            async Task DrainAsync(RespMessageQueue<TestQueueMessage> queue)
            {
                while (true)
                {
                    var batch = await queue.TryDequeueAsync(owner, 7, CancellationToken.None);

                    if (batch.IsEmpty)
                    {
                        return;
                    }

                    foreach (var item in batch.Items)
                    {
                        received.Add(item.Number);
                    }

                    await queue.AckAsync(batch, CancellationToken.None);
                }
            }
        }

        [RespFact]
        public async Task TheMaximumLengthRefusesBeforePushingAsync()
        {
            await using var host = TestRespMessageQueueHost.Create(maximumLength: 3);
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);
            await FillAsync(queue, owner, 3);

            var act = async () => await queue.EnqueueAsync(owner, new TestQueueMessage(3, "over"),
                CancellationToken.None);
            var freshQueue = Queue(host, owner);
            var fresh = async () => await freshQueue
                .EnqueueAsync(owner, new TestQueueMessage(3, "over"), CancellationToken.None);

            await act.Should().ThrowAsync<RespMessageQueueFullException>();
            await fresh.Should().ThrowAsync<RespMessageQueueFullException>();
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(3);

            var batch = await queue.TryDequeueAsync(owner, 1, CancellationToken.None);
            await queue.AckAsync(batch, CancellationToken.None);
            await queue.EnqueueAsync(owner, new TestQueueMessage(3, "fits"), CancellationToken.None);
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(3);
        }

        [Fact]
        public async Task AnUnreachableServerFailsTheEnqueueAsync()
        {
            await using var multiplexer = await ConnectionMultiplexer.ConnectAsync(
                "127.0.0.1:59999,abortConnect=false,connectTimeout=200,connectRetry=0,syncTimeout=500,asyncTimeout=500");
            using var connection = new RespMessageQueueConnection(new RespConnectionHolder(multiplexer),
                new RespMessageQueueOptions { SerializerOptions = MessagePackSerializerOptions.Standard },
                TestLog.NoOp);
            var queue = new RespMessageQueue<TestQueueMessage>(RespMessageQueueName.Archive, connection, () => []);

            var act = async () => await queue
                .EnqueueAsync(TestRespMessageQueueHost.NewOwner(), new TestQueueMessage(1, "lost"),
                    CancellationToken.None)
                .WaitAsync(patience);

            await act.Should().ThrowAsync<RespMessageQueueException>();
        }

        [RespFact]
        public async Task ABatchWhoseReadFailsAfterTheMoveIsReturnedBySweepingAsync()
        {
            await using var host = TestRespMessageQueueHost.Create(new TestLog(throwsOnError: true));
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = Queue(host, owner);
            await FillAsync(queue, owner, 3);
            var queued = await IdsAsync(host.Database, ListKey(owner));
            await host.Database.KeyDeleteAsync($"{ListKey(owner)}:Body:{queued[0]}");

            var act = async () => await queue.TryDequeueAsync(owner, 10, CancellationToken.None);
            await act.Should().ThrowAsync<InvalidOperationException>();
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(0);

            await host.Connection.SweepAsync();

            (await IdsAsync(host.Database, ListKey(owner))).Should().Equal(queued);
        }

        [RespFact]
        public async Task ABatchOfAnAbandonedConnectionReturnsToTheHeadOnceItsHeartbeatExpiresAsync()
        {
            var owner = TestRespMessageQueueHost.NewOwner();
            var dead = TestRespMessageQueueHost.Create(heartbeatInterval: TimeSpan.FromMilliseconds(100),
                heartbeatExpiry: TimeSpan.FromSeconds(1));
            var deadQueue = Queue(dead, owner);
            await FillAsync(deadQueue, owner, 6);
            var held = await deadQueue.TryDequeueAsync(owner, 4, CancellationToken.None);
            var ordered = await dead.Database.ListRangeAsync(ListKey(owner));
            var expected = held.Ids.Concat(ordered.Select(s => s.ToString())).ToArray();
            await dead.AbandonAsync();

            await using var live = TestRespMessageQueueHost.Create(
                heartbeatInterval: TimeSpan.FromMilliseconds(100), heartbeatExpiry: TimeSpan.FromSeconds(1),
                sweepInterval: TimeSpan.FromMilliseconds(100));

            await UntilAsync(async () => await live.Database.ListLengthAsync(ListKey(owner)) == 6);

            (await IdsAsync(live.Database, ListKey(owner))).Should().Equal(expected);
            (await live.Database.SetContainsAsync("Mq:Processing", held.ProcessingKey)).Should().BeFalse();
            dead.Connection.Dispose();
        }

        [RespFact]
        public async Task ALiveConnectionsBatchIsNeverTakenAsync()
        {
            var owner = TestRespMessageQueueHost.NewOwner();
            await using var holder = TestRespMessageQueueHost.Create(
                heartbeatInterval: TimeSpan.FromMilliseconds(100), heartbeatExpiry: TimeSpan.FromSeconds(2));
            await using var sweeper = TestRespMessageQueueHost.Create(
                heartbeatInterval: TimeSpan.FromMilliseconds(100), heartbeatExpiry: TimeSpan.FromSeconds(2),
                sweepInterval: TimeSpan.FromMilliseconds(100));
            var queue = Queue(holder, owner);
            await FillAsync(queue, owner, 3);
            var held = await queue.TryDequeueAsync(owner, 3, CancellationToken.None);

            await Task.Delay(TimeSpan.FromSeconds(5));
            await sweeper.Connection.SweepAsync();

            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(0);
            (await holder.Database.ListLengthAsync(held.ProcessingKey)).Should().Be(3);
            await queue.AckAsync(held, CancellationToken.None);
        }

        [RespFact]
        public async Task TwoSweepersTogetherReturnEachItemOnceAndInOrderAsync()
        {
            var owner = TestRespMessageQueueHost.NewOwner();
            var dead = TestRespMessageQueueHost.Create(heartbeatInterval: TimeSpan.FromMilliseconds(100),
                heartbeatExpiry: TimeSpan.FromSeconds(1));
            var deadQueue = Queue(dead, owner);
            await FillAsync(deadQueue, owner, 500);
            var expected = await IdsAsync(dead.Database, ListKey(owner));
            await deadQueue.TryDequeueAsync(owner, 500, CancellationToken.None);
            await dead.AbandonAsync();

            await using var first = TestRespMessageQueueHost.Create();
            await using var second = TestRespMessageQueueHost.Create();
            await UntilAsync(async () =>
                !await first.Database.KeyExistsAsync($"Mq:Consumer:{dead.Connection.ConsumerId:N}"));

            await Task.WhenAll(first.Connection.SweepAsync(), second.Connection.SweepAsync()).WaitAsync(patience);

            (await IdsAsync(first.Database, ListKey(owner))).Should().Equal(expected);
            dead.Connection.Dispose();
        }

        [RespFact]
        public async Task ASuspendedSweepLeavesTheBatchWhereItIsUntilItResumesAsync()
        {
            var owner = TestRespMessageQueueHost.NewOwner();
            var dead = TestRespMessageQueueHost.Create(heartbeatInterval: TimeSpan.FromMilliseconds(100),
                heartbeatExpiry: TimeSpan.FromSeconds(1));
            var deadQueue = Queue(dead, owner);
            await FillAsync(deadQueue, owner, 2);
            var held = await deadQueue.TryDequeueAsync(owner, 2, CancellationToken.None);
            await dead.AbandonAsync();
            var suspended = new StrongBox<bool>(true);

            await using var live = TestRespMessageQueueHost.Create(
                heartbeatInterval: TimeSpan.FromMilliseconds(100), sweepInterval: TimeSpan.FromMilliseconds(100),
                sweepSuspended: () => Volatile.Read(ref suspended.Value));

            await Task.Delay(TimeSpan.FromSeconds(3));
            (await live.Database.ListLengthAsync(held.ProcessingKey)).Should().Be(2);

            Volatile.Write(ref suspended.Value, false);

            await UntilAsync(async () => await live.Database.ListLengthAsync(ListKey(owner)) == 2);
            dead.Connection.Dispose();
        }

        [RespFact]
        public async Task DisposingAConnectionRemovesItsHeartbeatKeyAsync()
        {
            await using var observer = TestRespMessageQueueHost.Create();
            var host = TestRespMessageQueueHost.Create();
            var key = $"Mq:Consumer:{host.Connection.ConsumerId:N}";
            await UntilAsync(async () => await observer.Database.KeyExistsAsync(key));

            await host.DisposeAsync();

            (await observer.Database.KeyExistsAsync(key)).Should().BeFalse();
        }

        private static async Task UntilAsync(Func<Task<bool>> condition)
        {
            var deadline = DateTime.UtcNow + patience;

            while (!await condition())
            {
                DateTime.UtcNow.Should().BeBefore(deadline, "the condition should have become true");
                await Task.Delay(50);
            }
        }
    }
}
