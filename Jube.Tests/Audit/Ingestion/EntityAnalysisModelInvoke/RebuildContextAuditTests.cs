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
using System.Text;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Test.Audit.Ingestion.Support;
using Xunit;
using Invoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    public sealed class RebuildContextAuditTests
    {
        [Fact]
        public void AQueuedTransactionIsRebuiltWithTheDatesTheSamplingDecisionAndTheIdempotencyStateItWasQueuedWith()
        {
            var model = IngestionModel.Create(queues: false);
            model.Flags.EnableLogsInfo = false;
            var guid = Guid.NewGuid();
            var referenceDate = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            var createdDate = new DateTime(2020, 1, 2, 3, 4, 6, DateTimeKind.Utc);
            var message = new AsyncInvokeMessage
            {
                EntityAnalysisModelInstanceEntryGuid = guid,
                TenantRegistryId = model.Instance.TenantRegistryId,
                EntityAnalysisModelGuid = model.Instance.Guid,
                Request = """{"TxnId":"T-9","TxnDateTime":"2024-06-15T12:00:00Z"}"""u8.ToArray(),
                ReferenceDate = referenceDate,
                CreatedDate = createdDate,
                IsSampled = false,
                RequestHash = "H",
                IdempotencyKeyHash = "K",
                IdempotencyClaimed = true
            };

            var context = Invoke.RebuildContext(model, message);

            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            payload.EntityAnalysisModelInstanceEntryGuid.Should().Be(guid);
            payload.EntityInstanceEntryId.Should().Be("T-9");
            payload.ReferenceDate.Should().Be(referenceDate);
            payload.Payload["TxnDateTime"].AsDateTime().Should().Be(referenceDate);
            payload.CreatedDate.Should().Be(createdDate);
            context.Async.Should().BeTrue();
            context.FromAsyncInvokeQueue.Should().BeTrue();
            context.LogSampled.Should().BeFalse();
            payload.IsSampled.Should().BeFalse();
            context.RequestHash.Should().Be("H");
            context.IdempotencyKeyHash.Should().Be("K");
            context.IdempotencyClaimed.Should().BeTrue();
            context.Admitted.Should().BeFalse();
        }

        [Fact]
        public void TheSamplingDecisionMadeOnArrivalIsCarriedAndNotDrawnAgain()
        {
            var model = IngestionModel.Create(queues: false);
            model.Flags.EnableLogsInfo = true;
            model.Flags.EnableSampling = true;
            model.Flags.SamplePercentage = 0;
            var message = new AsyncInvokeMessage
            {
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                TenantRegistryId = model.Instance.TenantRegistryId,
                EntityAnalysisModelGuid = model.Instance.Guid,
                Request = Encoding.UTF8.GetBytes(IngestionModel.Body),
                ReferenceDate = DateTime.UtcNow,
                CreatedDate = DateTime.UtcNow,
                IsSampled = true
            };

            var context = Invoke.RebuildContext(model, message);

            context.LogSampled.Should().BeTrue();
            context.EntityAnalysisModelInstanceEntryPayload.IsSampled.Should().BeTrue();
            context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages.Parse.Should().NotBeNull();
        }
    }
}
