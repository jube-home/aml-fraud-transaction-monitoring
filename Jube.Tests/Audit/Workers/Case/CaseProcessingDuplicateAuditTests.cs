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
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Test.Audit.Workers.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Xunit;

namespace Jube.Test.Audit.Workers.Case
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseProcessingDuplicateAuditTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private WorkersCaseWorkflowSeed seed = null!;
        private WorkersCaseWorkflow workflow = null!;

        public async Task InitializeAsync()
        {
            seed = await WorkersCaseWorkflowSeed.CreateAsync(fx);
            workflow = await seed.AddWorkflowAsync(3, 5, 2);
        }

        public async Task DisposeAsync()
        {
            await seed.DisposeAsync();
        }

        [Fact]
        public async Task AnActivationOfEqualPriorityLeavesTheExistingCaseUntouchedAsync()
        {
            var first = Guid.NewGuid();
            await WorkersCaseRun.CreateAsync(fx, seed.NewCreateCase(first, workflow, 0, "ZzTestWp3B1"),
                throwOnFailure: true);
            var original = (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3B1")).Single();

            await WorkersCaseRun.CreateAsync(fx,
                seed.NewCreateCase(Guid.NewGuid(), workflow, 0, "ZzTestWp3B1", "{\"b\":2}"), throwOnFailure: true);

            var row = (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3B1")).Should().ContainSingle().Subject;
            row.Id.Should().Be(original.Id);
            row.EntityAnalysisModelInstanceEntryGuid.Should().Be(first);
            row.Json.Should().Be("{\"a\": 1}");
            row.CaseWorkflowStatusGuid.Should().Be(workflow.Statuses[0]);
            row.CreatedDate.Should().Be(original.CreatedDate);
        }

        [Fact]
        public async Task AnActivationOfLowerPriorityDoesNotEscalateOrRecordAnEscalationAsync()
        {
            var first = Guid.NewGuid();
            await WorkersCaseRun.CreateAsync(fx, seed.NewCreateCase(first, workflow, 0, "ZzTestWp3B2"),
                throwOnFailure: true);

            await WorkersCaseRun.CreateAsync(fx,
                seed.NewCreateCase(Guid.NewGuid(), workflow, 1, "ZzTestWp3B2", "{\"b\":2}"), throwOnFailure: true);

            var row = (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3B2")).Should().ContainSingle().Subject;
            row.CaseWorkflowStatusGuid.Should().Be(workflow.Statuses[0]);
            row.EntityAnalysisModelInstanceEntryGuid.Should().Be(first);
            row.Json.Should().Be("{\"a\": 1}");
            await using var dbContext = fx.GetDbContext();
            var stays = await new CaseStatusTransitionRepository(dbContext).GetByCaseIdOrderByEnteredDateAsync(row.Id);
            stays.Should().NotContain(s => s.EnterReasonId == (byte)CaseTransitionEnterReason.Escalated);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(4)]
        public async Task ANonClosedExistingCaseSuppressesANewRowWhateverItsClosedStatusAsync(byte closedStatusId)
        {
            var value = $"ZzTestWp3B3{closedStatusId}";
            await WorkersCaseRun.CreateAsync(fx, seed.NewCreateCase(Guid.NewGuid(), workflow, 0, value),
                throwOnFailure: true);
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.Case.Where(c => c.CaseKeyValue == value)
                    .Set(c => c.ClosedStatusId, closedStatusId).UpdateAsync();
            }

            await WorkersCaseRun.CreateAsync(fx, seed.NewCreateCase(Guid.NewGuid(), workflow, 0, value),
                throwOnFailure: true);

            (await WorkersCaseRun.CasesAsync(fx, value)).Should().ContainSingle();
        }

        [Fact]
        public async Task AClosedExistingCaseIsLeftAloneAndANewOpenCaseIsCreatedAsync()
        {
            var first = Guid.NewGuid();
            await WorkersCaseRun.CreateAsync(fx, seed.NewCreateCase(first, workflow, 0, "ZzTestWp3B4"),
                throwOnFailure: true);
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.Case.Where(c => c.CaseKeyValue == "ZzTestWp3B4")
                    .Set(c => c.ClosedStatusId, (byte)3).UpdateAsync();
            }

            var second = Guid.NewGuid();
            await WorkersCaseRun.CreateAsync(fx, seed.NewCreateCase(second, workflow, 0, "ZzTestWp3B4"),
                throwOnFailure: true);

            var rows = await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3B4");
            rows.Should().HaveCount(2);
            rows[0].ClosedStatusId.Should().Be(3);
            rows[0].EntityAnalysisModelInstanceEntryGuid.Should().Be(first);
            rows[1].ClosedStatusId.Should().Be(0);
            rows[1].EntityAnalysisModelInstanceEntryGuid.Should().Be(second);
        }

        [Fact]
        public async Task ADifferentKeyValueKeyOrWorkflowEachCreatesItsOwnCaseAsync()
        {
            var otherWorkflow = await seed.AddWorkflowAsync(3);
            await WorkersCaseRun.CreateAsync(fx, seed.NewCreateCase(Guid.NewGuid(), workflow, 0, "ZzTestWp3C1"),
                throwOnFailure: true);

            await WorkersCaseRun.CreateAsync(fx, seed.NewCreateCase(Guid.NewGuid(), workflow, 0, "ZzTestWp3C2"),
                throwOnFailure: true);
            await WorkersCaseRun.CreateAsync(fx,
                seed.NewCreateCase(Guid.NewGuid(), workflow, 0, "ZzTestWp3C1", caseKey: "CustomerId"),
                throwOnFailure: true);
            await WorkersCaseRun.CreateAsync(fx, seed.NewCreateCase(Guid.NewGuid(), otherWorkflow, 0, "ZzTestWp3C1"),
                throwOnFailure: true);

            var sameValue = await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3C1");
            sameValue.Should().HaveCount(3);
            sameValue.Select(r => r.CaseKey).Should().BeEquivalentTo("AccountId", "CustomerId", "AccountId");
            sameValue.Select(r => r.CaseWorkflowGuid).Should().BeEquivalentTo([
                workflow.Guid, workflow.Guid,
                otherWorkflow.Guid
            ]);
            (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3C2")).Should().ContainSingle();
        }
    }
}