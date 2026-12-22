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
using FluentAssertions;
using Jube.DynamicEnvironment;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Platform.DynamicEnvironment
{
    [Trait("Category", "Unit")]
    public sealed class MasterRedisSettingNamesAuditTests
    {
        public static TheoryData<string, string> MasterNames() => new()
        {
            { "RedisConnectionString", "localhost" },
            { "RedisSentinelConnectTimeout", "2000" },
            { "RedisSentinelSyncTimeout", "2000" },
            { "RedisSentinelConnectRetry", "1" },
            { "RedisReconnectRetryBaseDelay", "100" },
            { "RedisReconnectRetryMaxDelay", "3000" },
            { "RedisBacklogFailFast", "False" },
            { "RedisCommandFlag", "0" },
            { "RedisMessagePackCompression", "True" },
            { "RedisStorePayloadCountsAndBytes", "False" },
            { "RedisPublishSubscribeEvents", "False" },
            { "RedisBackplane", "True" },
            { "DataProtectionRedisBackplane", "True" },
            { "RedisHsetOffloadToPostgres", "False" }
        };

        [Theory]
        [MemberData(nameof(MasterNames))]
        public void TheRespNamedSettingKeepsTheDefaultOfTheMasterRedisName(string masterName, string masterDefault)
        {
            var environment = TestDynamicEnvironment.Create(applyHostDefaults: false);
            var current = LegacyRespSettingAliases.CurrentName(masterName);

            current.Should().NotBeNull();
            environment.AppSettings(current!).Should().Be(masterDefault);
            environment.AppSettings(masterName).Should().Be(masterDefault);
        }

        [Theory]
        [MemberData(nameof(MasterNames))]
        public void AMasterRedisNamedOverrideStillConfiguresTheRespNamedSetting(string masterName,
            string masterDefault)
        {
            _ = masterDefault;

            var environment = TestDynamicEnvironment.Create(
                new Dictionary<string, string> { [masterName] = "zz-legacy" }, false);

            environment.AppSettings(LegacyRespSettingAliases.CurrentName(masterName)!).Should().Be("zz-legacy");
        }

        [Fact]
        public void TheAliasTableHoldsExactlyTheFourteenMasterNames()
        {
            LegacyRespSettingAliases.Names.Should().HaveCount(14);
            LegacyRespSettingAliases.Names.Keys.Should()
                .OnlyContain(k => k.Contains("Redis", StringComparison.Ordinal));
        }
    }
}