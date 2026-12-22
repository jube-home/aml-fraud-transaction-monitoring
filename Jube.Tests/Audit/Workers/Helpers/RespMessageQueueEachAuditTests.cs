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
using Jube.Data.Poco;
using Jube.Engine.BackgroundTasks.TaskStarters.Models;
using Jube.Engine.Helpers;
using Jube.Engine.Helpers.Exceptions;
using Jube.Engine.Helpers.Models;
using Jube.Engine.Helpers.RespMessageQueueSerialization;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.Engine.Queues;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using MessagePack;
using Xunit;

namespace Jube.Test.Audit.Workers.Helpers
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RespMessageQueueEachAuditTests(DatabaseFixture fx)
    {
        private static TagMessage Item(int number) => new()
        {
            EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(), Tag = [number.ToString()], UserName = "ZzTestUser"
        };

        private static async Task EnqueueAsync(RespMessageQueue<TagMessage> queue, RespMessageQueueOwner owner,
            params int[] numbers)
        {
            foreach (var number in numbers)
            {
                await queue.EnqueueAsync(owner, Item(number), CancellationToken.None);
            }
        }

        private async Task<List<RespMessageQueueDeadLetter>> DeadLettersAsync(RespMessageQueueOwner owner)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.GetTable<RespMessageQueueDeadLetter>()
                .Where(d => d.TenantRegistryId == owner.TenantRegistryId).ToListAsync();
        }

        private Func<RespMessageQueueBatch<TagMessage>, CancellationToken, Task> Each(
            Func<TagMessage, CancellationToken, Task> work) =>
            (batch, token) => RespMessageQueueEach.ProcessAsync(RespMessageQueueName.Tag, batch,
                QueueProbe.DeadLetters(fx.ConnectionString), work,
                message => message.EntityAnalysisModelInstanceEntryGuid,
                token);

        [RespFact]
        public async Task ATransientFailureMidBatchReturnsTheWholeBatchInOrderAndRedeliversItemsBeforeTheFailureAsync()
        {
            var owner = QueueProbe.NewOwner(true);
            var queue = TestRespMessageQueues.Queue<TagMessage>(RespMessageQueueName.Tag, owner);
            await EnqueueAsync(queue, owner, 1, 2, 3, 4, 5);
            var seen = new List<int>();
            var failed = false;

            await QueueProbe.RunUntilAsync(queue, 5, Each((message, _) =>
            {
                var number = int.Parse(message.Tag[0]);
                seen.Add(number);

                if (number != 3 || failed)
                {
                    return Task.CompletedTask;
                }

                failed = true;

                throw new InvalidOperationException("transient");
            }), async () => seen.Count >= 8 && await QueueProbe.SettledAsync(queue, owner));

            seen.Should().Equal(1, 2, 3, 1, 2, 3, 4, 5);
            (await DeadLettersAsync(owner)).Should().BeEmpty();
        }

        [RespFact]
        public async Task APermanentItemIsDeadLetteredWithItsOwnBodyAndTheRestOfTheBatchIsProcessedOnceAsync()
        {
            var owner = QueueProbe.NewOwner(true);
            var queue = TestRespMessageQueues.Queue<TagMessage>(RespMessageQueueName.Tag, owner);
            await EnqueueAsync(queue, owner, 1, 2, 3, 4);
            var seen = new List<int>();
            var rejectedEntry = Guid.Empty;

            await QueueProbe.RunUntilAsync(queue, 10, Each((message, _) =>
            {
                var number = int.Parse(message.Tag[0]);
                seen.Add(number);

                if (number != 2)
                {
                    return Task.CompletedTask;
                }

                rejectedEntry = message.EntityAnalysisModelInstanceEntryGuid;

                throw new RespMessageQueuePermanentException(RespMessageQueueDeadLetterReason.DataRejected, "bad");
            }), async () => seen.Count >= 4 && await QueueProbe.SettledAsync(queue, owner));

            seen.Should().Equal(1, 2, 3, 4);
            var deadLetter = (await DeadLettersAsync(owner)).Should().ContainSingle().Subject;
            deadLetter.ReasonId.Should().Be((short)RespMessageQueueDeadLetterReason.DataRejected);
            deadLetter.QueueId.Should().Be((short)RespMessageQueueName.Tag);
            deadLetter.EntityAnalysisModelInstanceEntryGuid.Should().Be(rejectedEntry);
            deadLetter.Error.Should().Be("bad");
            var body = MessagePackSerializer.Deserialize<TagMessage>(deadLetter.Body,
                RespMessageQueueResolver.Options(true));
            body.Tag.Should().Equal("2");
        }

        [RespFact]
        public async Task AnUnreadableBodyBetweenTwoGoodOnesDoesNotMisalignTheBodyOfALaterDeadLetterAsync()
        {
            var owner = QueueProbe.NewOwner(true);
            var queue = TestRespMessageQueues.Queue<TagMessage>(RespMessageQueueName.Tag, owner);
            await EnqueueAsync(queue, owner, 1, 2, 3);
            var listKey = RespMessageQueueKeys.List(owner, RespMessageQueueName.Tag);
            var secondId = (await TestRespMessageQueues.Database.ListGetByIndexAsync(listKey, 1)).ToString();
            byte[] garbage = [0xff, 0xff];
            await TestRespMessageQueues.Database.StringSetAsync(RespMessageQueueKeys.Body(listKey, secondId), garbage);
            var seen = new List<int>();

            await QueueProbe.RunUntilAsync(queue, 10, Each((message, _) =>
            {
                var number = int.Parse(message.Tag[0]);
                seen.Add(number);

                return number == 3
                    ? throw new RespMessageQueuePermanentException(RespMessageQueueDeadLetterReason.DataRejected,
                        "bad three")
                    : Task.CompletedTask;
            }), async () => (await DeadLettersAsync(owner)).Count >= 2 && await QueueProbe.SettledAsync(queue, owner));

            seen.Should().Equal(1, 3);
            var rows = await DeadLettersAsync(owner);
            rows.Should().HaveCount(2);
            var unreadable = rows.Single(r => r.ReasonId == (short)RespMessageQueueDeadLetterReason.Undeserialisable);
            unreadable.Body.Should().Equal(garbage);
            unreadable.EntityAnalysisModelInstanceEntryGuid.Should().BeNull();
            var rejected = rows.Single(r => r.ReasonId == (short)RespMessageQueueDeadLetterReason.DataRejected);
            MessagePackSerializer.Deserialize<TagMessage>(rejected.Body, RespMessageQueueResolver.Options(true)).Tag
                .Should().Equal("3");
        }
    }
}