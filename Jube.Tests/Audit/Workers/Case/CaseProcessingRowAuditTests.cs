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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Workers.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Audit.Workers.Case
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseProcessingRowAuditTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private WorkersCaseWorkflowSeed seed = null!;
        private WorkersCaseWorkflow workflow = null!;

        public async Task InitializeAsync()
        {
            seed = await WorkersCaseWorkflowSeed.CreateAsync(fx);
            workflow = await seed.AddWorkflowAsync(3);
        }

        public async Task DisposeAsync()
        {
            await seed.DisposeAsync();
        }

        [Fact]
        public async Task ANewCaseRowCarriesEveryFieldOfTheActivationAndTheDiaryDateIsTheCreationInstantAsync()
        {
            var entry = Guid.NewGuid();
            var rule = Guid.NewGuid();
            var bypassDate = new DateTime(2031, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            var createCase = seed.NewCreateCase(entry, workflow, 0, "ZzTestWp3A1", suspendBypass: false,
                suspendBypassDate: bypassDate, activationRuleGuid: rule);
            var before = DateTime.UtcNow.AddMilliseconds(-1);

            await WorkersCaseRun.CreateAsync(fx, createCase, throwOnFailure: true);

            var after = DateTime.UtcNow.AddMilliseconds(1);
            var row = (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3A1")).Should().ContainSingle().Subject;
            row.EntityAnalysisModelInstanceEntryGuid.Should().Be(entry);
            row.CaseWorkflowGuid.Should().Be(workflow.Guid);
            row.CaseWorkflowStatusGuid.Should().Be(workflow.Statuses[0]);
            row.EntityAnalysisModelActivationRuleGuid.Should().Be(rule);
            row.CaseKey.Should().Be("AccountId");
            row.CaseKeyValue.Should().Be("ZzTestWp3A1");
            row.Locked.Should().Be(0);
            row.Rating.Should().Be(0);
            row.Diary.Should().Be(0);
            row.ClosedStatusId.Should().Be(0);
            row.Json.Should().Be("{\"a\": 1}");
            row.CreatedDate.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
            row.DiaryDate.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
            row.DiaryDate.Should().NotBe(bypassDate);
        }

        [Fact]
        public async Task ASuspendBypassCaseIsCreatedOnTheDiaryAtTheBypassDateAndClosedStatusFourAsync()
        {
            var bypassDate = new DateTime(2031, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            var createCase = seed.NewCreateCase(Guid.NewGuid(), workflow, 0, "ZzTestWp3A2", suspendBypass: true,
                suspendBypassDate: bypassDate);

            await WorkersCaseRun.CreateAsync(fx, createCase, throwOnFailure: true);

            var row = (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3A2")).Should().ContainSingle().Subject;
            row.Diary.Should().Be(1);
            row.DiaryDate.Should().Be(bypassDate);
            row.ClosedStatusId.Should().Be(4);
            row.Locked.Should().Be(0);
            row.Rating.Should().Be(0);
        }
    }
}
