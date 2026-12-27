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
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure;
using Newtonsoft.Json.Linq;
using Xunit;
using Invoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class InvokeOrchestratorAuditTests
    {
        [RespFact]
        public async Task ASynchronousInvocationAnswersWithTheParsedEntryAndCountsTheInvocationAsync()
        {
            var model = IngestionModel.Create();

            var context = await Invoke.InvokeAsync(model, IngestionModel.Stream());

            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            payload.EntityInstanceEntryId.Should().Be("T-1");
            payload.ReferenceDate.Should().Be(new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc));
            payload.ReferenceDate.Kind.Should().Be(DateTimeKind.Utc);
            payload.MatchedGatewayRule.Should().BeTrue();
            context.Async.Should().BeFalse();
            context.ImplicitAsyncTimedOut.Should().BeFalse();
            payload.ResponseJson.Should().NotBeNullOrEmpty();
            model.Counters.ModelInvokeCounter.Should().Be(1);
            model.Counters.ModelInvokeGatewayCounter.Should().Be(1);
            payload.InvokeTaskPerformance.TotalDurationMicroseconds.Should().BeGreaterThan(0);
        }

        [RespFact]
        public async Task TheResponseTimePipelineRecordsTheStagesInOrderAsync()
        {
            var model = IngestionModel.Create();

            var context = await Invoke.InvokeAsync(model, IngestionModel.Stream());

            var stages = context.EntityAnalysisModelInstanceEntryPayload.ResponseTimePipeline.Entries
                .Select(s => s.Stage).ToList();
            var expected = new[]
                { "Parse", "CheckIntegrityAndUpsert", "Gateway", "WriteResponse", "BuildArchivePayload" };
            stages.Where(w => expected.Contains(w)).Should().ContainInOrder(expected);
        }

        [RespFact]
        public async Task ABodyExactlyAtTheByteLimitIsAcceptedBecauseTheLimitIsInclusiveAsync()
        {
            var model = IngestionModel.Create();
            var bytes = Encoding.UTF8.GetBytes(IngestionModel.Body);

            using var stream = new MemoryStream(bytes);

            var context = await Invoke.InvokeAsync(model, stream, bytes.Length);

            context.EntityAnalysisModelInstanceEntryPayload.EntityInstanceEntryId.Should().Be("T-1");
            context.EntityAnalysisModelInstanceEntryPayload.ResponseJson.Should().NotBeNullOrEmpty();
        }

        [RespFact]
        public async Task AnEmptyBodyWithNoByteLimitIsProcessedWithDefaultsAsync()
        {
            var model = IngestionModel.Create();
            var before = DateTime.UtcNow;

            using var empty = new MemoryStream();

            var context = await Invoke.InvokeAsync(model, empty);

            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            payload.EntityInstanceEntryId.Should().Be("");
            payload.ReferenceDate.Should().BeOnOrAfter(before).And.BeOnOrBefore(DateTime.UtcNow);
            payload.ResponseJson.Should().NotBeNullOrEmpty();
            JObject.Parse(Encoding.UTF8.GetString(payload.ResponseJson))["EntityInstanceEntryId"]!.Value<string>()
                .Should().Be("");
        }
    }
}