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
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Service.Query.RagCorpusSync
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RagHashRepositoryTests(DatabaseFixture fx)
    {
        private static RagHash Row(string sha, RagCorpusSyncStatus status)
        {
            return new RagHash
            {
                Guid = Guid.NewGuid(), HostName = "host", Sha256 = sha, StatusId = (short)status,
                StartedDate = DateTime.UtcNow, UpdatedDate = DateTime.UtcNow
            };
        }

        [Fact]
        public async Task TheLatestAppliedRowIsReturnedWhenLaterRowsFailedOrAreStillRunningAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await using var dbContext = scenario.Context();
            var repository = new RagHashRepository(dbContext);

            await repository.InsertAsync(Row("a", RagCorpusSyncStatus.Applied));
            var applied = await repository.InsertAsync(Row("b", RagCorpusSyncStatus.Applied));
            await repository.InsertAsync(Row("c", RagCorpusSyncStatus.Failed));
            var running = await repository.InsertAsync(Row("d", RagCorpusSyncStatus.Running));

            (await repository.GetLatestAppliedAsync()).Id.Should().Be(applied.Id);
            (await repository.GetLatestAsync()).Id.Should().Be(running.Id);
        }

        [Fact]
        public async Task NoAppliedRowIsReturnedWhenNothingHasBeenAppliedAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await using var dbContext = scenario.Context();
            var repository = new RagHashRepository(dbContext);

            await repository.InsertAsync(Row("a", RagCorpusSyncStatus.Failed));

            (await repository.GetLatestAppliedAsync()).Should().BeNull();
            (await repository.AnyAppliedAsync("a")).Should().BeFalse();
        }

        [Fact]
        public async Task ALogicallyDeletedRowIsNeverReturnedAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await using var dbContext = scenario.Context();
            var repository = new RagHashRepository(dbContext);

            var row = await repository.InsertAsync(Row("a", RagCorpusSyncStatus.Applied));

            await scenario.NonQueryAsync(
                $"""UPDATE "{scenario.Schema}"."RagHash" SET "Deleted" = 1 WHERE "Id" = {row.Id}""");

            (await repository.GetLatestAppliedAsync()).Should().BeNull();
            (await repository.GetLatestAsync()).Should().BeNull();
            (await repository.AnyAppliedAsync("a")).Should().BeFalse();
        }

        [Fact]
        public async Task ProgressIsWrittenOnlyWhileTheRunIsRunningAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await using var dbContext = scenario.Context();
            var repository = new RagHashRepository(dbContext);

            var row = await repository.InsertAsync(Row("a", RagCorpusSyncStatus.Running));

            row.InsertedCount = 7;
            (await repository.UpdateProgressAsync(row, DateTime.UtcNow)).Should().Be(1);

            (await repository.UpdateToAppliedAsync(row, DateTime.UtcNow)).Should().Be(1);

            row.InsertedCount = 9;
            (await repository.UpdateProgressAsync(row, DateTime.UtcNow)).Should().Be(0);
            (await repository.UpdateToFailedAsync(row, RagCorpusSyncFailure.Cancelled, DateTime.UtcNow)).Should().Be(0);
            (await repository.GetLatestAppliedAsync()).InsertedCount.Should().Be(7);
        }
    }
}