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
using Jube.Test.Infrastructure.Transient;
using Npgsql;
using Xunit;

namespace Jube.Test.Schema.Recording
{
    [Trait("Category", "Service")]
    [Collection("SchemaRecording")]
    public sealed class RecordedSchemaMatchesMigratedCatalogueTests(SchemaRecordingFixture fx)
    {
        private static readonly Dictionary<string, string> typeNames = new(StringComparer.Ordinal)
        {
            { "int4", "integer" },
            { "int8", "bigint" },
            { "int2", "smallint" },
            { "text", "text" },
            { "varchar", "character varying" },
            { "bool", "boolean" },
            { "timestamp", "timestamp without time zone" },
            { "timestamptz", "timestamp with time zone" },
            { "uuid", "uuid" },
            { "float8", "double precision" },
            { "float4", "real" },
            { "numeric", "numeric" },
            { "bytea", "bytea" },
            { "date", "date" },
            { "jsonb", "jsonb" },
            { "json", "json" },
            { "bpchar", "character" },
            { "time", "time without time zone" },
            { "vector", "USER-DEFINED" },
            { "ARRAY", "ARRAY" }
        };

        private static string ConnectionString()
        {
            return Environment.GetEnvironmentVariable("JubeTestConnectionString")
                   ?? Environment.GetEnvironmentVariable("ConnectionString")
                   ??
                   "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=SuperSecretPasswordToChangeForPg;";
        }

        private static async Task<Dictionary<string, List<(string Name, string Type, int? Length, bool NotNull)>>>
            ReadCatalogueAsync()
        {
            var tables = new Dictionary<string, List<(string, string, int?, bool)>>(StringComparer.Ordinal);

            await using var connection = new NpgsqlConnection(ConnectionString());

            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand(
                """
                SELECT table_name, column_name, data_type, character_maximum_length, is_nullable
                FROM information_schema.columns
                WHERE table_schema = current_schema()
                ORDER BY table_name, ordinal_position
                """, connection);

            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var table = reader.GetString(0);

                if (!tables.TryGetValue(table, out var list))
                {
                    tables[table] = list = [];
                }

                list.Add((reader.GetString(1), reader.GetString(2),
                    await reader.IsDBNullAsync(3) ? null : reader.GetInt32(3), reader.GetString(4) == "NO"));
            }

            return tables;
        }

        [Fact]
        public async Task
            EverySimpleTableTheRecordedSqlCreatesHasTheColumnsOrderNullabilityAndTypesTheMigratedDatabaseHasAsync()
        {
            var sample = SampleTableFold.Fold(fx.First);
            var live = await ReadCatalogueAsync();

            var simple = sample.Columns.Where(c => !sample.Complex.Contains(c.Key))
                .OrderBy(c => c.Key, StringComparer.Ordinal)
                .ToList();

            simple.Count.Should().BeGreaterThan(50, "the guard must cover a real sample of the schema");

            var differences = new List<string>();

            foreach (var (table, recorded) in simple)
            {
                if (!live.TryGetValue(table, out var actual))
                {
                    differences.Add($"{table}: not in the migrated database");

                    continue;
                }

                if (!recorded.Select(c => c.Name).SequenceEqual(actual.Select(c => c.Name)))
                {
                    differences.Add(
                        $"{table}: columns {string.Join(",", recorded.Select(c => c.Name))} but the database has {string.Join(",", actual.Select(c => c.Name))}");

                    continue;
                }

                for (var i = 0; i < recorded.Count; i++)
                {
                    var expectedType = typeNames.GetValueOrDefault(recorded[i].Type, $"UNMAPPED {recorded[i].Type}");

                    if (expectedType != actual[i].Type)
                    {
                        differences.Add(
                            $"{table}.{recorded[i].Name}: type {expectedType} but the database has {actual[i].Type}");
                    }

                    if (recorded[i].Length != actual[i].Length)
                    {
                        differences.Add(
                            $"{table}.{recorded[i].Name}: length {recorded[i].Length} but the database has {actual[i].Length}");
                    }

                    if (recorded[i].NotNull != actual[i].NotNull)
                    {
                        differences.Add(
                            $"{table}.{recorded[i].Name}: not null {recorded[i].NotNull} but the database has {actual[i].NotNull}");
                    }
                }
            }

            differences.Should().BeEmpty("the recorded SQL must equal what the migrations did to the database");
        }
    }
}