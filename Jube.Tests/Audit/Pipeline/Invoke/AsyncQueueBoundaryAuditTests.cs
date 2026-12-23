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

using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.RespMessageQueue.Models;
using Jube.Test.Audit.Pipeline.Support;
using Jube.Test.Infrastructure;
using Xunit;
using PipelineInvoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Audit.Pipeline.Invoke
{
    [Trait("Category", "Unit")]
    public sealed class AsyncQueueBoundaryAuditTests
    {
        [RespFact]
        public async Task TheGuardIsCountAtOrAboveTheMaximumSoTheLastFreeSlotIsAcceptedAndTheNextRefusedAsync()
        {
            var model = AuditPipelineModel.Create((_, _, _, _, _) => true, TestLog.NoOp, out _,
                new System.Collections.Generic.Dictionary<string, string>
                {
                    ["InvokeIdempotency"] = "False", ["MaximumModelInvokeAsyncQueue"] = "2"
                });
            var owner = new RespMessageQueueOwner(model.Instance.TenantRegistryId, model.Instance.Guid);
            model.ConcurrentQueues.PendingEntityInvoke =
                TestRespMessageQueues.Queue<AsyncInvokeMessage>(RespMessageQueueName.AsyncInvoke, owner);
            AuditPipelineModel.Publish(model);

            using var firstBody = new MemoryStream(Encoding.UTF8.GetBytes(AuditPipelineModel.Body));
            using var secondBody = new MemoryStream(Encoding.UTF8.GetBytes(AuditPipelineModel.Body.Replace("T-1", "T-2")));
            using var thirdBody = new MemoryStream(Encoding.UTF8.GetBytes(AuditPipelineModel.Body.Replace("T-1", "T-3")));
            var first = await PipelineInvoke.InvokeAsync(model, firstBody, null, true);
            var second = await PipelineInvoke.InvokeAsync(model, secondBody, null, true);
            var third = () => PipelineInvoke.InvokeAsync(model, thirdBody, null, true);

            await third.Should().ThrowAsync<ExceededQueueLengthException>();

            var queue = model.ConcurrentQueues.PendingEntityInvoke;
            using var scope = new AssertionScope();
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(2);
            var messages = await TestRespMessageQueues.TakeAllAsync(queue, owner);
            messages.Should().HaveCount(2);
            messages.Should().OnlyContain(m => m.EntityAnalysisModelGuid == model.Instance.Guid);
            messages.Select(m => m.EntityAnalysisModelInstanceEntryGuid).Should().BeEquivalentTo(
            [
                first.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid,
                second.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid
            ]);
        }
    }
}