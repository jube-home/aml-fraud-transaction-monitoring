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
    public sealed class CaseRepositoryLockTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly CaseHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        [Fact]
        public async Task ACaseThatHasNeverBeenLockedCanBeClaimedOnceBecauseNullIsComparedAsNullAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithPermission;
            var (workflowGuid, statusGuid, modelId) = await harness.CreateWorkflowWithRoleAsync(dbContext, user);
            var created = await harness.CreateCaseAsync(dbContext, user, workflowGuid, statusGuid, modelId);
            await dbContext.Case.Where(w => w.Id == created.Id)
                .Set(s => s.Locked, (byte?)null).Set(s => s.LockedUser, (string?)null).UpdateAsync();
            var repository = new CaseRepository(dbContext);

            var first = await repository.UpdateLockAsync(created.Id, null, null, 1, "ZzTestA", DateTime.UtcNow);
            var second = await repository.UpdateLockAsync(created.Id, null, null, 1, "ZzTestB", DateTime.UtcNow);

            first.Should().Be(1);
            second.Should().Be(0);
            var row = await dbContext.Case.FirstAsync(w => w.Id == created.Id);
            row.Locked.Should().Be(1);
            row.LockedUser.Should().Be("ZzTestA");
        }
    }
}
