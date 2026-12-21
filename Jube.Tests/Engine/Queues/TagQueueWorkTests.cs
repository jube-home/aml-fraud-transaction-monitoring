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
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.BackgroundTasks.TaskStarters.Models;
using Jube.Engine.BackgroundTasks.TaskStarters.QueueWork;
using Jube.Engine.Helpers.Models;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Engine.Queues
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class TagQueueWorkTests(DatabaseFixture fx)
    {
        private const string Unreachable = "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1;";

        private TagQueueWork Work(RespMessageQueue<TagMessage> queue, string connectionString,
            TimeSpan? deadLetterAfter = null, TagArchiveBacklog? backlog = null)
        {
            return new TagQueueWork(
                TestDynamicEnvironment.Create(
                    new Dictionary<string, string> { ["ConnectionString"] = connectionString }),
                queue, QueueProbe.DeadLetters(fx.ConnectionString),
                backlog ?? QueueProbe.DrainedArchive(), TestLog.NoOp, deadLetterAfter,
                TimeSpan.FromMilliseconds(50));
        }

        private static TagMessage NewTag(Guid entry, DateTime enqueued)
        {
            return new TagMessage
            {
                EntityAnalysisModelInstanceEntryGuid = entry, Tag = ["queued"], UserName = "queue-test",
                EnqueuedDate = enqueued
            };
        }

        private async Task<List<short>> ReasonsAsync(RespMessageQueueOwner owner)
        {
            await using var dbContext = fx.GetDbContext();

            return await QueueProbe.DeadLetterReasonsAsync(dbContext, owner.TenantRegistryId);
        }

        [RespFact]
        public async Task ATagWithNoArchiveRowDoesNotBlockTheTagsBehindItAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantRegistryId, modelId) = await TenantModelProbe.SeedAsync(dbContext);
            var owner = new RespMessageQueueOwner(tenantRegistryId, null);
            var missing = Guid.NewGuid();
            var present = Guid.NewGuid();
            var queue = TestRespMessageQueues.Queue<TagMessage>(RespMessageQueueName.Tag, owner);
            await dbContext.InsertAsync(new Archive
            {
                EntityAnalysisModelInstanceEntryGuid = present, EntityAnalysisModelId = modelId, Json = "{}",
                CreatedDate = DateTime.UtcNow
            });
            await queue.EnqueueAsync(owner, NewTag(missing, DateTime.UtcNow), CancellationToken.None);
            await queue.EnqueueAsync(owner, NewTag(present, DateTime.UtcNow), CancellationToken.None);

            await QueueProbe.RunUntilAsync(queue, 1, Work(queue, fx.ConnectionString).ProcessAsync,
                async () => await dbContext.ArchiveTag.AnyAsync(w =>
                    w.EntityAnalysisModelInstanceEntryGuid == present));

            await QueueProbe.UntilAsync(async () => await queue.CountAsync(owner, CancellationToken.None) == 1);
            (await TestRespMessageQueues.TakeAllAsync(queue, owner)).Should().ContainSingle()
                .Which.EntityAnalysisModelInstanceEntryGuid.Should().Be(missing);
            (await ReasonsAsync(owner)).Should().BeEmpty();
        }

        [RespFact]
        public async Task ATagStillWithoutAnArchiveRowAfterTheWindowIsDeadLetteredAsync()
        {
            var owner = QueueProbe.NewOwner(true);
            var queue = TestRespMessageQueues.Queue<TagMessage>(RespMessageQueueName.Tag, owner);
            var enqueued = DateTime.UtcNow;
            await queue.EnqueueAsync(owner, NewTag(Guid.NewGuid(), enqueued), CancellationToken.None);

            await QueueProbe.RunUntilAsync(queue, 100,
                Work(queue, fx.ConnectionString, TimeSpan.FromSeconds(1)).ProcessAsync,
                async () => (await ReasonsAsync(owner)).Count > 0 && await QueueProbe.SettledAsync(queue, owner));

            (DateTime.UtcNow - enqueued).Should().BeGreaterThanOrEqualTo(TimeSpan.FromSeconds(1));
            (await ReasonsAsync(owner)).Should().Equal((short)RespMessageQueueDeadLetterReason.ArchiveRowNotFound);
        }

        [RespFact]
        public async Task AnOldTagWaitsWhileItsTenantsArchiveQueuesStillHoldTransactionsAsync()
        {
            var owner = QueueProbe.NewOwner(true);
            var model = Guid.NewGuid();
            var archiveOwner = owner with { EntityAnalysisModelGuid = model };
            var archive = TestRespMessageQueues.Archive(archiveOwner);
            var backlog = new TagArchiveBacklog(() => archive, () =>
            [
                new EntityAnalysisModelQueueOwner { TenantRegistryId = owner.TenantRegistryId, Guid = model }
            ]);
            var queue = TestRespMessageQueues.Queue<TagMessage>(RespMessageQueueName.Tag, owner);
            var work = Work(queue, fx.ConnectionString, TimeSpan.Zero, backlog);
            await archive.EnqueueAsync(archiveOwner, new EntityAnalysisModelInstanceEntryPayload(),
                CancellationToken.None);
            await queue.EnqueueAsync(owner, NewTag(Guid.NewGuid(), DateTime.UtcNow.AddDays(-2)),
                CancellationToken.None);

            await ProcessOnceAsync(queue, owner, work);

            (await ReasonsAsync(owner)).Should().BeEmpty("the archive queue has not drained");
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(1);

            var inHand = await archive.TryDequeueAsync(archiveOwner, 1, CancellationToken.None);
            (await archive.CountAsync(archiveOwner, CancellationToken.None)).Should().Be(0);

            await ProcessOnceAsync(queue, owner, work);

            (await ReasonsAsync(owner)).Should().BeEmpty("an archive batch is still in hand");
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(1);

            await archive.AckAsync(inHand, CancellationToken.None);

            await ProcessOnceAsync(queue, owner, work);

            (await ReasonsAsync(owner)).Should().Equal((short)RespMessageQueueDeadLetterReason.ArchiveRowNotFound);
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(0);
        }

        private static async Task ProcessOnceAsync(RespMessageQueue<TagMessage> queue, RespMessageQueueOwner owner,
            TagQueueWork work)
        {
            var batch = await queue.TryDequeueAsync(owner, 100, CancellationToken.None);
            batch.Items.Should().ContainSingle();
            await work.ProcessAsync(batch);
            await queue.AckAsync(batch, CancellationToken.None);
        }

        [RespFact]
        public async Task ADatabaseOutageDoesNotDeadLetterATagHoweverOldAsync()
        {
            var owner = QueueProbe.NewOwner(true);
            var queue = TestRespMessageQueues.Queue<TagMessage>(RespMessageQueueName.Tag, owner);
            await queue.EnqueueAsync(owner, NewTag(Guid.NewGuid(), DateTime.UtcNow.AddDays(-2)),
                CancellationToken.None);
            var batch = await queue.TryDequeueAsync(owner, 100, CancellationToken.None);

            var act = () => Work(queue, Unreachable, TimeSpan.Zero).ProcessAsync(batch);

            await act.Should().ThrowAsync<Exception>();
            await queue.NackAsync(batch, true, CancellationToken.None);
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(1);
            (await ReasonsAsync(owner)).Should().BeEmpty();
        }
    }
}