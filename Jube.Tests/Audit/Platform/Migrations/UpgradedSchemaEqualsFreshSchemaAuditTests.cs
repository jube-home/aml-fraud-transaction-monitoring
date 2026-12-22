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
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure.Transient;
using Npgsql;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "Service")]
    [Collection(MasterUpgradeCollection.Name)]
    public sealed class UpgradedSchemaEqualsFreshSchemaAuditTests(MasterUpgradeFixture fixture)
    {
        private static async Task<HashSet<string>> ReadAsync(string connectionString, string sql)
        {
            var rows = new HashSet<string>(StringComparer.Ordinal);

            await using var connection = new NpgsqlConnection(connectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                rows.Add(string.Join(" | ", Enumerable.Range(0, reader.FieldCount)
                    // ReSharper disable once AccessToDisposedClosure
                    .Select(i => Convert.ToString(reader.GetValue(i)))));
            }

            return rows;
        }

        private static string FreshConnectionString()
        {
            return Environment.GetEnvironmentVariable("JubeTestConnectionString")
                   ?? throw new InvalidOperationException("JubeTestConnectionString is not set.");
        }

        [Fact]
        public async Task TheUpgradedDatabaseHasTheSameColumnsAsAFreshlyMigratedOneAsync()
        {
            const string sql = """
                               select table_name, column_name, data_type, is_nullable, coalesce(character_maximum_length::text, '')
                               from information_schema.columns where table_schema = (select table_schema from information_schema.tables where table_name = 'TenantRegistry' order by table_schema = 'public' limit 1)
                               and table_name not like 'seedstate%' and table_name not like 'pg_stat%' and table_name not in ('VersionInfo', 'VisualisationRegistryDatasourceRole', 'VisualisationRegistryParameterRole') and table_name !~ '_[0-9]{6}$'
                               """;

            var upgraded = await ReadAsync(fixture.Database.ConnectionString, sql);
            var fresh = await ReadAsync(FreshConnectionString(), sql);

            var onlyUpgraded = upgraded.Except(fresh).Order().ToList();
            var onlyFresh = fresh.Except(upgraded).Order().ToList();

            onlyUpgraded.Should().BeEmpty("columns only in the upgraded database: " + string.Join("; ", onlyUpgraded));
            onlyFresh.Should().BeEmpty("columns only in the fresh database: " + string.Join("; ", onlyFresh));
        }

        [Fact]
        public async Task TheUpgradedDatabaseHasTheSameIndexesAsAFreshlyMigratedOneAsync()
        {
            const string sql = """
                               select tablename, replace(indexdef, schemaname || '.', '') from pg_indexes
                               where schemaname = (select table_schema from information_schema.tables where table_name = 'TenantRegistry' order by table_schema = 'public' limit 1) and tablename !~ '_[0-9]{6}$'
                               and tablename not in ('VisualisationRegistryDatasourceRole', 'VisualisationRegistryParameterRole')
                               """;

            var upgraded = await ReadAsync(fixture.Database.ConnectionString, sql);
            var fresh = await ReadAsync(FreshConnectionString(), sql);

            var onlyUpgraded = upgraded.Except(fresh).Order().ToList();
            var onlyFresh = fresh.Except(upgraded).Order().ToList();

            onlyUpgraded.Should().BeEmpty("indexes only in the upgraded database: " + string.Join("; ", onlyUpgraded));
            onlyFresh.Should().BeEmpty("indexes only in the fresh database: " + string.Join("; ", onlyFresh));
        }
    }
}