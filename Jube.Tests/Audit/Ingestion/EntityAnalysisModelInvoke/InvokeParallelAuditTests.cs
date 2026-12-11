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


using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs.PlatformHold;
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
    public sealed class InvokeParallelAuditTests
    {
        [RespFact]
        public async Task SixtyFourParallelInvocationsDoNotCrossTalkAndAreEachArchivedOnceAsync()
        {
            var model = IngestionModel.Create();
            var inFlight = PlatformHoldGate.Snapshot().InvocationsInFlight;

            var contexts = await Task.WhenAll(Enumerable.Range(0, 64).Select(n =>
                Task.Run(() => Invoke.InvokeAsync(model, IngestionModel.Stream(IngestionModel.BodyFor(n))))));

            for (var n = 0; n < 64; n++)
            {
                contexts[n].EntityAnalysisModelInstanceEntryPayload.EntityInstanceEntryId.Should().Be($"T-{n}");
                JObject.Parse(Encoding.UTF8.GetString(ResponseFinaliser.Resolve(contexts[n]).Body))[
                    "EntityInstanceEntryId"]!.Value<string>().Should().Be($"T-{n}");
            }

            contexts.Select(s => s.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid)
                .Distinct().Should().HaveCount(64);
            model.Counters.ModelInvokeCounter.Should().Be(64);
            var archived = await TestRespMessageQueues.TakeAllAsync(model.ConcurrentQueues.PersistToDatabaseAsync,
                IngestionModel.Owner(model));
            archived.Select(s => s.EntityInstanceEntryId).Distinct().Should().HaveCount(64);
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(inFlight);
        }
    }
}
