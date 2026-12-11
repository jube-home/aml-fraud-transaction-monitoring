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
using Jube.Data.Query.GetRagBuildStampQuery;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Service.Query.RagCorpusSync
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RagHashLatestStateTests(DatabaseFixture fx)
    {
        private static RagHash Run(string sha, RagCorpusSyncStatus status, byte deleted = 0, int pending = 0)
        {
            var now = DateTime.UtcNow;

            return new RagHash
            {
                Guid = Guid.NewGuid(), HostName = "test-host", Sha256 = sha, StatusId = (short)status,
                StartedDate = now, UpdatedDate = now, PendingCount = pending, Deleted = deleted
            };
        }

        private static string Sha(char c)
        {
            return new string(c, 64);
        }

        [Fact]
        public async Task TheLatestRunningOrAppliedRowIgnoresFailedAndDeletedRowsAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await using var dbContext = scenario.Context();
            var repository = new RagHashRepository(dbContext);

            (await repository.GetLatestRunningOrAppliedAsync()).Should().BeNull();

            await repository.InsertAsync(Run(Sha('a'), RagCorpusSyncStatus.Failed));

            (await repository.GetLatestRunningOrAppliedAsync()).Should().BeNull();

            var applied = await repository.InsertAsync(Run(Sha('b'), RagCorpusSyncStatus.Applied, pending: 7));
            await repository.InsertAsync(Run(Sha('c'), RagCorpusSyncStatus.Failed));
            await repository.InsertAsync(Run(Sha('d'), RagCorpusSyncStatus.Running, deleted: 1));

            var latest = await repository.GetLatestRunningOrAppliedAsync();

            latest.Id.Should().Be(applied.Id);
            latest.PendingCount.Should().Be(7);

            var running = await repository.InsertAsync(Run(Sha('e'), RagCorpusSyncStatus.Running));

            (await repository.GetLatestRunningOrAppliedAsync()).Id.Should().Be(running.Id);
        }

        [Fact]
        public async Task TheGoldenStampIsNoneWhenNothingIsAppliedAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await using var dbContext = scenario.Context();

            await new RagHashRepository(dbContext).InsertAsync(Run(Sha('a'), RagCorpusSyncStatus.Running));

            (await StampAsync(dbContext)).Should().Be("rag-none");
        }

        [Fact]
        public async Task TheGoldenStampIsTheLeadingTwelveCharactersOfTheLatestAppliedDirectoryDigestAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await using var dbContext = scenario.Context();
            var repository = new RagHashRepository(dbContext);

            await repository.InsertAsync(Run("1234567890abcdef" + new string('0', 48), RagCorpusSyncStatus.Applied));
            await repository.InsertAsync(Run(Sha('f'), RagCorpusSyncStatus.Failed));
            await repository.InsertAsync(Run(Sha('9'), RagCorpusSyncStatus.Running));

            (await StampAsync(dbContext)).Should().Be("rag-1234567890ab");

            await repository.InsertAsync(Run("fedcba0987654321" + new string('1', 48), RagCorpusSyncStatus.Applied));

            (await StampAsync(dbContext)).Should().Be("rag-fedcba098765");
        }

        [Fact]
        public async Task TheGoldenStampIsTheSameForEveryInstallationOfOneCorpusAsync()
        {
            await using var first = await RagCorpusSyncScenario.CreateAsync(fx);
            await using var second = await RagCorpusSyncScenario.CreateAsync(fx);

            foreach (var scenario in new[] { first, second })
            {
                await using var dbContext = scenario.Context();
                await new RagHashRepository(dbContext).InsertAsync(Run(Sha('a'), RagCorpusSyncStatus.Applied));
            }

            await using var firstContext = first.Context();
            await using var secondContext = second.Context();

            (await StampAsync(firstContext)).Should().Be(await StampAsync(secondContext));
        }

        private static async Task<string> StampAsync(Jube.Data.Context.DbContext dbContext)
        {
            return (await new GetRagBuildStampQuery(dbContext).ExecuteAsync()).Stamp;
        }
    }
}
