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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Helpers;
using Jube.Data.Helpers.Exceptions;
using Jube.Data.Poco;
using Jube.Test.Audit.Features.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Audit.Features.ModelServices
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class OptimisticConcurrencyClaimTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly ModelServiceHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        private async Task<int> NewModelIdAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var parent = await harness.CreateParentAsync(dbContext, fx.Seed.UserWithPermission);

            return parent.Id;
        }

        private async Task<int> StoredVersionAsync(int id)
        {
            await using var dbContext = fx.GetDbContext();

            return await ModelServiceHarness.ScalarAsync(dbContext,
                $"select \"Version\" from \"EntityAnalysisModel\" where \"Id\" = {id}");
        }

        private async Task ClaimAndCommitAsync(int id, int? supplied, int? current)
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.BeginTransactionAsync(CancellationToken.None);
            await OptimisticConcurrency.ClaimAsync<EntityAnalysisModel>(dbContext, id, supplied, current,
                CancellationToken.None);
            await dbContext.CommitTransactionAsync(CancellationToken.None);
        }

        [Fact]
        public async Task AClaimFromTheCurrentVersionWinsOnceAndASecondClaimFromTheSameVersionConflictsAsync()
        {
            var id = await NewModelIdAsync();

            await ClaimAndCommitAsync(id, 1, 1);

            (await StoredVersionAsync(id)).Should().Be(2);

            var act = () => ClaimAndCommitAsync(id, 1, 1);

            var thrown = (await act.Should().ThrowAsync<VersionConflictException>()).Which;
            thrown.SuppliedVersion.Should().Be(1);
            thrown.CurrentVersion.Should().Be(2);
            (await StoredVersionAsync(id)).Should().Be(2);
        }

        [Fact]
        public async Task AClaimWithNoVersionExpectsTheStoredVersionItWasGivenAsync()
        {
            var id = await NewModelIdAsync();

            await ClaimAndCommitAsync(id, null, 1);

            (await StoredVersionAsync(id)).Should().Be(2);

            var act = () => ClaimAndCommitAsync(id, 0, 1);

            var thrown = (await act.Should().ThrowAsync<VersionConflictException>()).Which;
            thrown.SuppliedVersion.Should().Be(1);
            thrown.CurrentVersion.Should().Be(2);
        }

        [Fact]
        public async Task AClaimOutsideATransactionIsRefusedAndChangesNothingAsync()
        {
            var id = await NewModelIdAsync();
            await using var dbContext = fx.GetDbContext();

            // ReSharper disable once AccessToDisposedClosure
            var act = () => OptimisticConcurrency.ClaimAsync<EntityAnalysisModel>(dbContext, id, 1, 1,
                CancellationToken.None);

            await act.Should().ThrowAsync<InvalidOperationException>();
            (await StoredVersionAsync(id)).Should().Be(1);
        }

        [Fact]
        public async Task AConcurrentClaimFromTheSameVersionWaitsForTheWinnerAndThenConflictsAsync()
        {
            var id = await NewModelIdAsync();

            await using var winner = fx.GetDbContext();
            await using var loser = fx.GetDbContext();
            await winner.BeginTransactionAsync(CancellationToken.None);
            await loser.BeginTransactionAsync(CancellationToken.None);

            await OptimisticConcurrency.ClaimAsync<EntityAnalysisModel>(winner, id, 1, 1, CancellationToken.None);

            var blocked = Task.Run(() =>
                // ReSharper disable once AccessToDisposedClosure
                OptimisticConcurrency.ClaimAsync<EntityAnalysisModel>(loser, id, 1, 1, CancellationToken.None));

            await Task.Delay(TimeSpan.FromMilliseconds(500));
            blocked.IsCompleted.Should().BeFalse();

            await winner.CommitTransactionAsync(CancellationToken.None);

#pragma warning disable VSTHRD003
            var act = () => blocked;
#pragma warning restore VSTHRD003

            var thrown = (await act.Should().ThrowAsync<VersionConflictException>()).Which;
            thrown.CurrentVersion.Should().Be(2);
            await loser.RollbackTransactionAsync(CancellationToken.None);
            (await StoredVersionAsync(id)).Should().Be(2);
        }
    }
}