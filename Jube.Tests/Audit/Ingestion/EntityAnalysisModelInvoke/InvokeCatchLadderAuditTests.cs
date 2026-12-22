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
using Jube.Engine.Helpers.Exceptions;
using Jube.Engine.Helpers.Models;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Engine.EntityAnalysisModelInvoke.Response;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure;
using Xunit;
using Invoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class InvokeCatchLadderAuditTests
    {
        private static async Task<int> ArchivedAsync(
            Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel model)
        {
            var taken = await TestRespMessageQueues.TakeAllAsync(model.ConcurrentQueues.PersistToDatabaseAsync,
                IngestionModel.Owner(model));

            return taken.Count;
        }

        [RespFact]
        public async Task AGeneralErrorIsLoggedAndSwallowedLeavingNoResponseAndNothingArchivedAsync()
        {
            var log = new TestLog();
            var model = IngestionModel.Create(log: log);
            model.Services.CacheService.CacheReferenceDateRepository = null;
            var inFlight = PlatformHoldGate.Snapshot().InvocationsInFlight;

            var context = await Invoke.InvokeAsync(model, IngestionModel.Stream());

            context.EntityAnalysisModelInstanceEntryPayload.ResponseJson.Should().BeNullOrEmpty();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should().BeNullOrEmpty();
            ResponseFinaliser.Resolve(context).Body.Should().BeNullOrEmpty();
            log.Entries.Count(c => c.Level == "ERROR" && c.Message.Contains("has created a general error as"))
                .Should().Be(1);
            model.Counters.ModelInvokeCounter.Should().Be(1);
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(inFlight);
            (await ArchivedAsync(model)).Should().Be(0);
        }

        [RespFact]
        public async Task ACancellationPropagatesUnloggedAndNothingIsArchivedAsync()
        {
            var log = new TestLog();
            var model = IngestionModel.Create(log: log, gateway: new EntityModelGatewayRule
            {
                EntityAnalysisModelGatewayRuleId = 1,
                Name = "Cancels",
                GatewaySample = 1.1,
                GatewayRuleCompileDelegate = (_, _, _, _, _) => throw new OperationCanceledException()
            });
            var inFlight = PlatformHoldGate.Snapshot().InvocationsInFlight;

            var act = () => Invoke.InvokeAsync(model, IngestionModel.Stream());

            await act.Should().ThrowAsync<OperationCanceledException>();
            log.Entries.Should().NotContain(c => c.Level == "ERROR" && c.Message.Contains("general error"));
            (await ArchivedAsync(model)).Should().Be(0);
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(inFlight);
        }

        [RespFact]
        public async Task AReferenceDateInTheFutureIsRefusedWithoutAnUpsertAnArchiveOrALoggedErrorAsync()
        {
            var log = new TestLog();
            var model = IngestionModel.Create(new System.Collections.Generic.Dictionary<string, string>
            {
                ["AssumeLocalDateInPayloadExtraction"] = "False"
            }, log);
            var inFlight = PlatformHoldGate.Snapshot().InvocationsInFlight;
            var future = DateTime.UtcNow.AddDays(2).ToString("O");

            var act = () => Invoke.InvokeAsync(model,
                IngestionModel.Stream($$"""{"TxnId":"T-1","TxnDateTime":"{{future}}"}"""));

            await act.Should().ThrowAsync<ReferenceDateInFutureException>();
            (await model.Services.CacheService.CacheReferenceDateRepository.GetReferenceDateAsync(
                model.Instance.TenantRegistryId, model.Instance.Guid)).Should().BeNull();
            (await ArchivedAsync(model)).Should().Be(0);
            log.Entries.Should().NotContain(c => c.Level == "ERROR" && c.Message.Contains("general error"));
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(inFlight);
        }

        [RespFact]
        public async Task AFailureOfAQueuedTransactionIsDeadLetteredAsProcessingFailedNotSwallowedAsync()
        {
            var log = new TestLog();
            var model = IngestionModel.Create(log: log);
            model.Services.CacheService.CacheReferenceDateRepository = null;
            var message = new Jube.Engine.EntityAnalysisModelInvoke.Models.AsyncInvokeMessage
            {
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                TenantRegistryId = model.Instance.TenantRegistryId,
                EntityAnalysisModelGuid = model.Instance.Guid,
                Request = System.Text.Encoding.UTF8.GetBytes(IngestionModel.Body),
                ReferenceDate = DateTime.UtcNow,
                CreatedDate = DateTime.UtcNow
            };
            var context = Invoke.RebuildContext(model, message);
            var inFlight = PlatformHoldGate.Snapshot().InvocationsInFlight;

            var act = () => Invoke.InvokeAsync(context);

            var thrown = (await act.Should().ThrowAsync<RespMessageQueuePermanentException>()).Which;
            thrown.Reason.Should().Be(RespMessageQueueDeadLetterReason.ProcessingFailed);
            thrown.Message.Should().Contain("NullReferenceException");
            thrown.InnerException.Should().BeOfType<NullReferenceException>();
            log.Entries.Count(c => c.Level == "ERROR" && c.Message.Contains("general error")).Should().Be(1);
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(inFlight);
        }
    }
}