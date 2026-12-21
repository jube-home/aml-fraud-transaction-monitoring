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
    public sealed class UpgradeResponseElevationAuditTests(MasterUpgradeFixture fixture)
    {
        [Fact]
        public async Task TheElevationColumnBecomesAnIntegerAsync()
        {
            (await fixture.Database.ScalarAsync<string>("""
                                                        select data_type from information_schema.columns
                                                        where table_name = 'EntityAnalysisModelActivationRule' and column_name = 'ResponseElevation'
                                                        """)).Should().Be("integer");
        }

        [Theory]
        [InlineData("ZzTestElev20", 2)]
        [InlineData("ZzTestElev24", 2)]
        [InlineData("ZzTestElev25", 3)]
        [InlineData("ZzTestElev35", 4)]
        public async Task AFractionalElevationIsRoundedAndKeepsItsRuleAsync(string name, int expected)
        {
            (await fixture.Database.ScalarAsync<int>($"""
                                                      select "ResponseElevation" from "EntityAnalysisModelActivationRule"
                                                      where "EntityAnalysisModelId" = {fixture.ModelId} and "Name" = '{name}' and "EnableResponseElevation" = 1
                                                      """)).Should().Be(expected);
        }

        [Fact]
        public async Task ANullElevationStaysNullAndNoRuleIsLostAsync()
        {
            (await fixture.Database.ScalarAsync<int>($"""
                                                      select count(*) from "EntityAnalysisModelActivationRule"
                                                      where "EntityAnalysisModelId" = {fixture.ModelId} and "Name" like 'ZzTestElev%'
                                                      """)).Should().Be(5);

            (await fixture.Database.ScalarAsync<int>($"""
                                                      select count(*) from "EntityAnalysisModelActivationRule"
                                                      where "EntityAnalysisModelId" = {fixture.ModelId} and "Name" = 'ZzTestElevNull' and "ResponseElevation" is null
                                                      """)).Should().Be(1);
        }
    }
}