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
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Workers.Cache
{
    [Trait("Category", "Unit")]
    [Collection("JubeCache")]
    public sealed class CacheAbstractionRepositoryKeyAuditTests
    {
        private static readonly Guid model = Guid.Parse("11112222-3333-4444-5555-666677778888");

        [Fact]
        public async Task AnAbstractionIsStoredUnderTheKeyAndFieldLayoutOfMasterAsync()
        {
            var database = new FakeHybridResilientRespDatabase();
            var repository = new CacheAbstractionRepository(database, TestLog.NoOp);

            await repository.UpsertAsync(7, model, "AccountId", "A:1 x", "ZzTestRule", 2.5);

            var stored = await database.HashGetAsync("Abstraction:7:11112222333344445555666677778888:AccountId:A:1 x",
                "ZzTestRule");
            ((double)stored).Should().Be(2.5);
        }

        [Fact]
        public async Task AStoredAbstractionIsReadBackAndAnUnwrittenNameReadsAsNullAsync()
        {
            var database = new FakeHybridResilientRespDatabase();
            var repository = new CacheAbstractionRepository(database, TestLog.NoOp);
            await repository.UpsertAsync(7, model, "AccountId", "A:1 x", "ZzTestRule", 2.5);

            var found = await repository.GetPreferReplicaAsync(7, model, "ZzTestRule", "AccountId", "A:1 x");
            var missing = await repository.GetPreferReplicaAsync(7, model, "ZzTestOther", "AccountId", "A:1 x");

            found.Should().Be(2.5);
            missing.Should().BeNull();
        }

        [Fact]
        public async Task ADeletedAbstractionReadsAsNullAsync()
        {
            var database = new FakeHybridResilientRespDatabase();
            var repository = new CacheAbstractionRepository(database, TestLog.NoOp);
            await repository.UpsertAsync(7, model, "AccountId", "A:1 x", "ZzTestRule", 2.5);

            await repository.DeleteAsync(7, model, "AccountId", "A:1 x", "ZzTestRule");

            (await repository.GetPreferReplicaAsync(7, model, "ZzTestRule", "AccountId", "A:1 x")).Should().BeNull();
        }

        [Fact]
        public async Task AnAbstractionOfAnotherTenantIsNotReadAsync()
        {
            var database = new FakeHybridResilientRespDatabase();
            var repository = new CacheAbstractionRepository(database, TestLog.NoOp);
            await repository.UpsertAsync(7, model, "AccountId", "A:1 x", "ZzTestRule", 2.5);

            (await repository.GetPreferReplicaAsync(8, model, "ZzTestRule", "AccountId", "A:1 x")).Should().BeNull();
        }
    }
}
