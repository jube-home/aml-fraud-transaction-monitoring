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
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.Cache.Resp;
using Jube.Test.Infrastructure;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Cache.Resp
{
    [Trait("Category", "Unit")]
    [Collection("JubeCache")]
    public sealed class RespScanPageSizeTests
    {
        [Fact]
        public async Task TheTtlCounterAggregationScansWithTheConfiguredPageSizeFromAReplicaAsync()
        {
            var fake = new FakeHybridResilientRespDatabase();
            var repository = new CacheTtlCounterEntryRepository(fake, TestLog.NoOp, 1234);

            await repository.GetAggregationPreferReplicaAsync(1, Guid.NewGuid(), Guid.NewGuid(), "AccountId", "555",
                DateTime.UtcNow.AddDays(-1), DateTime.UtcNow);

            fake.HashScanRequests.Should().ContainSingle();
            fake.HashScanRequests.Single().PageSize.Should().Be(1234);
            fake.HashScanRequests.Single().Flags.Should().Be(CommandFlags.PreferReplica);
        }

        [Fact]
        public async Task EveryPayloadLatestScanUsesTheConfiguredPageSizeFromAReplicaAsync()
        {
            var fake = new FakeHybridResilientRespDatabase();
            var repository = new CachePayloadLatestRepository("unused", fake, TestLog.NoOp, 1234);
            var modelGuid = Guid.NewGuid();

            await repository.GetDistinctKeysPreferReplicaAsync(1, modelGuid, "AccountId");
            await repository.GetDistinctKeysPreferReplicaAsync(1, modelGuid, "AccountId", DateTime.UtcNow);
            await repository.GetDistinctKeysPreferReplicaAsync(1, modelGuid, "AccountId",
                DateTime.UtcNow.AddDays(-1), DateTime.UtcNow);
            await repository.DeleteByReferenceDateAsync(1, modelGuid, DateTime.UtcNow, DateTime.UtcNow, 100, []);

            fake.HashScanRequests.Should().HaveCount(4);
            fake.HashScanRequests.Should().OnlyContain(request =>
                request.PageSize == 1234 && request.Flags == CommandFlags.PreferReplica);
        }

        [Theory]
        [InlineData(null, 10000)]
        [InlineData("500", 500)]
        [InlineData("0", 10000)]
        [InlineData("-1", 10000)]
        [InlineData("many", 10000)]
        [InlineData("3000000000", 10000)]
        public void TheSettingIsReadWithADefaultForAnythingThatIsNotAPositiveWholeNumber(string? text, int expected)
        {
            var overrides = new Dictionary<string, string>();

            if (text != null)
            {
                overrides["RespScanPageSize"] = text;
            }

            var environment = TestDynamicEnvironment.Create(overrides);

            RespScanPageSize.Read(environment, TestLog.NoOp).Should().Be(expected);
        }
    }
}
