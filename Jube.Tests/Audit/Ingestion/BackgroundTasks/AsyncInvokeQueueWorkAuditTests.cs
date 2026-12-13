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
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Repository.Models;
using Jube.Engine.BackgroundTasks.TaskStarters.QueueWork;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.Helpers.Models;
using Jube.RespMessageQueue.Models;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Engine.Queues;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Ingestion.BackgroundTasks
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AsyncInvokeQueueWorkAuditTests(DatabaseFixture fx)
    {
        private static EntityAnalysisModel NewModel(Dictionary<string, string>? settings = null,
            EntityModelGatewayRule? gateway = null)
        {
            var model = IngestionModel.Create(settings, gateway: gateway);
            model.Instance.TenantRegistryId = QueueProbe.NewOwner().TenantRegistryId;
            model.ConcurrentQueues.PersistToDatabaseAsync = TestRespMessageQueues.Archive(IngestionModel.Owner(model));

            return model;
        }

        private AsyncInvokeQueueWork Work(EntityAnalysisModel model)
        {
            var owner = IngestionModel.Owner(model);

            return new AsyncInvokeQueueWork(() =>
            [
                new EntityAnalysisModelQueueOwner
                {
                    Id = 1, Guid = owner.EntityAnalysisModelGuid!.Value, TenantRegistryId = owner.TenantRegistryId,
                    Deleted = false
                }
            ], (_, _) => model, QueueProbe.DeadLetters(fx.ConnectionString));
        }

        private static async Task<(RespMessageQueueBatch<AsyncInvokeMessage> Batch, List<Guid> Guids)> QueuedAsync(
            EntityAnalysisModel model, params string[] bodies)
        {
            var owner = IngestionModel.Owner(model);
            var queue = TestRespMessageQueues.Queue<AsyncInvokeMessage>(RespMessageQueueName.AsyncInvoke, owner);
            var guids = new List<Guid>();

            foreach (var body in bodies)
            {
                var guid = Guid.NewGuid();
                guids.Add(guid);
                await queue.EnqueueAsync(owner, new AsyncInvokeMessage
                {
                    EntityAnalysisModelInstanceEntryGuid = guid,
                    TenantRegistryId = owner.TenantRegistryId,
                    EntityAnalysisModelGuid = owner.EntityAnalysisModelGuid!.Value,
                    Request = Encoding.UTF8.GetBytes(body),
                    ReferenceDate = new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc),
                    CreatedDate = DateTime.UtcNow
                }, CancellationToken.None);
            }

            return (await queue.TryDequeueAsync(owner, bodies.Length, CancellationToken.None), guids);
        }

        [RespFact]
        public async Task AQueuedMessageIsProcessedUnderItsOwnGuidAndItsCallbackIsCompletedAsync()
        {
            var model = NewModel();
            var (batch, guids) = await QueuedAsync(model, IngestionModel.Body);

            await Work(model).ProcessAsync(batch);

            var archived = await TestRespMessageQueues.TakeAllAsync(model.ConcurrentQueues.PersistToDatabaseAsync,
                IngestionModel.Owner(model));
            archived.Should().ContainSingle().Which.EntityAnalysisModelInstanceEntryGuid.Should().Be(guids[0]);
#pragma warning disable VSTHRD003
            var callback = await model.Services.CacheService.CacheCallbackPublishSubscribe.Callbacks[guids[0]].Task;
#pragma warning restore VSTHRD003
            callback.Payload.Should().NotBeEmpty();
        }

        [RespFact]
        public async Task ABatchProcessedWithACancelledTokenThrowsEvaluatesNothingAndDeadLettersNothingAsync()
        {
            var evaluations = 0;
            var model = NewModel(gateway: new EntityModelGatewayRule
            {
                EntityAnalysisModelGatewayRuleId = 1,
                Name = "Counts",
                GatewaySample = 1.1,
                GatewayRuleCompileDelegate = (_, _, _, _, _) =>
                {
                    Interlocked.Increment(ref evaluations);

                    return true;
                }
            });
            var (batch, _) = await QueuedAsync(model, IngestionModel.BodyFor(1), IngestionModel.BodyFor(2));
            using var cancelled = new CancellationTokenSource();
            await cancelled.CancelAsync();

            // ReSharper disable once AccessToDisposedClosure
            var act = () => Work(model).ProcessAsync(batch, cancelled.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();
            evaluations.Should().Be(0);
            (await TestRespMessageQueues.TakeAllAsync(model.ConcurrentQueues.PersistToDatabaseAsync,
                IngestionModel.Owner(model))).Should().BeEmpty();
            await using var dbContext = fx.GetDbContext();
            (await QueueProbe.DeadLetterReasonsAsync(dbContext, model.Instance.TenantRegistryId)).Should().BeEmpty();
        }

        [RespFact]
        public async Task ACancellationRaisedWhileTheFirstMessageIsEvaluatedStopsBeforeTheSecondAsync()
        {
            using var source = new CancellationTokenSource();
            var evaluations = 0;
            var model = NewModel(gateway: new EntityModelGatewayRule
            {
                EntityAnalysisModelGatewayRuleId = 1,
                Name = "CancelsTheBatch",
                GatewaySample = 1.1,
                GatewayRuleCompileDelegate = (_, _, _, _, _) =>
                {
                    Interlocked.Increment(ref evaluations);
#pragma warning disable AsyncFixer02
                    // ReSharper disable once AccessToDisposedClosure
                    source.Cancel();
#pragma warning restore AsyncFixer02

                    return true;
                }
            });
            var (batch, guids) = await QueuedAsync(model, IngestionModel.BodyFor(1), IngestionModel.BodyFor(2),
                IngestionModel.BodyFor(3));

            // ReSharper disable once AccessToDisposedClosure
            var act = () => Work(model).ProcessAsync(batch, source.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();
            evaluations.Should().Be(1);
            var archived = await TestRespMessageQueues.TakeAllAsync(model.ConcurrentQueues.PersistToDatabaseAsync,
                IngestionModel.Owner(model));
            archived.Select(s => s.EntityAnalysisModelInstanceEntryGuid).Should().Equal(guids[0]);
            await using var dbContext = fx.GetDbContext();
            (await QueueProbe.DeadLetterReasonsAsync(dbContext, model.Instance.TenantRegistryId)).Should().BeEmpty();
        }

        [RespFact]
        public async Task AMixedBatchArchivesTheValidMessagesInOrderAndDeadLettersOnlyTheMalformedOneAsync()
        {
            var model = NewModel();
            var (batch, guids) = await QueuedAsync(model, IngestionModel.BodyFor(1), """{"TxnId":""",
                IngestionModel.BodyFor(3));

            await Work(model).ProcessAsync(batch);

            var archived = await TestRespMessageQueues.TakeAllAsync(model.ConcurrentQueues.PersistToDatabaseAsync,
                IngestionModel.Owner(model));
            archived.Select(s => s.EntityAnalysisModelInstanceEntryGuid).Should().Equal(guids[0], guids[2]);
            await using var dbContext = fx.GetDbContext();
            (await QueueProbe.DeadLetterReasonsAsync(dbContext, model.Instance.TenantRegistryId)).Should()
                .Equal((short)RespMessageQueueDeadLetterReason.DataRejected);
        }

        [RespTheory]
        [InlineData("""{"TxnId":""")]
        [InlineData("<a>")]
        public async Task DataThatCanNeverBeProcessedIsDeadLetteredAsDataRejectedAndNothingIsArchivedAsync(string body)
        {
            var model = NewModel(new Dictionary<string, string> { ["AssumeLocalDateInPayloadExtraction"] = "False" });
            var (batch, _) = await QueuedAsync(model, body);

            await Work(model).ProcessAsync(batch);

            (await TestRespMessageQueues.TakeAllAsync(model.ConcurrentQueues.PersistToDatabaseAsync,
                IngestionModel.Owner(model))).Should().BeEmpty();
            await using var dbContext = fx.GetDbContext();
            (await QueueProbe.DeadLetterReasonsAsync(dbContext, model.Instance.TenantRegistryId)).Should()
                .Equal((short)RespMessageQueueDeadLetterReason.DataRejected);
        }
    }
}