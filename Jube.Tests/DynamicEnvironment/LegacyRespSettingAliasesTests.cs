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

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.DynamicEnvironment;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.DynamicEnvironment
{
    [Collection("EvalExpressionRegistry")]
    [Trait("Category", "Unit")]
    public class LegacyRespSettingAliasesTests
    {
        public static IEnumerable<object[]> LegacyNames()
        {
            return LegacyRespSettingAliases.Names.Select(pair => new object[] { pair.Key, pair.Value });
        }

        [Fact]
        public void ThereAreFourteenAliasesAndEveryReplacementIsARealSetting()
        {
            LegacyRespSettingAliases.Names.Should().HaveCount(14);

            var environment = TestDynamicEnvironment.Create();

            foreach (var replacement in LegacyRespSettingAliases.Names.Values)
            {
                environment.AppSettings(replacement).Should().NotBeNull(replacement);
            }
        }

        [Theory]
        [MemberData(nameof(LegacyNames))]
        public void AnOldRedisNameStillSetsTheRespSettingAndIsReportedAsDeprecated(string legacyName,
            string currentName)
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                { legacyName, "legacy-value" }
            });

            environment.AppSettings(currentName).Should().Be("legacy-value");
            environment.TryGetExplicit(currentName).Should().Be("legacy-value");
            environment.LegacySettingMessages.Should().ContainSingle()
                .Which.Should().Contain(legacyName).And.Contain(currentName);
        }

        [Fact]
        public void TheNewNameWinsWhenBothAreSetAndTheOldOneIsReportedAsIgnored()
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                { "RedisConnectionString", "old-host" },
                { "RespConnectionString", "new-host" }
            });

            environment.AppSettings("RespConnectionString").Should().Be("new-host");
            environment.LegacySettingMessages.Should().ContainSingle()
                .Which.Should().Contain("ignored").And.Contain("RedisConnectionString");
        }

        [Fact]
        public void NothingIsReportedWhenNoOldNameIsSet()
        {
            TestDynamicEnvironment.Create().LegacySettingMessages.Should().BeEmpty();
        }
    }
}
