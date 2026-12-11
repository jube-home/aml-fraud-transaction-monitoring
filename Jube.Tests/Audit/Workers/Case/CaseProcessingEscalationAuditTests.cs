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
using Jube.Test.Audit.Workers.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Xunit;

namespace Jube.Test.Audit.Workers.Case
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseProcessingEscalationAuditTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private WorkersCaseWorkflowSeed seed = null!;
        private WorkersCaseWorkflow workflow = null!;

        public async Task InitializeAsync()
        {
            seed = await WorkersCaseWorkflowSeed.CreateAsync(fx);
            workflow = await seed.AddWorkflowAsync(5, 1);
        }

        public async Task DisposeAsync()
        {
            await seed.DisposeAsync();
        }

        [Fact]
        public async Task AnEscalationOverwritesTheWholeRowWithTheNewActivationAndClearsLockRatingAndDiaryAsync()
        {
            var first = Guid.NewGuid();
            await WorkersCaseRun.CreateAsync(fx, seed.NewCreateCase(first, workflow, 0, "ZzTestWp3D1"),
                throwOnFailure: true);
            var original = (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3D1")).Single();
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.Case.Where(c => c.Id == original.Id)
                    .Set(c => c.Locked, (byte)1)
                    .Set(c => c.LockedUser, "ZzTestUser")
                    .Set(c => c.Rating, (byte)4)
                    .Set(c => c.ClosedStatusId, (byte)1)
                    .Set(c => c.Diary, (byte)1)
                    .UpdateAsync();
            }

            var second = Guid.NewGuid();
            await WorkersCaseRun.CreateAsync(fx,
                seed.NewCreateCase(second, workflow, 1, "ZzTestWp3D1", "{\"esc\":true}"), throwOnFailure: true);

            var row = (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3D1")).Should().ContainSingle().Subject;
            row.Id.Should().Be(original.Id);
            row.CaseWorkflowStatusGuid.Should().Be(workflow.Statuses[1]);
            row.EntityAnalysisModelInstanceEntryGuid.Should().Be(second);
            row.Json.Should().Be("{\"esc\": true}");
            row.Locked.Should().Be(0);
            row.Rating.Should().Be(0);
            row.ClosedStatusId.Should().Be(0);
            row.Diary.Should().Be(0);
            row.LockedUser.Should().BeNull();
            row.CreatedDate.Should().BeAfter(original.CreatedDate!.Value);
        }
    }
}
