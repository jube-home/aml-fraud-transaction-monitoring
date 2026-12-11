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

using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Archiver;
using Xunit;

namespace Jube.Test.Audit.Workers.Archiver
{
    [Trait("Category", "Unit")]
    public sealed class ReprocessingArchiveBatchAuditTests
    {
        [Fact]
        public void TheBatchCountsEntriesPartialHistoriesAndUntouchedSeparately()
        {
            var batch = new ReprocessingArchiveBatch(42);

            batch.Add(new EntityAnalysisModelInstanceEntryPayload(), "{}");
            batch.Add(new EntityAnalysisModelInstanceEntryPayload { PartialHistory = true }, "{}");
            batch.LeaveUntouched();
            batch.LeaveUntouched();
            batch.LeaveUntouched();

            batch.Count.Should().Be(2);
            batch.PartialHistory.Should().Be(1);
            batch.Untouched.Should().Be(3);
        }
    }
}
