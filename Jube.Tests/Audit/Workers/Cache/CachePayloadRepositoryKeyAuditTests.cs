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
using Jube.Cache.Resp;
using Jube.Dictionary;
using Jube.Extensions;
using Jube.Test.Infrastructure;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Audit.Workers.Cache
{
    [Trait("Category", "Unit")]
    [Collection("JubeCache")]
    public sealed class CachePayloadRepositoryKeyAuditTests
    {
        private static readonly Jube.ResilientRespConnection.RespConnectionHolder inertMultiplexer =
            new(ConnectionMultiplexer.Connect("127.0.0.1:59999,abortConnect=false,connectTimeout=100,connectRetry=0"));

        [Fact]
        public async Task APayloadIsJournalledUnderTheMasterKeysAndItsBodyIsAStringKeyPerPayloadAsync()
        {
            var db = new FakeHybridResilientRespDatabase();
            using var repository = new CachePayloadRepository(inertMultiplexer, db, () => "unused", TestLog.NoOp,
                false, true, 10_000_000, false, false, false, TimeSpan.FromHours(1), false);
            const int tenant = 7;
            var model = Guid.NewGuid();
            var entry = Guid.NewGuid();
            var referenceDate = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            var payload = new DictionaryNoBoxing<int>();
            payload.Add(1, "A1");

            await repository.InsertAsync(tenant, model, payload, referenceDate, entry);
            await repository.InsertPayloadJournalAndLedgerAsync(tenant, model, "AccountId", "A1", referenceDate, entry);

            var journal = await db.SortedSetRangeByRankWithScoresAsync($"Journal:{tenant}:{model:N}:AccountId:A1");
            journal.Should().ContainSingle().Which.Element.ToString().Should().Be(entry.ToString("N"));
            journal[0].Score.Should().Be(referenceDate.ToUnixTimeMilliSeconds());
            (await db.SetMembersAsync($"PayloadJournal:{tenant}:{model:N}:{entry:N}")).Should().ContainSingle()
                .Which.ToString().Should().Be("AccountId:A1");
            (await db.StringGetAsync($"Payload:{tenant}:{model:N}:{entry:N}")).HasValue.Should().BeTrue();
            (await db.KeyExistsAsync($"Payload:{tenant}:{model:N}")).Should().BeFalse();
        }
    }
}
