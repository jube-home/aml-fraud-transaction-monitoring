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
using Jube.Test.Audit.Features.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Audit.Features.Cases
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseRepositoryMasterWritesTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly CaseHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        private async Task<int> NewCaseAsync(Data.Context.DbContext dbContext, string user)
        {
            var (workflowGuid, statusGuid, modelId) = await harness.CreateWorkflowWithRoleAsync(dbContext, user);

            return (await harness.CreateCaseAsync(dbContext, user, workflowGuid, statusGuid, modelId)).Id;
        }

        [Fact]
        public async Task AnArchiveJsonUpdateRewritesEveryCaseSharingTheEntryGuidAndTouchesNoOtherAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var first = await NewCaseAsync(dbContext, fx.Seed.UserWithPermission);
            var second = await NewCaseAsync(dbContext, fx.Seed.UserWithPermission);
            var otherTenant = await NewCaseAsync(dbContext, fx.Seed.UserTenantB);
            var shared = Guid.NewGuid();
            await dbContext.Case.Where(w => w.Id == first || w.Id == second)
                .Set(s => s.EntityAnalysisModelInstanceEntryGuid, shared).UpdateAsync();
            var untouched = await dbContext.Case.FirstAsync(w => w.Id == otherTenant);
            var repository = new CaseRepository(dbContext, fx.Seed.UserWithPermission);

            await repository.UpdateArchiveJsonAsync(shared, """{"payload":{"a":1}}""");
            await repository.UpdateArchiveJsonAsync(Guid.Empty, """{"payload":{"a":2}}""");
            await repository.UpdateArchiveJsonAsync(Guid.NewGuid(), """{"payload":{"a":3}}""");

            (await dbContext.Case.FirstAsync(w => w.Id == first)).Json.Should().Contain("\"a\": 1");
            (await dbContext.Case.FirstAsync(w => w.Id == second)).Json.Should().Contain("\"a\": 1");
            (await dbContext.Case.FirstAsync(w => w.Id == otherTenant)).Json.Should().Be(untouched.Json);
        }

        [Fact]
        public async Task AnArchiveJsonUpdateCarriesNoTenantPredicateSoAnotherTenantsRepositoryRewritesTheRowsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenantACase = await NewCaseAsync(dbContext, fx.Seed.UserWithPermission);
            var shared = Guid.NewGuid();
            await dbContext.Case.Where(w => w.Id == tenantACase)
                .Set(s => s.EntityAnalysisModelInstanceEntryGuid, shared).UpdateAsync();

            await new CaseRepository(dbContext, fx.Seed.UserTenantB)
                .UpdateArchiveJsonAsync(shared, """{"payload":{"crossTenant":true}}""");

            (await dbContext.Case.FirstAsync(w => w.Id == tenantACase)).Json.Should().Contain("crossTenant");
        }

        [Fact]
        public async Task LockToUserOverwritesAnyExistingHolderAndAnyTenantsCaseAndIgnoresAnUnknownIdAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithPermission;
            var free = await NewCaseAsync(dbContext, user);
            var held = await NewCaseAsync(dbContext, user);
            var closed = await NewCaseAsync(dbContext, user);
            var otherTenant = await NewCaseAsync(dbContext, fx.Seed.UserTenantB);
            await dbContext.Case.Where(w => w.Id == held).Set(s => s.Locked, (byte)1)
                .Set(s => s.LockedUser, "ZzTestOther").UpdateAsync();
            await dbContext.Case.Where(w => w.Id == closed).Set(s => s.ClosedStatusId, (byte)3).UpdateAsync();
            var repository = new CaseRepository(dbContext, user);
            var start = DateTime.UtcNow.AddMinutes(-1);

            foreach (var id in new[] { free, held, closed, otherTenant, 0 })
            {
                await repository.LockToUserAsync(id);
            }

            foreach (var id in new[] { free, held, closed, otherTenant })
            {
                var row = await dbContext.Case.FirstAsync(w => w.Id == id);
                row.Locked.Should().Be(1);
                row.LockedUser.Should().Be(user);
                row.LockedDate.Should().NotBeNull().And.Subject.Should().BeAfter(start);
            }
        }
    }
}
