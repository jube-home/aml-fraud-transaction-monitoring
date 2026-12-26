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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Test.Audit.Ingestion.Support;
using Xunit;
using Invoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Audit.Ingestion.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class InvokeLengthGuardAuditTests
    {
        [Fact]
        public async Task AnEmptyStreamWithALimitIsRefusedBeforeAnythingRunsAsync()
        {
            var model = IngestionModel.Create(queues: false);
            var inFlight = PlatformHoldGate.Snapshot().InvocationsInFlight;

            using var empty = new MemoryStream();
            var act = () => Invoke.InvokeAsync(model, empty, 52);

            await act.Should().ThrowAsync<ZeroBytesException>();
            model.Counters.ModelInvokeCounter.Should().Be(0);
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(inFlight);
        }

        [Fact]
        public async Task ABodyOneByteOverTheLimitIsRefusedBeforeAnythingRunsAsync()
        {
            var model = IngestionModel.Create(queues: false);
            var inFlight = PlatformHoldGate.Snapshot().InvocationsInFlight;
            using var body = new MemoryStream(new byte[53]);

            var act = () => Invoke.InvokeAsync(model, body, 52);

            await act.Should().ThrowAsync<ExceededBytesException>();
            model.Counters.ModelInvokeCounter.Should().Be(0);
            PlatformHoldGate.Snapshot().InvocationsInFlight.Should().Be(inFlight);
        }
    }
}