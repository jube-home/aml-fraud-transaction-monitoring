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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.ImplicitAsync;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure;
using Xunit;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Ingestion.ImplicitAsync
{
    [Trait("Category", "Unit")]
    public sealed class ImplicitAsyncInvocationTrackerAuditTests
    {
        private static EntityAnalysisModel Model(int id)
        {
            return new EntityAnalysisModel { Instance = { Id = id } };
        }

        [Fact]
        public async Task AnOverdueInvocationIsCountedPerModelUntilItCompletesOrFaultsAndTheOutcomeIsRecordedAsync()
        {
            var log = new TestLog();
            var tracker = new ImplicitAsyncInvocationTracker(log);
            var first = Model(1);
            var second = Model(2);
            var guidA = Guid.NewGuid();
            var guidB = Guid.NewGuid();
            var sourceA = new TaskCompletionSource();
            var sourceB = new TaskCompletionSource();

            tracker.TrackOverdueInvocation(guidA, first, sourceA.Task);
            tracker.TrackOverdueInvocation(guidB, second, sourceB.Task);

            tracker.PendingCount.Should().Be(2);
            tracker.PendingCountForModel(1).Should().Be(1);
            tracker.PendingCountForModel(2).Should().Be(1);
            tracker.PendingCountForModel(3).Should().Be(0);

            sourceA.SetResult();
            sourceB.SetException(new InvalidOperationException("boom"));

            await Until.TrueAsync(
                () => first.Counters.ModelImplicitAsyncCompletedAfterTimeoutCounter == 1 &&
                      second.Counters.ModelImplicitAsyncFaultedAfterTimeoutCounter == 1 && tracker.PendingCount == 0,
                "both overdue invocations to be recorded");

            first.Counters.ModelImplicitAsyncFaultedAfterTimeoutCounter.Should().Be(0);
            second.Counters.ModelImplicitAsyncCompletedAfterTimeoutCounter.Should().Be(0);
            var errors = log.Entries.Where(w => w.Level == "ERROR").ToArray();
            errors.Should().ContainSingle();
            errors[0].Message.Should().Contain("faulted after the caller had already timed out")
                .And.Contain(guidB.ToString());
        }
    }
}
