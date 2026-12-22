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
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.RespMessageQueue.Models;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure;
using Xunit;
using Invoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class InvokeAsyncEnqueueAuditTests
    {
        private static Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel NewModel(
            string limit = "10")
        {
            var model = IngestionModel.Create(new Dictionary<string, string>
            {
                ["MaximumModelInvokeAsyncQueue"] = limit
            });
            model.ConcurrentQueues.PendingEntityInvoke = TestRespMessageQueues.Queue<AsyncInvokeMessage>(
                RespMessageQueueName.AsyncInvoke, IngestionModel.Owner(model));

            return model;
        }

        private static Task<Jube.Engine.EntityAnalysisModelInvoke.Context.Context> EnqueueAsync(
            Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel model, string body)
        {
            return Invoke.InvokeAsync(model, IngestionModel.Stream(body), null, true);
        }

        private static Task<List<AsyncInvokeMessage>> PendingAsync(
            Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel model)
        {
            return TestRespMessageQueues.TakeAllAsync(model.ConcurrentQueues.PendingEntityInvoke,
                IngestionModel.Owner(model));
        }

        [RespFact]
        public async Task AnAsynchronousInvocationOnlyQueuesAndAnswersWithTheCallbackTokenAsync()
        {
            var model = NewModel();
            var inFlight = PlatformHoldGate.Snapshot().InvocationsInFlight;

            var context = await EnqueueAsync(model, IngestionModel.Body);

            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            context.Async.Should().BeTrue();
            payload.MatchedGatewayRule.Should().BeFalse();
            model.Counters.ModelInvokeCounter.Should().Be(0);
            Encoding.UTF8.GetString(payload.ResponseJson).Should()
                .Be(
                    $$"""{"entityAnalysisModelInstanceEntryGuid":"{{payload.EntityAnalysisModelInstanceEntryGuid}}"}""");
            payload.ResponseBody.Should().Equal(payload.ResponseJson);
            (await TestRespMessageQueues.TakeAllAsync(model.ConcurrentQueues.PersistToDatabaseAsync,
                IngestionModel.Owner(model))).Should().BeEmpty();
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(inFlight);
        }

        [RespFact]
        public async Task TheQueueLimitAdmitsExactlyTheConfiguredNumberAndRefusesTheNextAsync()
        {
            var model = NewModel("2");
            var inFlight = PlatformHoldGate.Snapshot().InvocationsInFlight;

            await EnqueueAsync(model, IngestionModel.BodyFor(1));
            await EnqueueAsync(model, IngestionModel.BodyFor(2));
            var act = () => EnqueueAsync(model, IngestionModel.BodyFor(3));

            await act.Should().ThrowAsync<ExceededQueueLengthException>();
            (await PendingAsync(model)).Should().HaveCount(2);
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(inFlight);
        }

        [RespFact]
        public async Task AQueueLimitOfZeroRefusesEveryAsynchronousInvocationAsync()
        {
            var model = NewModel("0");
            var inFlight = PlatformHoldGate.Snapshot().InvocationsInFlight;

            var act = () => EnqueueAsync(model, IngestionModel.Body);

            await act.Should().ThrowAsync<ExceededQueueLengthException>();
            (await PendingAsync(model)).Should().BeEmpty();
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(inFlight);
        }

        [RespFact]
        public async Task TheQueuedMessageCarriesTheRequestBytesTheArrivalDateAndTheIdempotencyStateAsync()
        {
            var model = NewModel();
            const string request = """{"TxnId":"T-9","TxnDateTime":"2024-06-15T12:00:00Z","Amount":1.10}""";

            var context = await EnqueueAsync(model, request);

            var messages = await PendingAsync(model);
            var message = messages.Should().ContainSingle().Which;
            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            message.EntityAnalysisModelInstanceEntryGuid.Should().Be(payload.EntityAnalysisModelInstanceEntryGuid);
            message.TenantRegistryId.Should().Be(model.Instance.TenantRegistryId);
            message.EntityAnalysisModelGuid.Should().Be(model.Instance.Guid);
            message.Request.Should().Equal(Encoding.UTF8.GetBytes(request));
            message.ReferenceDate.Should().Be(new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc));
            message.CreatedDate.Should().Be(payload.CreatedDate);
            message.IsSampled.Should().Be(context.LogSampled);
            message.RequestHash.Should().BeNull();
            message.IdempotencyKeyHash.Should().BeNull();
            message.IdempotencyClaimed.Should().BeFalse();
        }
    }
}