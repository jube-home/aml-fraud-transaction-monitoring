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
using Jube.Data.Poco;
using Jube.Data.Query.GetNextAskJoobyBenchmarkInstanceQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Xunit;

namespace Jube.Test.Repository.AskJooby
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AskJoobyBenchmarkInstanceRepositoryTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private int profileId;

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            profileId = await dbContext.InsertWithInt32IdentityAsync(new AskJoobyModelProfile
            {
                Guid = Guid.NewGuid(),
                Name = $"{DatabaseFixture.Prefix}Profile{Guid.NewGuid():N}",
                Endpoint = "https://example.invalid/v1",
                Model = "test-model",
                MemoryTierId = (short)AskJoobyModelMemoryTier.Hosted,
                CreatedUser = DatabaseFixture.Prefix,
                CreatedDate = DateTime.UtcNow
            });
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await ClearInstancesAsync(dbContext);
            await dbContext.AskJoobyModelProfile.Where(w => w.Id == profileId).DeleteAsync();
        }

        private async Task ClearInstancesAsync(Data.Context.DbContext dbContext)
        {
            var ids = dbContext.AskJoobyBenchmarkInstance.Where(w => w.AskJoobyModelProfileId == profileId)
                .Select(s => s.Id);

            await dbContext.AskJoobyBenchmarkProbeResult.Where(w => ids.Contains(w.AskJoobyBenchmarkInstanceId))
                .DeleteAsync();
            await dbContext.AskJoobyBenchmarkAskResult.Where(w => ids.Contains(w.AskJoobyBenchmarkInstanceId))
                .DeleteAsync();
            await dbContext.AskJoobyBenchmarkInstance.Where(w => w.AskJoobyModelProfileId == profileId).DeleteAsync();
        }

        private AskJoobyBenchmarkInstance NewInstance()
        {
            return new AskJoobyBenchmarkInstance
            {
                AskJoobyModelProfileId = profileId,
                KindId = (short)AskJoobyBenchmarkKind.Compatibility,
                Model = "test-model",
                EndpointHost = "example.invalid",
                MaxAsks = 10,
                MaxTokens = 1000,
                EgressConfirmedUser = DatabaseFixture.Prefix,
                EgressConfirmedDate = DateTime.UtcNow
            };
        }

        [Fact]
        public async Task InsertAsyncStartsPendingWithAGuidAndTheCreatingUserAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var repository = new AskJoobyBenchmarkInstanceRepository(dbContext);

            var inserted = await repository.InsertAsync(NewInstance(), DatabaseFixture.Prefix);

            inserted.Id.Should().BeGreaterThan(0);
            inserted.Guid.Should().NotBeEmpty();
            var persisted = await repository.GetByGuidAsync(inserted.Guid);
            persisted.StatusId.Should().Be((short)AskJoobyBenchmarkStatus.Pending);
            persisted.CreatedUser.Should().Be(DatabaseFixture.Prefix);
        }

        [Fact]
        public async Task ClaimTakesTheOldestPendingOnlyWhenNoneIsRunningAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await ClearInstancesAsync(dbContext);
            var repository = new AskJoobyBenchmarkInstanceRepository(dbContext);
            var first = await repository.InsertAsync(NewInstance(), DatabaseFixture.Prefix);
            await repository.InsertAsync(NewInstance(), DatabaseFixture.Prefix);

            var claimed = await new GetNextAskJoobyBenchmarkInstanceQuery(dbContext, "node-a").ExecuteAsync();

            claimed.Should().NotBeNull();
            claimed.Id.Should().Be(first.Id);
            (await new GetNextAskJoobyBenchmarkInstanceQuery(dbContext, "node-b").ExecuteAsync()).Should().BeNull();
        }

        [Fact]
        public async Task PendingRowCanBeCancelledAndARunningRowOnlyHasCancelRequestedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var repository = new AskJoobyBenchmarkInstanceRepository(dbContext);
            var pending = await repository.InsertAsync(NewInstance(), DatabaseFixture.Prefix);
            var running = await repository.InsertAsync(NewInstance(), DatabaseFixture.Prefix);

            (await repository.UpdatePendingToCancelledAsync(pending.Guid)).Should().Be(1);
            (await repository.UpdateRunningCancelRequestedAsync(pending.Guid)).Should().Be(0);
            (await repository.GetByIdAsync(pending.Id)).StatusId.Should().Be((short)AskJoobyBenchmarkStatus.Cancelled);

            (await repository.UpdatePendingToRunningAsync(running.Id, "node")).Should().Be(1);
            (await repository.UpdatePendingToCancelledAsync(running.Guid)).Should().Be(0);
            (await repository.IsCancelRequestedAsync(running.Id)).Should().BeFalse();
            (await repository.UpdateRunningCancelRequestedAsync(running.Guid)).Should().Be(1);
            (await repository.IsCancelRequestedAsync(running.Id)).Should().BeTrue();
        }

        [Fact]
        public async Task HeartbeatAndProgressApplyOnlyWhileRunningAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var repository = new AskJoobyBenchmarkInstanceRepository(dbContext);
            var row = await repository.InsertAsync(NewInstance(), DatabaseFixture.Prefix);

            (await repository.UpdateHeartbeatAsync(row.Id)).Should().Be(0);
            (await repository.UpdateProgressAsync(row.Id, 0.5, 1, 1, 0, 0, 0, 0, 10, 20)).Should().Be(0);

            await repository.UpdatePendingToRunningAsync(row.Id, "node");

            (await repository.UpdateHeartbeatAsync(row.Id)).Should().Be(1);
            (await repository.UpdateProgressAsync(row.Id, 0.5, 1, 1, 0, 0, 0, 0, 10, 20)).Should().Be(1);
            var persisted = await repository.GetByIdAsync(row.Id);
            persisted.Progress.Should().Be(0.5);
            persisted.InputTokens.Should().Be(10);
            persisted.OutputTokens.Should().Be(20);
        }

        [Fact]
        public async Task StaleRunningRowIsFailedAndAShutdownRowReturnsToPendingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var repository = new AskJoobyBenchmarkInstanceRepository(dbContext);
            var stale = await repository.InsertAsync(NewInstance(), DatabaseFixture.Prefix);
            var shutdown = await repository.InsertAsync(NewInstance(), DatabaseFixture.Prefix);
            await repository.UpdatePendingToRunningAsync(stale.Id, "node");
            await repository.UpdatePendingToRunningAsync(shutdown.Id, "node");

            (await repository.UpdateRunningToPendingAsync(shutdown.Id)).Should().Be(1);
            (await repository.GetByIdAsync(shutdown.Id)).StatusId.Should().Be((short)AskJoobyBenchmarkStatus.Pending);

            await repository.UpdateStaleToFailedAsync(DateTime.UtcNow.AddMinutes(1));

            var persisted = await repository.GetByIdAsync(stale.Id);
            persisted.StatusId.Should().Be((short)AskJoobyBenchmarkStatus.Failed);
            persisted.StopCauseId.Should().Be((short)AskJoobyBenchmarkStopCause.Stale);
            persisted.ErrorCodeId.Should().Be((short)AskJoobyBenchmarkError.Stale);
        }

        [Fact]
        public async Task LogicalDeleteIsRefusedWhileActiveAndAppliesOnceFinishedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var repository = new AskJoobyBenchmarkInstanceRepository(dbContext);
            var row = await repository.InsertAsync(NewInstance(), DatabaseFixture.Prefix);

            (await repository.DeleteAsync(row.Guid, DatabaseFixture.Prefix)).Should().Be(0);

            await repository.UpdatePendingToRunningAsync(row.Id, "node");
            (await repository.DeleteAsync(row.Guid, DatabaseFixture.Prefix)).Should().Be(0);

            await repository.UpdateCompletedAsync(row.Id, AskJoobyBenchmarkStatus.Succeeded,
                AskJoobyBenchmarkStopCause.Completed, null);

            (await repository.DeleteAsync(row.Guid, DatabaseFixture.Prefix)).Should().Be(1);
            (await repository.GetByGuidAsync(row.Guid)).Should().BeNull();
        }
    }
}