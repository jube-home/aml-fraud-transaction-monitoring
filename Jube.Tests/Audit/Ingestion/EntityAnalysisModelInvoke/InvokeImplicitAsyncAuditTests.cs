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

using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.ImplicitAsync;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure;
using Newtonsoft.Json.Linq;
using Xunit;
using Invoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class InvokeImplicitAsyncAuditTests
    {
        [RespFact]
        public async Task AnImplicitAsynchronousInvocationThatFinishesInTimeIsAnOrdinaryAnswerAsync()
        {
            var model = IngestionModel.Create();
            model.Flags.EnableImplicitAsync = true;
            model.Flags.ImplicitAsyncTimeoutMilliseconds = 60000;
            var tracker = new ImplicitAsyncInvocationTracker(TestLog.NoOp);
            model.Services.ImplicitAsyncInvocationTracker = tracker;

            var context = await Invoke.InvokeAsync(model, IngestionModel.Stream());

            context.ImplicitAsyncTimedOut.Should().BeFalse();
            context.Async.Should().BeFalse();
            JObject.Parse(Encoding.UTF8.GetString(context.EntityAnalysisModelInstanceEntryPayload.ResponseJson))[
                "EntityInstanceEntryId"]!.Value<string>().Should().Be("T-1");
            model.Counters.ModelImplicitAsyncInvokeCounter.Should().Be(1);
            model.Counters.ModelImplicitAsyncTimeoutCounter.Should().Be(0);
            tracker.PendingCount.Should().Be(0);
        }
    }
}
