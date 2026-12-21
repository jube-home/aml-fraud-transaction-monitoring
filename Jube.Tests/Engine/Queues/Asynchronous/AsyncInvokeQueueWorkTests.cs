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
using Jube.Data.Repository.Models;
using Jube.Engine.BackgroundTasks.TaskStarters.QueueWork;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.Helpers;
using Jube.Engine.Helpers.Exceptions;
using Jube.Engine.Helpers.Models;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;
using EntityAnalysisModels = Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.Context.Models.EntityAnalysisModels;

namespace Jube.Test.Engine.Queues.Asynchronous
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AsyncInvokeQueueWorkTests(DatabaseFixture fx)
    {
        private static EntityAnalysisModelQueueOwner Row(RespMessageQueueOwner owner, int id, bool deleted)
        {
            return new EntityAnalysisModelQueueOwner
            {
                Id = id, Guid = owner.EntityAnalysisModelGuid!.Value, TenantRegistryId = owner.TenantRegistryId,
                Deleted = deleted
            };
        }

        private static async Task<(RespMessageQueueBatch<AsyncInvokeMessage> Batch, RespMessageQueueOwner Owner)>
            QueuedAsync()
        {
            var owner = QueueProbe.NewOwner();
            var queue = TestRespMessageQueues.Queue<AsyncInvokeMessage>(RespMessageQueueName.AsyncInvoke, owner);
            await queue.EnqueueAsync(owner, new AsyncInvokeMessage
            {
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                TenantRegistryId = owner.TenantRegistryId,
                EntityAnalysisModelGuid = owner.EntityAnalysisModelGuid!.Value,
                Request = [.. "{}"u8]
            }, CancellationToken.None);

            return (await queue.TryDequeueAsync(owner, 1, CancellationToken.None), owner);
        }

        [RespFact]
        public async Task AMessageOfADeletedModelIsDeadLetteredAsync()
        {
            var (batch, owner) = await QueuedAsync();
            var work = new AsyncInvokeQueueWork(() => [Row(owner, 1, true)], (_, _) => null!,
                QueueProbe.DeadLetters(fx.ConnectionString));

            await work.ProcessAsync(batch);

            await using var dbContext = fx.GetDbContext();
            (await QueueProbe.DeadLetterReasonsAsync(dbContext, owner.TenantRegistryId)).Should()
                .Equal((short)RespMessageQueueDeadLetterReason.ModelRemoved);
        }

        [RespFact]
        public async Task AGeneralFailureOfTheInvocationIsNotRetriedAndIsDeadLetteredAsync()
        {
            var owner = QueueProbe.NewOwner();
            var log = new TestLog();
            var model = new EntityAnalysisModel
            {
                JsonSerializationHelper = new JsonSerializationHelper(),
                ConcurrentQueues = { PersistToDatabaseAsync = TestRespMessageQueues.Archive() },
                Instance =
                {
                    Name = "General", Id = 1, TenantRegistryId = owner.TenantRegistryId,
                    Guid = owner.EntityAnalysisModelGuid!.Value
                },
                Services =
                {
                    CacheService = TestCacheService.Create(out _),
                    Log = log,
                    JubeEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                    {
                        ["InvokeIdempotency"] = "False",
                        ["ActivationWatcherAllowPersist"] = "True"
                    })
                },
                References =
                {
                    EntryXPath = "$.TxnId",
                    EntryName = "TxnId",
                    ReferenceDateXpath = "$.TxnDateTime",
                    ReferenceDateName = "TxnDateTime"
                }
            };
            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot).Build());
            model.Services.CacheService.CacheReferenceDateRepository = null;

            var queue = TestRespMessageQueues.Queue<AsyncInvokeMessage>(RespMessageQueueName.AsyncInvoke, owner);
            await queue.EnqueueAsync(owner, new AsyncInvokeMessage
            {
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                TenantRegistryId = owner.TenantRegistryId,
                EntityAnalysisModelGuid = owner.EntityAnalysisModelGuid!.Value,
                Request = [.. """{"TxnId":"T-1","TxnDateTime":"2024-06-15T12:00:00Z"}"""u8]
            }, CancellationToken.None);
            var batch = await queue.TryDequeueAsync(owner, 1, CancellationToken.None);
            var work = new AsyncInvokeQueueWork(() => [Row(owner, 1, false)], (_, _) => model,
                QueueProbe.DeadLetters(fx.ConnectionString));

            await work.ProcessAsync(batch);

            await using var dbContext = fx.GetDbContext();
            (await QueueProbe.DeadLetterReasonsAsync(dbContext, owner.TenantRegistryId)).Should()
                .Equal((short)RespMessageQueueDeadLetterReason.ProcessingFailed);
            log.Entries.Should().Contain(e => e.Level == "ERROR");
        }

        [RespFact]
        public async Task AMessageOfAModelNotLoadedHereIsKeptForLaterAsync()
        {
            var (batch, owner) = await QueuedAsync();
            var work = new AsyncInvokeQueueWork(() => [Row(owner, 1, false)], (_, _) => null!,
                QueueProbe.DeadLetters(fx.ConnectionString));

            var act = () => work.ProcessAsync(batch);

            await act.Should().ThrowAsync<RespMessageQueueDispatchException>();
            await using var dbContext = fx.GetDbContext();
            (await QueueProbe.DeadLetterReasonsAsync(dbContext, owner.TenantRegistryId)).Should().BeEmpty();
        }

        [Fact]
        public void OnlyStartedAndDeletedModelsAreOfferedToTheConsumer()
        {
            var started = new RespMessageQueueOwner(1, Guid.NewGuid());
            var notStarted = new RespMessageQueueOwner(1, Guid.NewGuid());
            var notLoaded = new RespMessageQueueOwner(1, Guid.NewGuid());
            var deleted = new RespMessageQueueOwner(1, Guid.NewGuid());
            var models = new EntityAnalysisModels
            {
                QueueOwners =
                [
                    Row(started, 1, false), Row(notStarted, 2, false), Row(notLoaded, 3, false), Row(deleted, 4, true)
                ],
                ActiveEntityAnalysisModels =
                {
                    [1] = new EntityAnalysisModel { Started = true },
                    [2] = new EntityAnalysisModel { Started = false }
                }
            };

            models.AsyncInvokeRespMessageQueueOwners.Should().BeEquivalentTo([started, deleted]);
        }
    }
}