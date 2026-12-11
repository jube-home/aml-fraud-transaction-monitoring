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
    public sealed class CaseDiaryExpiryTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly CaseHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        private async Task<int> ExpiredCaseAsync(Data.Context.DbContext dbContext, string user, byte closedStatus)
        {
            var (workflowGuid, statusGuid, modelId) = await harness.CreateWorkflowWithRoleAsync(dbContext, user);
            var created = await harness.CreateCaseAsync(dbContext, user, workflowGuid, statusGuid, modelId);
            await dbContext.Case.Where(w => w.Id == created.Id)
                .Set(s => s.ClosedStatusId, closedStatus).Set(s => s.Diary, (byte)1)
                .Set(s => s.DiaryDate, DateTime.UtcNow.AddHours(-1)).UpdateAsync();

            return created.Id;
        }

        [Theory]
        [InlineData(1, 0)]
        [InlineData(2, 3)]
        [InlineData(4, 3)]
        public async Task AnExpiredDiaryMovesTheCaseFromItsSuspendedStateToTheMastersTargetAndRemembersTheOldOneAsync(
            byte oldStatus, byte newStatus)
        {
            await using var dbContext = fx.GetDbContext();
            var id = await ExpiredCaseAsync(dbContext, fx.Seed.UserWithPermission, oldStatus);
            var repository = new CaseRepository(dbContext);

            (await repository.GetByExpiredAsync()).Should().Contain(c => c.Id == id);
            var updated = await repository.UpdateExpiredCaseDiaryAsync(id, newStatus, oldStatus);

            updated.Should().Be(1);
            var row = await dbContext.Case.FirstAsync(w => w.Id == id);
            row.ClosedStatusId.Should().Be(newStatus);
            row.LastClosedStatus.Should().Be(oldStatus);
            (await repository.UpdateExpiredCaseDiaryAsync(id, newStatus, oldStatus)).Should().Be(
                newStatus == oldStatus ? 1 : 0);
        }

        [Fact]
        public async Task TheExpiredListIsTenantGatedAndNeverIncludesOpenOrClosedCasesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var userA = fx.Seed.UserWithPermission;
            var userB = fx.Seed.UserTenantB;
            var caseA = await ExpiredCaseAsync(dbContext, userA, 1);
            var caseB = await ExpiredCaseAsync(dbContext, userB, 1);
            var openCase = await ExpiredCaseAsync(dbContext, userA, 0);
            var closedCase = await ExpiredCaseAsync(dbContext, userA, 3);
            var tenantA = await dbContext.UserInTenant.Where(w => w.User == userA).Select(s => s.TenantRegistryId)
                .FirstAsync();

            var everything = (await new CaseRepository(dbContext).GetByExpiredAsync()).Select(s => s.Id).ToList();
            var forTenantA = (await new CaseRepository(dbContext, tenantA).GetByExpiredAsync()).Select(s => s.Id)
                .ToList();
            var forUnknownUser = (await new CaseRepository(dbContext, "ZzTestNobody").GetByExpiredAsync())
                .Select(s => s.Id).ToList();

            everything.Should().Contain([caseA, caseB]);
            forTenantA.Should().Contain(caseA).And.NotContain(caseB);
            forUnknownUser.Should().BeEmpty();
            everything.Concat(forTenantA).Should().NotContain([openCase, closedCase]);
        }
    }
}
