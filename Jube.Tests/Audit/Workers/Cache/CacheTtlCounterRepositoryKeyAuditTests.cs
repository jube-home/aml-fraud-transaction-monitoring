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
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Workers.Cache
{
    [Trait("Category", "Unit")]
    [Collection("JubeCache")]
    public sealed class CacheTtlCounterRepositoryKeyAuditTests
    {
        private static readonly Guid model = Guid.Parse("11112222-3333-4444-5555-666677778888");
        private static readonly Guid counter = Guid.Parse("aaaabbbb-cccc-dddd-eeee-ffff00001111");

        [Fact]
        public async Task TheCounterIsKeptUnderTheMasterKeyAndFieldAndNetsIncrementsAgainstDecrementsAsync()
        {
            var database = new FakeHybridResilientRespDatabase();
            var repository = new CacheTtlCounterRepository(database, TestLog.NoOp);
            var when = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);

            await repository.IncrementTtlCounterCacheAsync(7, model, "AccountId", "A1", counter, 1, when);
            await repository.IncrementTtlCounterCacheAsync(7, model, "AccountId", "A1", counter, 1, when);
            await repository.DecrementTtlCounterCacheAsync(7, model, counter, "AccountId", "A1", 1);

            var raw = await database.HashGetAsync(
                "TtlCounter:7:11112222333344445555666677778888:aaaabbbbccccddddeeeeffff00001111:AccountId", "A1");
            ((double)raw).Should().Be(1);
            (await repository.GetByNameDataNameDataValueAsync(7, model, counter, "AccountId", "A1")).Should().Be(1);
        }

        [Fact]
        public async Task ADataValueNeverCountedReadsAsZeroAsync()
        {
            var repository = new CacheTtlCounterRepository(new FakeHybridResilientRespDatabase(), TestLog.NoOp);

            (await repository.GetByNameDataNameDataValueAsync(7, model, counter, "AccountId", "never")).Should()
                .Be(0);
        }

        [Fact]
        public async Task ADecrementToZeroOrBelowRemovesTheFieldAndReturnsZeroAsync()
        {
            var database = new FakeHybridResilientRespDatabase();
            var repository = new CacheTtlCounterRepository(database, TestLog.NoOp);
            await repository.IncrementTtlCounterCacheAsync(7, model, "AccountId", "A1", counter, 1, DateTime.UtcNow);

            var after = await repository.DecrementTtlCounterCacheAsync(7, model, counter, "AccountId", "A1", 1);

            after.Should().Be(0);
            var raw = await database.HashGetAsync(
                "TtlCounter:7:11112222333344445555666677778888:aaaabbbbccccddddeeeeffff00001111:AccountId", "A1");
            raw.HasValue.Should().BeFalse();
        }

        [Fact]
        public async Task AFailedReadIsLoggedAsAnErrorAndReadsAsZeroSoARuleDoesNotThrowAsync()
        {
            var database = new FakeHybridResilientRespDatabase();
            var log = new TestLog();
            var repository = new CacheTtlCounterRepository(database, log);
            await repository.IncrementTtlCounterCacheAsync(7, model, "AccountId", "A1", counter, 5, DateTime.UtcNow);
            database.ThrowOnMethod = "HashGetAsync";

            var value = await repository.GetByNameDataNameDataValueAsync(7, model, counter, "AccountId", "A1");

            value.Should().Be(0);
            log.Entries.Count(e => e.Level == "ERROR").Should().Be(1);
        }
    }
}
