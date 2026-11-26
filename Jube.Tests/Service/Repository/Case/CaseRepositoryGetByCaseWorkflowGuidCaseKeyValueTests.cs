/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Repository.Case
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseRepositoryGetByCaseWorkflowGuidCaseKeyValueTests(DatabaseFixture fx)
    {
        [Fact]
        public async Task GetByCaseWorkflowGuidCaseKeyValueOrderByIdAsyncFindsTheFirstCaseOfThatWorkflowOnlyAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var workflow = Guid.NewGuid();
            var otherWorkflow = Guid.NewGuid();
            var key = $"ZzTestCase{Guid.NewGuid():N}";

            try
            {
                var first = await InsertAsync(dbContext, workflow, key);
                await InsertAsync(dbContext, workflow, key);
                await InsertAsync(dbContext, otherWorkflow, $"{key}-other");

                var repository = new CaseRepository(dbContext);

                var found = await repository.GetByCaseWorkflowGuidCaseKeyValueOrderByIdAsync(workflow, key);

                found.Should().NotBeNull();
                found.Id.Should().Be(first);

                (await repository.GetByCaseWorkflowGuidCaseKeyValueOrderByIdAsync(otherWorkflow, key)).Should()
                    .BeNull("the case of the same key belongs to another workflow");
                (await repository.GetByCaseWorkflowGuidCaseKeyValueOrderByIdAsync(workflow, $"{key}-absent"))
                    .Should().BeNull();
            }
            finally
            {
                await dbContext.Case.Where(w => w.CaseWorkflowGuid == workflow || w.CaseWorkflowGuid == otherWorkflow)
                    .DeleteAsync();
            }
        }

        [Fact]
        public async Task UpdatingACaseFromTheEscalationPathLeavesItsLegalHoldAndQaSampleAloneAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var workflow = Guid.NewGuid();
            var key = $"ZzTestCase{Guid.NewGuid():N}";

            try
            {
                var id = await InsertAsync(dbContext, workflow, key);
                var held = DateTime.UtcNow.AddDays(-1);

                await dbContext.Case.Where(w => w.Id == id)
                    .Set(s => s.LegalHold, (byte)1)
                    .Set(s => s.LegalHoldReason, "Subpoena")
                    .Set(s => s.LegalHoldUser, "counsel")
                    .Set(s => s.LegalHoldDate, held)
                    .Set(s => s.QaSampleStatusId, (byte)2)
                    .Set(s => s.QaSampleDate, held)
                    .UpdateAsync();

                var repository = new CaseRepository(dbContext);
                var model = await repository.GetByIdAsync(id);

                model.LegalHold = null;
                model.LegalHoldReason = null;
                model.LegalHoldUser = null;
                model.LegalHoldDate = null;
                model.QaSampleStatusId = 0;
                model.QaSampleDate = null;
                model.Rating = 7;

                await repository.UpdateCaseAsync(model);

                var stored = await dbContext.Case.SingleAsync(w => w.Id == id);

                stored.Rating.Should().Be(7, "the columns the escalation owns are still written");
                stored.LegalHold.Should().Be(1, "a legal hold is owned by the supervision service");
                stored.LegalHoldReason.Should().Be("Subpoena");
                stored.LegalHoldUser.Should().Be("counsel");
                stored.LegalHoldDate.Should().NotBeNull();
                stored.QaSampleStatusId.Should().Be(2);
                stored.QaSampleDate.Should().NotBeNull();
            }
            finally
            {
                await dbContext.Case.Where(w => w.CaseWorkflowGuid == workflow).DeleteAsync();
            }
        }

        private static Task<int> InsertAsync(Jube.Data.Context.DbContext dbContext, Guid workflow, string key)
        {
            return dbContext.InsertWithInt32IdentityAsync(new Data.Poco.Case
            {
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                CaseWorkflowGuid = workflow,
                CaseWorkflowStatusGuid = Guid.NewGuid(),
                CreatedDate = DateTime.UtcNow,
                CaseKey = "AccountId",
                CaseKeyValue = key
            });
        }
    }
}
