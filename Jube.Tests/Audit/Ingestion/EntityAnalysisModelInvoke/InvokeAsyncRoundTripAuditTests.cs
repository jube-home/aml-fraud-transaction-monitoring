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

using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.RespMessageQueue.Models;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure;
using Newtonsoft.Json.Linq;
using Xunit;
using Invoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class InvokeAsyncRoundTripAuditTests
    {
        private static JObject Masked(byte[] body)
        {
            var json = JObject.Parse(Encoding.UTF8.GetString(body));

            foreach (var name in new[]
                     {
                         "CreatedDate", "EntityAnalysisModelInstanceEntryGuid", "invokeTaskPerformance",
                         "responseTimePipeline"
                     })
            {
                json.Remove(name);
            }

            (json["ResponseElevation"] as JObject)?.Remove("CreatedDate");

            return json;
        }

        [RespFact]
        public async Task TheAsynchronousAnswerThroughTheQueueIsTheSynchronousAnswerAsync()
        {
            var asynchronous = IngestionModel.Create();
            asynchronous.ConcurrentQueues.PendingEntityInvoke = TestRespMessageQueues.Queue<AsyncInvokeMessage>(
                RespMessageQueueName.AsyncInvoke, IngestionModel.Owner(asynchronous));
            var synchronous = IngestionModel.Create();

            var token = await Invoke.InvokeAsync(asynchronous, IngestionModel.Stream(), null, true);
            var batch = await asynchronous.ConcurrentQueues.PendingEntityInvoke.TryDequeueAsync(
                IngestionModel.Owner(asynchronous), 1, CancellationToken.None);
            var message = batch.Items.Should().ContainSingle().Which;
            var rebuilt = Invoke.RebuildContext(asynchronous, message);
            await Invoke.InvokeAsync(rebuilt);
            var direct = await Invoke.InvokeAsync(synchronous, IngestionModel.Stream());

            rebuilt.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid.Should()
                .Be(token.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid);
            JToken.DeepEquals(Masked(rebuilt.EntityAnalysisModelInstanceEntryPayload.ResponseBody),
                Masked(direct.EntityAnalysisModelInstanceEntryPayload.ResponseBody)).Should().BeTrue();
            var archived = await TestRespMessageQueues.TakeAllAsync(
                asynchronous.ConcurrentQueues.PersistToDatabaseAsync,
                IngestionModel.Owner(asynchronous));
            archived.Should().ContainSingle().Which.EntityAnalysisModelInstanceEntryGuid.Should()
                .Be(token.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid);
        }

        [RespFact]
        public async Task TheQueueDepthLimitIsKeptPerModelOwnerAsync()
        {
            var a = IngestionModel.Create(new Dictionary<string, string> { ["MaximumModelInvokeAsyncQueue"] = "1" });
            var b = IngestionModel.Create(new Dictionary<string, string> { ["MaximumModelInvokeAsyncQueue"] = "1" });
            var queue = TestRespMessageQueues.Queue<AsyncInvokeMessage>(RespMessageQueueName.AsyncInvoke,
                IngestionModel.Owner(a), IngestionModel.Owner(b));
            a.ConcurrentQueues.PendingEntityInvoke = queue;
            b.ConcurrentQueues.PendingEntityInvoke = queue;

            await Invoke.InvokeAsync(a, IngestionModel.Stream(IngestionModel.BodyFor(1)), null, true);
            await Invoke.InvokeAsync(b, IngestionModel.Stream(IngestionModel.BodyFor(2)), null, true);
            var again = () => Invoke.InvokeAsync(a, IngestionModel.Stream(IngestionModel.BodyFor(3)), null, true);

            await again.Should().ThrowAsync<ExceededQueueLengthException>();
            (await TestRespMessageQueues.TakeAllAsync(queue, IngestionModel.Owner(a))).Should().ContainSingle()
                .Which.EntityAnalysisModelGuid.Should().Be(a.Instance.Guid);
            (await TestRespMessageQueues.TakeAllAsync(queue, IngestionModel.Owner(b))).Should().ContainSingle()
                .Which.EntityAnalysisModelGuid.Should().Be(b.Instance.Guid);
        }
    }
}