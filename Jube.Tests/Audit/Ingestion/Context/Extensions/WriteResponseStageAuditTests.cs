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
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure;
using Newtonsoft.Json.Linq;
using Xunit;
using Invoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Audit.Ingestion.Context.Extensions
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class WriteResponseStageAuditTests
    {
        private static JObject Parse(byte[] json)
        {
            return ResponseJson.Parse(json);
        }

        [RespFact]
        public async Task
            AThePartialSwitchWritesPascalCaseAndTheFullSwitchWritesCamelCaseWithTheBodyEqualToTheJsonAsync()
        {
            var partialModel = IngestionModel.Create(new Dictionary<string, string>
            {
                ["PartialResponseMessageSerialisation"] = "True"
            });
            var fullModel = IngestionModel.Create(new Dictionary<string, string>
            {
                ["PartialResponseMessageSerialisation"] = "False"
            });

            var partial = await Invoke.InvokeAsync(partialModel, IngestionModel.Stream());
            var full = await Invoke.InvokeAsync(fullModel, IngestionModel.Stream());

            var partialJson = Parse(partial.EntityAnalysisModelInstanceEntryPayload.ResponseJson);
            var fullJson = Parse(full.EntityAnalysisModelInstanceEntryPayload.ResponseJson);
            partialJson["EntityInstanceEntryId"]!.Value<string>().Should().Be("T-1");
            partialJson["entityInstanceEntryId"].Should().BeNull();
            fullJson["entityInstanceEntryId"]!.Value<string>().Should().Be("T-1");
            fullJson["matchedGatewayRule"]!.Value<bool>().Should().BeTrue();
            foreach (var payload in new[] { partial, full }.Select(s => s.EntityAnalysisModelInstanceEntryPayload))
            {
                payload.ResponseBody.Should().Equal(payload.ResponseJson);
                payload.ResponseContentType.Should().Be("application/json");
            }
        }

        [RespFact]
        public async Task TheFullResponseHidesStagesAndLogsUnlessFlaggedButTheArchivedPayloadKeepsThemAsync()
        {
            var settings = new Dictionary<string, string> { ["PartialResponseMessageSerialisation"] = "False" };
            var hidden = IngestionModel.Create(settings);
            var shown = IngestionModel.Create(settings);
            shown.Flags.EnableTrace = true;
            shown.Flags.EnableLogsInResponse = true;

            var hiddenContext = await Invoke.InvokeAsync(hidden, IngestionModel.Stream());
            var shownContext = await Invoke.InvokeAsync(shown, IngestionModel.Stream());

            var hiddenJson = Parse(hiddenContext.EntityAnalysisModelInstanceEntryPayload.ResponseJson);
            hiddenJson["invokeTaskPerformance"].Should().NotBeNull();
            hiddenJson["invokeTaskPerformance"]!["stages"].Should().BeNull();
            hiddenJson["logs"].Should().BeNull();
            hiddenContext.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages.Should().NotBeNull();
            hiddenContext.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.Stages!.Parse.Should()
                .NotBeNull();
            var shownJson = Parse(shownContext.EntityAnalysisModelInstanceEntryPayload.ResponseJson);
            shownJson["invokeTaskPerformance"]!["stages"]!["parse"].Should().NotBeNull();
        }

        [RespFact]
        public async Task EveryAnsweredTransactionIsQueuedForTheArchiveExactlyOnceWithItsQueuedDateAsync()
        {
            var model = IngestionModel.Create();
            var start = DateTime.UtcNow;

            var context = await Invoke.InvokeAsync(model, IngestionModel.Stream());

            var end = DateTime.UtcNow;
            var archived = await TestRespMessageQueues.TakeAllAsync(model.ConcurrentQueues.PersistToDatabaseAsync,
                IngestionModel.Owner(model));
            var payload = archived.Should().ContainSingle().Which;
            payload.EntityAnalysisModelInstanceEntryGuid.Should()
                .Be(context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid);
            payload.EntityInstanceEntryId.Should().Be("T-1");
            payload.ReferenceDate.Should().Be(new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc));
            payload.MatchedGatewayRule.Should().BeTrue();
            payload.QueuedDate.Should().BeOnOrAfter(start).And.BeOnOrBefore(end);
        }

        [RespFact]
        public async Task OnlyAnAsynchronousContextPublishesItsCompletedResponseToTheCallbackAsync()
        {
            var model = IngestionModel.Create();
            var message = new AsyncInvokeMessage
            {
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                TenantRegistryId = model.Instance.TenantRegistryId,
                EntityAnalysisModelGuid = model.Instance.Guid,
                Request = Encoding.UTF8.GetBytes(IngestionModel.Body),
                ReferenceDate = new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc),
                CreatedDate = DateTime.UtcNow
            };
            var asynchronous = Invoke.RebuildContext(model, message);

            await Invoke.InvokeAsync(asynchronous);
            var synchronous = await Invoke.InvokeAsync(model, IngestionModel.Stream());

            var callbacks = model.Services.CacheService.CacheCallbackPublishSubscribe.Callbacks;
            callbacks.Should().ContainKey(message.EntityAnalysisModelInstanceEntryGuid);
#pragma warning disable VSTHRD003
            var delivered = await callbacks[message.EntityAnalysisModelInstanceEntryGuid].Task;
#pragma warning restore VSTHRD003
            delivered.Payload.Should().Equal(asynchronous.EntityAnalysisModelInstanceEntryPayload.ResponseBody);
            delivered.TenantRegistryId.Should().Be(model.Instance.TenantRegistryId);
            delivered.ContentType.Should().Be("application/json");
            callbacks.Should().NotContainKey(
                synchronous.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid);
        }
    }
}