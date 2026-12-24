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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Engine.EntityAnalysisModelInvoke.Response;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure;
using Newtonsoft.Json.Linq;
using Xunit;
using Invoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class InvokeFailureAfterResponseAuditTests
    {
        private const string Key = "ZzIdempotencyKey";

        private static Dictionary<string, string> Idempotent => new() { ["InvokeIdempotency"] = "True" };

        [RespFact]
        public async Task AFailureAfterTheResponseIsWrittenIsSwallowedAndTheTransactionStaysDurableAndIdempotentAsync()
        {
            var (log, recorder) = ThrowingOnMessageLog.Create("a payload has been created for archive");
            var model = IngestionModel.Create(Idempotent);
            model.Services.Log = log;
            var inFlight = PlatformHoldGate.Snapshot().InvocationsInFlight;

            var context = await Invoke.InvokeAsync(model, IngestionModel.Stream(), idempotencyKey: Key);

            ResponseFinaliser.Resolve(context).Body.Should().NotBeNullOrEmpty();
            JObject.Parse(Encoding.UTF8.GetString(context.EntityAnalysisModelInstanceEntryPayload.ResponseJson))[
                "EntityInstanceEntryId"]!.Value<string>().Should().Be("T-1");
            recorder.Calls.Count(c => c.Method == "Error" && c.Message.Contains("has created a general error as")
                                                          && c.Message.Contains("InvalidOperationException")).Should()
                .Be(1);
            var archived = await TestRespMessageQueues.TakeAllAsync(model.ConcurrentQueues.PersistToDatabaseAsync,
                IngestionModel.Owner(model));
            archived.Should().ContainSingle().Which.EntityAnalysisModelInstanceEntryGuid.Should()
                .Be(context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid);
            var again = () => Invoke.InvokeAsync(model, IngestionModel.Stream(), idempotencyKey: Key);
            var duplicate = (await again.Should().ThrowAsync<DuplicateInvocationException>()).Which;
            duplicate.InProgress.Should().BeFalse();
            duplicate.HasResponse.Should().BeTrue();
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(inFlight);
        }

        [RespFact]
        public async Task ACancelledInvocationReleasesItsClaimSoTheSameBodyIsTakenOverUnderTheSameGuidAsync()
        {
            var calls = 0;
            var model = IngestionModel.Create(Idempotent, gateway: new Jube.Engine.EntityAnalysisModelManager
                .EntityAnalysisModel.Models.Models.EntityModelGatewayRule
                {
                    EntityAnalysisModelGatewayRuleId = 1,
                    Name = "CancelsOnce",
                    GatewaySample = 1.1,
                    GatewayRuleCompileDelegate = (_, _, _, _, _) =>
                    {
                        if (calls++ == 0)
                        {
                            throw new OperationCanceledException();
                        }

                        return true;
                    }
                });

            var first = () => Invoke.InvokeAsync(model, IngestionModel.Stream(), idempotencyKey: Key);
            await first.Should().ThrowAsync<OperationCanceledException>();
            var context = await Invoke.InvokeAsync(model, IngestionModel.Stream(), idempotencyKey: Key);

            ResponseFinaliser.Resolve(context).Body.Should().NotBeNullOrEmpty();
            model.Counters.ModelInvokeIdempotencyTakeoverCounter.Should().Be(1);
            model.Counters.ModelInvokeDuplicateCounter.Should().Be(0);
        }

        [RespFact]
        public async Task ARejectedFutureReferenceDateIsReleasedNotRememberedSoItIsRefusedEveryTimeAsync()
        {
            var settings = Idempotent;
            settings["AssumeLocalDateInPayloadExtraction"] = "False";
            var model = IngestionModel.Create(settings);
            var future = DateTime.UtcNow.AddDays(2).ToString("O");
            var body = $$"""{"TxnId":"T-1","TxnDateTime":"{{future}}"}""";

            var first = () => Invoke.InvokeAsync(model, IngestionModel.Stream(body), idempotencyKey: Key);
            var second = () => Invoke.InvokeAsync(model, IngestionModel.Stream(body), idempotencyKey: Key);

            await first.Should().ThrowAsync<ReferenceDateInFutureException>();
            await second.Should().ThrowAsync<ReferenceDateInFutureException>();
            model.Counters.ModelInvokeDuplicateCounter.Should().Be(0);
        }

        [RespFact]
        public async Task ASwallowedGeneralErrorLeavesTheClaimTakenOverByTheNextCallAsync()
        {
            var model = IngestionModel.Create(Idempotent);
            var cache = model.Services.CacheService;
            var original = cache.CacheReferenceDateRepository;
            cache.CacheReferenceDateRepository = null;

            var first = await Invoke.InvokeAsync(model, IngestionModel.Stream(), idempotencyKey: Key);
            cache.CacheReferenceDateRepository = original;
            var second = await Invoke.InvokeAsync(model, IngestionModel.Stream(), idempotencyKey: Key);

            ResponseFinaliser.Resolve(first).Body.Should().BeNullOrEmpty();
            second.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid.Should()
                .Be(first.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid);
            ResponseFinaliser.Resolve(second).Body.Should().NotBeNullOrEmpty();
            var third = () => Invoke.InvokeAsync(model, IngestionModel.Stream(), idempotencyKey: Key);
            (await third.Should().ThrowAsync<DuplicateInvocationException>()).Which.HasResponse.Should().BeTrue();
        }
    }
}