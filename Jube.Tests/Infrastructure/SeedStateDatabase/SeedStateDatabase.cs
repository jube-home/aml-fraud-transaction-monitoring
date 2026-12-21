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
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FluentMigrator.Runner;
using Jube.Data.Context;
using Jube.Data.Seeding;
using Jube.Migrations.Branches.VueVapor;
using Jube.Test.Infrastructure.Transient;
using Jube.Test.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Jube.Test.Infrastructure.SeedStateDatabase
{
    public sealed partial class SeedStateDatabase : IAsyncDisposable
    {
        private const string Folder = "Jube.Tests/Migrations/SeedStates";
        private const string DatabasePrefix = "seedstate_";
        private const int CommandTimeoutSeconds = 3600;
        private const string GoldenDump = "golden.sql.gz";
        private const string UpgradeFolder = "../UpgradeStates/";

        private readonly string adminConnectionString;
        private readonly string name;
        private bool dropped;

        private SeedStateDatabase(string adminConnectionString, string name, string connectionString, SeedState state)
        {
            this.adminConnectionString = adminConnectionString;
            this.name = name;
            ConnectionString = connectionString;
            State = state;
        }

        public string ConnectionString { get; }

        public SeedState State { get; }

        public static async Task<SeedStateDatabase> CreateAsync(SeedState state, string? fixtureName = null,
            string dump = GoldenDump)
        {
            var template = new NpgsqlConnectionStringBuilder(
                Environment.GetEnvironmentVariable("JubeTestConnectionString")
                ?? throw new InvalidOperationException("JubeTestConnectionString is not set."))
            {
                Pooling = false,
                Database = "postgres",
                CommandTimeout = CommandTimeoutSeconds
            };

            var adminConnectionString = template.ConnectionString;
            var databaseName = $"{DatabasePrefix}{Guid.NewGuid():N}";

            template.Database = databaseName;

            var database = new SeedStateDatabase(adminConnectionString, databaseName, template.ConnectionString, state);

            try
            {
                await database.ExecuteAdminAsync($"CREATE DATABASE \"{databaseName}\"");
                await database.ExecuteAsync(Restore(dump));

                if (state.Strict)
                {
                    await database.MigrateAsync();
                }

                await database.ExecuteAsync(Read(fixtureName ?? FixtureFileName(state)));
                await database.ExecuteAsync(Read("snapshot.sql"));
                await database.ExecuteAsync(Read("expected-seeds.sql"));
                await database.ExecuteAsync(Read("allowed.sql"));
            }
            catch
            {
                await database.DisposeAsync();
                throw;
            }

            return database;
        }

        public Task MigrateAsync()
        {
            var dynamicEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = ConnectionString,
                ["MigrationConnectionString"] = ConnectionString
            });

            var cacheService = TestCacheService.Create(out _, TestLog.NoOp, ConnectionString);

            return Task.Run(() =>
            {
                using var serviceProvider = new ServiceCollection().AddFluentMigratorCore()
                    .AddSingleton(dynamicEnvironment)
                    .AddSingleton(cacheService)
                    .AddSingleton<log4net.ILog>(TestLog.NoOp)
                    .ConfigureRunner(rb => rb
                        .AddPostgres11_0()
                        .WithGlobalConnectionString(ConnectionString)
                        .ScanIn(typeof(SeedDemonstration).Assembly).For.Migrations())
                    .BuildServiceProvider(false);

                using var scope = serviceProvider.CreateScope();
                var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

                runner.MigrateUp();
            });
        }

        public DbContext GetDbContext()
        {
            return DataConnectionDbContext.GetResilientDbContextDataConnection(ConnectionString, TestLog.NoOp);
        }

        public Task<List<string>> UntouchedViolationsAsync()
        {
            var sql = IfBlock().Replace(Read("assert-untouched.sql"), string.Empty)
                .Replace(":strict", State.Strict ? "1" : "0", StringComparison.Ordinal);

            return QueryAsync(sql);
        }

        public async Task PrepareUpgradeProofAsync()
        {
            await ExecuteAsync(Read(UpgradeFolder + "snapshot-all.sql"));
            await ExecuteAsync(Read(UpgradeFolder + "upgrade-allowed.sql"));

            if (!State.Strict)
            {
                await ExecuteAsync(Read(UpgradeFolder + "upgrade-additions.sql"));

                return;
            }

            await ExecuteAsync("""
                               INSERT INTO seedproof.additions (entry, table_pattern, class, predicate, why) VALUES
                                   ('A1 migration ledger', '^VersionInfo$', 'A', 'true',
                                    'The fixture marked the seed migration as not run, so it is recorded again when it reruns.')
                               """);
        }

        public Task<List<string>> UpgradeViolationsAsync()
        {
            return QueryAsync(Read(UpgradeFolder + "assert-upgrade.sql"));
        }

        public Task<List<string>> QueryRowsAsync(string sql)
        {
            return QueryAsync(sql);
        }

        public async Task<List<string>> AppliedFailuresAsync()
        {
            var rows = await QueryAsync(Read("assert-applied.sql"));

            return [.. rows.Where(r => !r.StartsWith("summary", StringComparison.Ordinal))];
        }

        public async Task<List<string>> DefinitionCheckAsync()
        {
            var script = Read("check-definition.sql");
            var header =
                script[
                    (script.IndexOf("-- HEADER", StringComparison.Ordinal) + "-- HEADER".Length)..script.IndexOf(
                        "-- TAIL", StringComparison.Ordinal)];
            var tail = script[(script.IndexOf("-- TAIL", StringComparison.Ordinal) + "-- TAIL".Length)..];
            var ensure = EnsureStatement().Match(tail);

            await using var connection = new NpgsqlConnection(ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using (var setup = new NpgsqlCommand(
                             header + SeedAnchors.Sql + "\n" + ExampleModelDefinition.Sql, connection))
            {
                setup.CommandTimeout = CommandTimeoutSeconds;
                await setup.ExecuteNonQueryAsync();
            }

            await using var create = new NpgsqlCommand(ensure.Groups["call"].Value, connection);
            create.CommandTimeout = CommandTimeoutSeconds;

            var copyModelId = Convert.ToString(await create.ExecuteScalarAsync(), CultureInfo.InvariantCulture);

            var compare = tail[ensure.Length..].Replace(":copy_model_id", copyModelId, StringComparison.Ordinal);

            var rows = new List<string>();

            await using var command = new NpgsqlCommand(compare, connection);
            command.CommandTimeout = CommandTimeoutSeconds;
            await using var reader = await command.ExecuteReaderAsync();

            do
            {
                while (await reader.ReadAsync())
                {
                    rows.Add(string.Join(" | ", Enumerable.Range(0, reader.FieldCount)
                        // ReSharper disable once AccessToDisposedClosure
                        .Select(i => Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture))));
                }
            } while (await reader.NextResultAsync());

            return rows;
        }

        public async Task<short?> TargetAsync()
        {
            await using var connection = new NpgsqlConnection(ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand("""
                                                        select "TargetId" from "SeedProvenance"
                                                        where "SeedKey" = 'jube-seed:Target' and "TableName" = 'SeedUnit' and "Deleted" = 0
                                                        order by "Id" desc limit 1
                                                        """, connection);

            return await command.ExecuteScalarAsync() as short?;
        }

        public async Task<T?> ScalarAsync<T>(string sql)
        {
            await using var connection = new NpgsqlConnection(ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand(sql, connection);

            var value = await command.ExecuteScalarAsync();

            return value is null or DBNull
                ? default
                : (T)Convert.ChangeType(value, typeof(T), CultureInfo.InvariantCulture);
        }

        public async Task ExecuteAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand(sql, connection);
            command.CommandTimeout = CommandTimeoutSeconds;
            await command.ExecuteNonQueryAsync();
        }

        public async ValueTask DisposeAsync()
        {
            if (dropped)
            {
                return;
            }

            dropped = true;

            NpgsqlConnection.ClearAllPools();

            await ExecuteAdminAsync($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }

        public static string Read(string file)
        {
            return File.ReadAllText(Path.Combine(SqlScriptSteps.SolutionDirectory(), Folder, file));
        }

        private static string FixtureFileName(SeedState state)
        {
            var file = Directory.GetFiles(Path.Combine(SqlScriptSteps.SolutionDirectory(), Folder),
                $"*-{state.Name}.sql").Single();

            return Path.GetFileName(file);
        }

        private static string Restore(string dump)
        {
            using var file = File.OpenRead(Path.Combine(SqlScriptSteps.SolutionDirectory(), Folder, dump));
            using var gzip = new GZipStream(file, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip);

            return reader.ReadToEnd();
        }

        private async Task ExecuteAdminAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(adminConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync();
        }

        private async Task<List<string>> QueryAsync(string sql)
        {
            var rows = new List<string>();

            await using var connection = new NpgsqlConnection(ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand(sql, connection);
            command.CommandTimeout = CommandTimeoutSeconds;
            await using var reader = await command.ExecuteReaderAsync();

            do
            {
                while (await reader.ReadAsync())
                {
                    rows.Add(string.Join(" | ", Enumerable.Range(0, reader.FieldCount)
                        // ReSharper disable once AccessToDisposedClosure
                        .Select(i => Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture))));
                }
            } while (await reader.NextResultAsync());

            return rows;
        }

        [GeneratedRegex(@"\s*(?<call>SELECT pg_temp\.seed_ensure_example\(.*?\)) AS copy_model_id \\gset",
            RegexOptions.Singleline | RegexOptions.CultureInvariant)]
        private static partial Regex EnsureStatement();

        [GeneratedRegex(@"\\if .*?\\endif\r?\n", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
        private static partial Regex IfBlock();
    }
}