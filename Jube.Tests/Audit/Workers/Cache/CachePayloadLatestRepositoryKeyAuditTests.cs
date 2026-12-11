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
using Jube.Cache.Resp;
using Jube.Extensions;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Workers.Cache
{
    [Trait("Category", "Unit")]
    [Collection("JubeCache")]
    public sealed class CachePayloadLatestRepositoryKeyAuditTests
    {
        private const string LatestKey = "PayloadLatest:7:11112222333344445555666677778888:AccountId";
        private const string ReferenceDateKey = "ReferenceDateLatest:7:11112222333344445555666677778888:AccountId";
        private const string ReferenceDateIndexKey = "ReferenceDateLatest:7:11112222333344445555666677778888";

        private static readonly Guid model = Guid.Parse("11112222-3333-4444-5555-666677778888");
        private static readonly DateTime first = new(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        private static CachePayloadLatestRepository Repository(FakeHybridResilientRespDatabase database) =>
            new("Host=unused", database, TestLog.NoOp);

        [Fact]
        public async Task TheLatestEntryIsStoredUnderTheMasterHashSortedSetAndIndexKeysAsync()
        {
            var database = new FakeHybridResilientRespDatabase();
            var repository = Repository(database);

            await repository.UpsertAsync(7, model, first, Guid.NewGuid(), "AccountId", "A1");
            await repository.UpsertAsync(7, model, first.AddHours(1), Guid.NewGuid(), "AccountId", "A2");

            (await database.HashGetAsync(LatestKey, "A1")).HasValue.Should().BeTrue();
            (await database.HashGetAsync(LatestKey, "A2")).HasValue.Should().BeTrue();
            var scored = await database.SortedSetRangeByRankWithScoresAsync(ReferenceDateKey);
            scored.Select(e => (string?)e.Element).Should().Equal("A1", "A2");
            scored.Select(e => e.Score).Should().Equal(first.ToUnixTimeMilliSeconds(),
                first.AddHours(1).ToUnixTimeMilliSeconds());
            ((double)await database.HashGetAsync(ReferenceDateIndexKey, "AccountId")).Should()
                .Be(first.AddHours(1).ToUnixTimeMilliSeconds());
        }

        [Fact]
        public async Task TheDistinctKeysAreFilteredByWhenTheyWereLastUpdatedAsync()
        {
            var database = new FakeHybridResilientRespDatabase();
            var repository = Repository(database);
            await repository.UpsertAsync(7, model, first, Guid.NewGuid(), "AccountId", "A1");
            await repository.UpsertAsync(7, model, first.AddHours(1), Guid.NewGuid(), "AccountId", "A2");

            var all = await repository.GetDistinctKeysPreferReplicaAsync(7, model, "AccountId");
            var updatedBeforeNextHour = await repository.GetDistinctKeysPreferReplicaAsync(7, model, "AccountId",
                DateTime.UtcNow.AddHours(1));
            var updatedBeforeThePast = await repository.GetDistinctKeysPreferReplicaAsync(7, model, "AccountId",
                DateTime.UtcNow.AddHours(-1));

            all.OrderBy(v => v, StringComparer.Ordinal).Should().Equal("A1", "A2");
            updatedBeforeNextHour.OrderBy(v => v, StringComparer.Ordinal).Should().Equal("A1", "A2");
            updatedBeforeThePast.Should().BeEmpty();
        }

        [Fact]
        public async Task AnotherTenantSeesNoDistinctKeysAsync()
        {
            var database = new FakeHybridResilientRespDatabase();
            var repository = Repository(database);
            await repository.UpsertAsync(7, model, first, Guid.NewGuid(), "AccountId", "A1");

            (await repository.GetDistinctKeysPreferReplicaAsync(8, model, "AccountId")).Should().BeEmpty();
        }
    }
}
