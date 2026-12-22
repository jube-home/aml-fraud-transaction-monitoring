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
using System.Threading;
using System.Threading.Tasks;
using Jube.Migrations.Upgrade.Interfaces;
using Jube.Migrations.Upgrade.Models;
using log4net;
using Npgsql;

namespace Jube.Migrations.Upgrade
{
    public sealed class UpgradePreflightProbe(string connectionString) : IUpgradePreflightProbe
    {
        private const string ActivationRule = "EntityAnalysisModelActivationRule";

        private static readonly string[] countedTables = ["Archive", "ArchiveKey", "Case", "CaseEvent", "CaseFile"];

        private const string RenamedTablePattern =
            "(AdvancedAnalyticsInstance|AdvancedAnalyticsTrainedModel|Redis|ExportPeek)";

        private const string TakenPermissionsSql = """
                                                   select "Id", coalesce("Name", '') from "PermissionSpecification"
                                                   where "Id" between 49 and 51 or "Id" between 67 and 96
                                                   """;

        private const string FractionalElevationSql = """
                                                      select count(*) from "EntityAnalysisModelActivationRule"
                                                      where coalesce("Deleted", 0) = 0 and "ResponseElevation" is not null
                                                        and "ResponseElevation"::numeric <> trunc("ResponseElevation"::numeric)
                                                      """;

        private const string NotifyingRulesSql = """
                                                 select count(*) from "EntityAnalysisModelActivationRule"
                                                 where coalesce("Deleted", 0) = 0 and "EnableNotification" = 1
                                                 """;

        private const string CaseKeyNotArchiveKeySql = """
                                                       select distinct w."Id"::integer from "EntityAnalysisModelActivationRule" r
                                                       join "CaseWorkflow" w
                                                         on w."Id"::text = to_jsonb(r) ->> 'CaseWorkflowId'
                                                         or w."Guid"::text = to_jsonb(r) ->> 'CaseWorkflowGuid'
                                                       where coalesce(r."Deleted", 0) = 0 and r."EnableCaseWorkflow" = 1
                                                         and nullif(r."CaseKey", '') is not null
                                                         and not exists (select 1 from "EntityAnalysisModelRequestXpath" x
                                                                         where x."EntityAnalysisModelId" = r."EntityAnalysisModelId"
                                                                           and x."Name" = r."CaseKey" and coalesce(x."Deleted", 0) = 0
                                                                           and x."ReportTable" = 1)
                                                       order by 1
                                                       """;

        private const string RenamedTableDatasourcesSql = $"""
                                                           select "Id"::integer from "VisualisationRegistryDatasource"
                                                           where coalesce("Deleted", 0) = 0 and "Command" ~* '{RenamedTablePattern}'
                                                           order by 1
                                                           """;

        private static readonly ILog log = LogManager.GetLogger(typeof(UpgradePreflightProbe));

        private readonly List<string> skipped = [];

        private static async Task<T> ScalarAsync<T>(NpgsqlConnection connection, string sql, CancellationToken token,
            params NpgsqlParameter[] parameters)
        {
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddRange(parameters);

            return (T)await command.ExecuteScalarAsync(token).ConfigureAwait(false);
        }

        private static async Task<List<T>> ColumnAsync<T>(NpgsqlConnection connection, string sql,
            CancellationToken token)
        {
            await using var command = new NpgsqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false);
            var values = new List<T>();

            while (await reader.ReadAsync(token).ConfigureAwait(false))
            {
                values.Add(await reader.GetFieldValueAsync<T>(0, token).ConfigureAwait(false));
            }

            return values;
        }

        private async Task<bool> HasAsync(NpgsqlConnection connection, string table, CancellationToken token,
            params string[] columns)
        {
            var tableExists = await ScalarAsync<bool>(connection,
                "select exists (select 1 from information_schema.tables where table_schema = current_schema() and table_name = @table)",
                token, new NpgsqlParameter("table", table)).ConfigureAwait(false);

            var present = columns.Length == 0
                ? 0L
                : await ScalarAsync<long>(connection,
                        "select count(*) from information_schema.columns where table_schema = current_schema() and table_name = @table and column_name = any(@columns)",
                        token, new NpgsqlParameter("table", table), new NpgsqlParameter("columns", columns))
                    .ConfigureAwait(false);

            if (tableExists && present == columns.Length)
            {
                return true;
            }

            skipped.Add(columns.Length == 0 ? table : $"{table} ({string.Join(", ", columns)})");

            return false;
        }

        private async Task<long?> CountAsync(NpgsqlConnection connection, string table, string sql,
            CancellationToken token, params string[] columns)
        {
            if (!await HasAsync(connection, table, token, columns).ConfigureAwait(false))
            {
                return null;
            }

            try
            {
                return await ScalarAsync<long>(connection, sql, token).ConfigureAwait(false);
            }
            catch (PostgresException)
            {
                skipped.Add($"{table} (could not be read)");

                return null;
            }
        }

        private async Task<IReadOnlyList<int>> IdsAsync(NpgsqlConnection connection, string table, string sql,
            CancellationToken token, params string[] columns)
        {
            if (!await HasAsync(connection, table, token, columns).ConfigureAwait(false))
            {
                return null;
            }

            try
            {
                return await ColumnAsync<int>(connection, sql, token).ConfigureAwait(false);
            }
            catch (PostgresException)
            {
                skipped.Add($"{table} (could not be read)");

                return null;
            }
        }

        private static async Task<bool> VersionOneAsync(NpgsqlConnection connection, CancellationToken token)
        {
            if (!await ScalarAsync<bool>(connection,
                    "select exists (select 1 from information_schema.tables where table_schema = current_schema() and table_name = 'VersionInfo')",
                    token).ConfigureAwait(false))
            {
                return false;
            }

            return !await ScalarAsync<bool>(connection,
                "select exists (select 1 from \"VersionInfo\" where \"Version\" = @version)", token,
                new NpgsqlParameter("version", MigrationVersions.VersionTwo)).ConfigureAwait(false);
        }

        private async Task<IReadOnlyDictionary<int, string>> TakenPermissionsAsync(NpgsqlConnection connection,
            bool versionOne, CancellationToken token)
        {
            var taken = new Dictionary<int, string>();

            if (!versionOne || !await HasAsync(connection, "PermissionSpecification", token, "Id", "Name")
                    .ConfigureAwait(false))
            {
                return taken;
            }

            await using var command = new NpgsqlCommand(TakenPermissionsSql, connection);
            await using var reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false);

            while (await reader.ReadAsync(token).ConfigureAwait(false))
            {
                taken[reader.GetInt32(0)] = reader.GetString(1);
            }

            return taken;
        }

        private async Task<IReadOnlyList<KeyValuePair<string, long>>> RowCountsAsync(NpgsqlConnection connection,
            CancellationToken token)
        {
            var counts = new List<KeyValuePair<string, long>>();

            foreach (var table in countedTables)
            {
                var count = await CountAsync(connection, table, $"select count(*) from \"{table}\"", token)
                    .ConfigureAwait(false);

                if (count.HasValue)
                {
                    counts.Add(new KeyValuePair<string, long>(table, count.Value));
                }
            }

            return counts;
        }

        private async Task<IReadOnlyList<int>> KeyedOffArchiveKeyAsync(NpgsqlConnection connection,
            CancellationToken token)
        {
            return await HasAsync(connection, "EntityAnalysisModelRequestXpath", token, "EntityAnalysisModelId",
                "Name", "Deleted", "ReportTable").ConfigureAwait(false)
                ? await IdsAsync(connection, ActivationRule, CaseKeyNotArchiveKeySql, token, "EntityAnalysisModelId",
                    "EnableCaseWorkflow", "CaseKey", "Deleted").ConfigureAwait(false)
                : null;
        }

        private async Task<IReadOnlyList<string>> RuleScriptsNotCompilingAsync(NpgsqlConnection connection,
            CancellationToken token)
        {
            try
            {
                var (scripts, environments) = await new UpgradeRuleScriptReader(connection).ReadAsync(token)
                    .ConfigureAwait(false);

                return UpgradeRuleScriptCompiler.Failures(scripts, environments, log);
            }
            catch (PostgresException)
            {
                skipped.Add("rule scripts (could not be read)");

                return null;
            }
        }

        public async Task<UpgradePreflightProbeResult> ProbeAsync(CancellationToken token)
        {
            skipped.Clear();

            var builder = new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false, CommandTimeout = 0 };

            await using var connection = new NpgsqlConnection(builder.ConnectionString);
            await connection.OpenAsync(token).ConfigureAwait(false);

            await using (var readOnly = new NpgsqlCommand("set session characteristics as transaction read only",
                             connection))
            {
                await readOnly.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }

            var versionOne = await VersionOneAsync(connection, token).ConfigureAwait(false);

            return new UpgradePreflightProbeResult
            {
                ServerVersionNum = await ScalarAsync<int>(connection,
                    "select current_setting('server_version_num')::integer", token).ConfigureAwait(false),
                ServerVersion = await ScalarAsync<string>(connection, "select current_setting('server_version')",
                    token).ConfigureAwait(false),
                AvailableExtensions = await ColumnAsync<string>(connection,
                    "select name::text from pg_available_extensions", token).ConfigureAwait(false),
                VersionOneDatabase = versionOne,
                TakenPermissions = await TakenPermissionsAsync(connection, versionOne, token).ConfigureAwait(false),
                RowCounts = await RowCountsAsync(connection, token).ConfigureAwait(false),
                FractionalElevationRules = await CountAsync(connection, ActivationRule, FractionalElevationSql, token,
                    "ResponseElevation", "Deleted").ConfigureAwait(false),
                NotifyingRules = await CountAsync(connection, ActivationRule, NotifyingRulesSql, token,
                    "EnableNotification", "Deleted").ConfigureAwait(false),
                CaseWorkflowForms = await CountAsync(connection, "CaseWorkflowForm",
                    "select count(*) from \"CaseWorkflowForm\" where coalesce(\"Deleted\", 0) = 0", token,
                    "Deleted").ConfigureAwait(false),
                CaseWorkflowDisplays = await CountAsync(connection, "CaseWorkflowDisplay",
                    "select count(*) from \"CaseWorkflowDisplay\" where coalesce(\"Deleted\", 0) = 0", token,
                    "Deleted").ConfigureAwait(false),
                CaseWorkflowXPaths = await CountAsync(connection, "CaseWorkflowXPath",
                    "select count(*) from \"CaseWorkflowXPath\" where coalesce(\"Deleted\", 0) = 0", token,
                    "Deleted").ConfigureAwait(false),
                CaseWorkflowsKeyedOffArchiveKey = await KeyedOffArchiveKeyAsync(connection, token)
                    .ConfigureAwait(false),
                DatasourcesNamingRenamedTables = await IdsAsync(connection, "VisualisationRegistryDatasource",
                    RenamedTableDatasourcesSql, token, "Id", "Command", "Deleted").ConfigureAwait(false),
                RuleScriptsNotCompiling = await RuleScriptsNotCompilingAsync(connection, token).ConfigureAwait(false),
                Skipped = [.. skipped]
            };
        }
    }
}