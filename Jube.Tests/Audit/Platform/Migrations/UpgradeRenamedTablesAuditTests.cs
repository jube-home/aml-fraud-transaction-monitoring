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

using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Platform.Support;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "Service")]
    [Collection(MasterUpgradeCollection.Name)]
    public sealed class UpgradeRenamedTablesAuditTests(MasterUpgradeFixture fixture)
    {
        [Theory]
        [InlineData("RedisMetric")]
        [InlineData("RedisCallCounter")]
        [InlineData("AdvancedAnalyticsInstance")]
        public async Task TheMasterTableNamesNoLongerExistAfterTheUpgradeAsync(string table)
        {
            (await fixture.Database.ScalarAsync<int>(
                    $"select count(*) from information_schema.tables where table_schema = 'public' and table_name = '{table}'"))
                .Should().Be(0);
        }

        [Fact]
        public async Task TheRowsOfTheRenamedTablesSurviveWithTheirValuesAsync()
        {
            var db = fixture.Database;

            (await db.ScalarAsync<int>(
                    "select \"ConnectedClients\" from \"RespMetric\" where \"Instance\" = 'ZzTestInstance'")).Should()
                .Be(7);
            (await db.ScalarAsync<long>(
                "select \"TotalKeys\" from \"RespMetric\" where \"Instance\" = 'ZzTestInstance'")).Should().Be(123);
            (await db.ScalarAsync<long>(
                "select \"Count\" from \"RespCallCounter\" where \"Call\" = 'ZzTestGet'")).Should().Be(42);
            (await db.ScalarAsync<string>(
                    $"select \"Name\" from \"AskJoobyAnalyticsInstance\" where \"Guid\" = '{fixture.AnalyticsInstanceGuid}'"))
                .Should().Be("ZzTestAnalytics");
        }
    }
}