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
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Jube.Test.Infrastructure.SeedStateDatabase;
using Jube.Test.Infrastructure.Transient;
using Jube.Test.Migrations;
using Npgsql;
using Xunit;

namespace Jube.Test.Audit.Platform.Support.UpgradedClient
{
    public sealed class UpgradedClientFixture : IAsyncLifetime
    {
        public const string WorkflowName = "ZzClient Fraud Cases";
        public const string ModelName = "ZzClient Card Payments";
        public const string AdminUser = "zzclient.admin";
        public const string AnalystUser = "zzclient.analyst";
        public const string AuthorUser = "zzclient.author";
        public const string ServiceUser = "zzclient.service";

        private SeedStateDatabase? database;

        public SeedStateDatabase Database =>
            database ?? throw new InvalidOperationException("The fixture's database was not created.");

        public IReadOnlyList<ClientCaseFacts> CasesBefore { get; private set; } = [];

        public IReadOnlyList<string> XPathNamesBefore { get; private set; } = [];

        public IReadOnlyDictionary<string, int[]> PermissionsBefore { get; private set; } =
            new Dictionary<string, int[]>();

        public string ServiceApiKey { get; private set; } = string.Empty;

        public string ApiHmacKey { get; private set; } = string.Empty;

        public string JwtKey { get; private set; } = string.Empty;

        public Guid WorkflowGuid { get; private set; }

        public int ModelId { get; private set; }

        public Guid ModelGuid { get; private set; }

        public async Task InitializeAsync()
        {
            var state = UpgradeState.Named("client-example-untouched");

            database = await SeedStateDatabase.CreateAsync(state.AsSeedState(), state.Fixture, state.Dump);

            WorkflowGuid = Guid.Parse(await Database.ScalarAsync<string>(
                                          $"""select "Guid"::text from "CaseWorkflow" where "Name" = '{WorkflowName}' and coalesce("Deleted", 0) = 0""") ??
                                      string.Empty);

            ModelId = await Database.ScalarAsync<int>(
                $"""select "Id" from "EntityAnalysisModel" where "Name" = '{ModelName}'""");

            ModelGuid = Guid.Parse(await Database.ScalarAsync<string>(
                $"""select "Guid"::text from "EntityAnalysisModel" where "Id" = {ModelId}""") ?? string.Empty);

            CasesBefore = await ReadCasesAsync();
            XPathNamesBefore = await ReadXPathNamesAsync();

            PermissionsBefore = await ReadPermissionsAsync();
            ReadManifest();

            await Database.MigrateAsync();
        }

        public async Task DisposeAsync()
        {
            if (database is not null)
            {
                await database.DisposeAsync();
            }
        }

        private void ReadManifest()
        {
            using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(SqlScriptSteps.SolutionDirectory(),
                "Jube.Tests", "Migrations", "UpgradeStates", "client-manifest.json")));

            var root = manifest.RootElement;

            ServiceApiKey = root.GetProperty("users").GetProperty(ServiceUser).GetProperty("apiKey").GetString()!;
            ApiHmacKey = root.GetProperty("secrets").GetProperty("ApiHmacKey").GetString()!;
            JwtKey = root.GetProperty("secrets").GetProperty("JWTKey").GetString()!;
        }

        private async Task<Dictionary<string, int[]>> ReadPermissionsAsync()
        {
            var permissions = new Dictionary<string, int[]>();

            await using var connection = new NpgsqlConnection(Database.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand("""
                                                        select u."Name", coalesce(array_agg(distinct p."PermissionSpecificationId")
                                                                                  filter (where p."PermissionSpecificationId" is not null), '{}')
                                                        from "UserRegistry" u
                                                        left join "RoleRegistry" r on r."Guid" = u."RoleRegistryGuid"
                                                        left join "RoleRegistryPermission" p on p."RoleRegistryId" = r."Id"
                                                             and coalesce(p."Deleted", 0) = 0 and coalesce(p."Active", 0) = 1
                                                        where u."Name" like 'zzclient.%'
                                                        group by u."Name"
                                                        """, connection);

            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                permissions[reader.GetString(0)] = await reader.GetFieldValueAsync<int[]>(1);
            }

            return permissions;
        }

        private async Task<List<ClientCaseFacts>> ReadCasesAsync()
        {
            var cases = new List<ClientCaseFacts>();

            await using var connection = new NpgsqlConnection(Database.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand($"""
                                                         select c."Id", c."CaseKey", c."CaseKeyValue", c."CaseWorkflowStatusGuid"::text,
                                                                coalesce(c."Locked", 0), coalesce(c."Diary", 0), coalesce(c."ClosedStatusId", 0),
                                                                (select count(*) from "CaseNote" n where n."CaseId" = c."Id"),
                                                                (select count(*) from "CaseEvent" e where e."CaseId" = c."Id"),
                                                                coalesce((select array_agg(md5(f."Object") order by f."Id") from "CaseFile" f
                                                                          where f."CaseId" = c."Id" and coalesce(f."Deleted", 0) = 0), array[]::text[])
                                                         from "Case" c where c."CaseWorkflowGuid" = '{WorkflowGuid}' order by c."Id"
                                                         """, connection);

            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                cases.Add(new ClientCaseFacts(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                    reader.GetString(3), Convert.ToInt32(reader.GetValue(4)), Convert.ToInt32(reader.GetValue(5)),
                    Convert.ToInt32(reader.GetValue(6)), (int)reader.GetInt64(7), (int)reader.GetInt64(8),
                    await reader.GetFieldValueAsync<string[]>(9)));
            }

            return cases;
        }

        private async Task<List<string>> ReadXPathNamesAsync()
        {
            var rows = await Database.QueryRowsAsync($"""
                                                      select "Name" from "CaseWorkflowXPath" x
                                                      where x."CaseWorkflowId" = (select "Id" from "CaseWorkflow" where "Guid" = '{WorkflowGuid}')
                                                        and coalesce(x."Deleted", 0) = 0 and x."Active" = 1 order by 1
                                                      """);

            return [.. rows];
        }
    }
}