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
using Jube.Test.Infrastructure.Transient;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "Service")]
    [Collection(MasterUpgradeCollection.Name)]
    public sealed class UpgradeGrantsAuditTests(MasterUpgradeFixture fixture)
    {
        [Fact]
        public async Task TheUpgradedDatabaseHoldsTheSameNumberOfTablesAsAFreshlyMigratedOneAsync()
        {
            const string sql =
                "select count(*) from information_schema.tables where table_schema = (select table_schema from information_schema.tables where table_name = 'TenantRegistry' order by table_schema = 'public' limit 1) and table_type = 'BASE TABLE' and table_name not like 'seedstate%' and table_name !~ '_[0-9]{6}$' and table_name not in ('VisualisationRegistryDatasourceRole', 'VisualisationRegistryParameterRole')";

            var fresh = new Npgsql.NpgsqlConnection(
                System.Environment.GetEnvironmentVariable("JubeTestConnectionString"));
            await TransientStep.OpenAsync(fresh);
            await using var command = new Npgsql.NpgsqlCommand(sql, fresh);
            var freshCount = System.Convert.ToInt32(await command.ExecuteScalarAsync());
            await fresh.DisposeAsync();

            (await fixture.Database.ScalarAsync<int>(sql)).Should().Be(freshCount);
        }
    }
}