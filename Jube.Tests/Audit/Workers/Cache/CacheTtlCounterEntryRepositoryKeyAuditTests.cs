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
    public sealed class CacheTtlCounterEntryRepositoryKeyAuditTests
    {
        private const string EntryKey =
            "TtlCounterEntry:7:11112222333344445555666677778888:aaaabbbbccccddddeeeeffff00001111:AccountId:A1";

        private const string ExpiryKey =
            "TtlCounterEntryExpiry:7:11112222333344445555666677778888:aaaabbbbccccddddeeeeffff00001111:AccountId";

        private static readonly Guid model = Guid.Parse("11112222-3333-4444-5555-666677778888");
        private static readonly Guid counter = Guid.Parse("aaaabbbb-cccc-dddd-eeee-ffff00001111");
        private static readonly DateTime first = new(2024, 1, 2, 3, 4, 0, DateTimeKind.Utc);
        private static readonly DateTime second = new(2024, 1, 2, 3, 5, 0, DateTimeKind.Utc);

        [Fact]
        public async Task EachEntryIsAFieldPerReferenceDateTimestampAndIsIndexedForExpiryUnderTheMasterKeysAsync()
        {
            var database = new FakeHybridResilientRespDatabase();
            var repository = new CacheTtlCounterEntryRepository(database, TestLog.NoOp);

            await repository.UpsertAsync(7, model, "AccountId", "A1", counter, first, 1);
            await repository.UpsertAsync(7, model, "AccountId", "A1", counter, second, 2);

            var firstField = await database.HashGetAsync(EntryKey, first.ToUnixTimeMilliSeconds().ToString());
            var secondField = await database.HashGetAsync(EntryKey, second.ToUnixTimeMilliSeconds().ToString());
            ((double)firstField).Should().Be(1);
            ((double)secondField).Should().Be(2);
            var index = await database.SortedSetRangeByRankWithScoresAsync(ExpiryKey);
            index.Select(e => (string?)e.Element).Should().Equal(
                $"{first.ToUnixTimeMilliSeconds()}:A1", $"{second.ToUnixTimeMilliSeconds()}:A1");
            index.Select(e => e.Score).Should().Equal(first.ToUnixTimeMilliSeconds(),
                second.ToUnixTimeMilliSeconds());
        }

        [Fact]
        public async Task TheAggregationSumsTheWindowAndADeletedEntryLeavesItAsync()
        {
            var database = new FakeHybridResilientRespDatabase();
            var repository = new CacheTtlCounterEntryRepository(database, TestLog.NoOp);
            await repository.UpsertAsync(7, model, "AccountId", "A1", counter, first, 1);
            await repository.UpsertAsync(7, model, "AccountId", "A1", counter, second, 2);

            var both = await repository.GetAggregationPreferReplicaAsync(7, model, counter, "AccountId", "A1",
                first, second);
            await repository.DeleteAsync(7, model, counter, "AccountId", "A1", first);
            var afterDelete = await repository.GetAggregationPreferReplicaAsync(7, model, counter, "AccountId", "A1",
                first, second);

            both.Should().Be(3);
            afterDelete.Should().Be(2);
            (await database.SortedSetRangeByRankWithScoresAsync(ExpiryKey)).Should().ContainSingle();
        }

        [Fact]
        public async Task TheAggregationExcludesEntriesOutsideTheWindowAsync()
        {
            var database = new FakeHybridResilientRespDatabase();
            var repository = new CacheTtlCounterEntryRepository(database, TestLog.NoOp);
            await repository.UpsertAsync(7, model, "AccountId", "A1", counter, first, 1);
            await repository.UpsertAsync(7, model, "AccountId", "A1", counter, second, 2);

            var onlySecond = await repository.GetAggregationPreferReplicaAsync(7, model, counter, "AccountId", "A1",
                first.AddSeconds(1), second.AddMinutes(1));

            onlySecond.Should().Be(2);
        }
    }
}
