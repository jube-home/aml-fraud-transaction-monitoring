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
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.Engine.Integrity;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Infrastructure.Transient;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Npgsql;

namespace Jube.Test.Service.Invoke
{
    internal static class ArchiveKeyEngineProbe
    {
        public static readonly Guid SeededGuid = Guid.Parse(InlineScriptEventsSeed.ModelGuid);

        public static async Task ApplySeedAsync()
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var transaction = await connection.BeginTransactionAsync();

            foreach (var statement in InlineScriptEventsSeed.BuildSql())
            {
                await using var command = new NpgsqlCommand(statement, connection, transaction);
                await command.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }

        public static async Task<int> SeededModelIdAsync()
        {
            return (int)await ScalarAsync(
                "SELECT \"Id\" FROM \"EntityAnalysisModel\" WHERE \"Guid\" = @guid AND coalesce(\"Deleted\", 0) = 0",
                ("guid", SeededGuid));
        }

        public static async Task FlagAllKindsAsync(ModelScaffold scaffold)
        {
            foreach (var (table, name) in new[]
                     {
                         ("EntityAnalysisModelInlineFunction", "AmountUsd"),
                         ("EntityAnalysisModelAbstractionRule", "VolumeIn24h"),
                         ("EntityAnalysisModelAbstractionCalculation", "DeclineRatio"),
                         ("EntityAnalysisModelTtlCounter", "DeclinesByAccount"),
                         ("EntityAnalysisModelHttpAdaptation", "DeviceRisk"),
                         ("EntityAnalysisModelActivationRule", "CustomerGroupReview")
                     })
            {
                await ScalarAsync(
                    $"WITH u AS (UPDATE \"{table}\" SET \"ReportTable\" = 1 WHERE \"EntityAnalysisModelId\" = @model AND \"Name\" = @name RETURNING 1) SELECT count(*) FROM u",
                    ("model", scaffold.ModelId), ("name", name));
            }
        }

        public const string ApprovalUser = "ZzJubeTestAlignmentApproval";

        public static async Task CloneApprovedRowAsync(ModelScaffold scaffold, string table, int approvalKindId,
            string sourceName, object overrides)
        {
            var cloned = await ScalarAsync($"""
                                            WITH ins AS (INSERT INTO "{table}" OVERRIDING SYSTEM VALUE
                                                SELECT (json_populate_record(r, ((@overrides)::jsonb || jsonb_build_object(
                                                    'Id', nextval(pg_get_serial_sequence('"{table}"', 'Id')),
                                                    'Guid', gen_random_uuid()))::json)).*
                                                FROM "{table}" r
                                                WHERE r."EntityAnalysisModelId" = @model AND r."Name" = @source RETURNING "Id"),
                                            ap AS (INSERT INTO "EntityApproval" ("TenantRegistryId", "EntityApprovalKindId", "EntityId",
                                                    "EntityVersion", "StateId", "CreatedDate", "CreatedUser", "Guid", "Deleted")
                                                SELECT m."TenantRegistryId", @kind, ins."Id", 1, 1, now() at time zone 'utc', @user,
                                                       gen_random_uuid(), 0
                                                FROM ins CROSS JOIN "EntityAnalysisModel" m WHERE m."Id" = @model RETURNING 1)
                                            SELECT count(*) FROM ap
                                            """, ("model", scaffold.ModelId), ("source", sourceName),
                ("kind", approvalKindId),
                ("user", ApprovalUser), ("overrides", JsonConvert.SerializeObject(overrides)));

            if (cloned != 1)
            {
                throw new InvalidOperationException($"Expected to clone one {table} row named {sourceName}.");
            }
        }

        public static Task RemoveClonedApprovalsAsync()
        {
            return ScalarAsync(
                "WITH d AS (DELETE FROM \"EntityApproval\" WHERE \"CreatedUser\" = @user RETURNING 1) SELECT count(*) FROM d",
                ("user", ApprovalUser));
        }

        public static byte[] Request(double currencyAmount = 4.5, string channel = "CardNotPresent",
            string? extra = null)
        {
            return Encoding.UTF8.GetBytes($$"""
                                            {
                                              "TxnId": "{{Guid.NewGuid():N}}",
                                              "TxnDateTime": "{{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ss.fffZ}}",
                                              "AccountId": "G{{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}}-000123",
                                              "AccountType": "Personal",
                                              "Currency": "usd",
                                              "CurrencyAmount": {{currencyAmount.ToString(CultureInfo.InvariantCulture)}},
                                              "Channel": "{{channel}}",
                                              "Trusted": false,
                                              "IP": "10.1.2.3",
                                              "BusinessName": "Robert Mugabe Trading Limited",
                                              "PrecomputedScore": 0.42,
                                              "RelationshipManagerEmail": "manager@example.com",
                                              "Region": "EMEA",
                                              "AccountLatitude": 51.5074,
                                              "AccountLongitude": -0.1278{{extra}}
                                            }
                                            """);
        }

        public static async Task<EngineModelState> SnapshotAsync(ModelScaffold model)
        {
            await ModelSync.SettleAsync(model.TenantRegistryId);

            var json = await WaitAsync(
                "SELECT \"Json\"::text FROM \"EntityAnalysisModelEngineSnapshot\" WHERE \"EntityAnalysisModelId\" = @model AND \"Deleted\" = 0 ORDER BY \"Id\" DESC LIMIT 1",
                model.ModelId);

            return JsonConvert.DeserializeObject<EngineModelState>(json!)!;
        }

        public static async Task<JObject> ArchivedJsonAsync(Guid entryGuid)
        {
            return JObject.Parse((await WaitAsync(
                "SELECT \"Json\"::text FROM \"Archive\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid",
                entryGuid))!);
        }

        public static async Task WaitForKeysAsync(Guid entryGuid, int count)
        {
            var deadline = DateTime.UtcNow.AddSeconds(90);

            while (DateTime.UtcNow < deadline
                   && await ScalarAsync(
                       "SELECT count(*) FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid AND \"Deleted\" = 0",
                       ("guid", entryGuid)) < count)
            {
                await Task.Delay(500);
            }
        }

        public static async Task<Dictionary<string, object?>?> KeyRowAsync(Guid entryGuid, int processingTypeId,
            string key)
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand(
                "SELECT \"KeyValueString\", \"KeyValueFloat\", \"KeyValueBoolean\", \"KeyValueLong\", \"KeyValueInteger\" FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid AND \"ProcessingTypeId\" = @type AND \"Key\" = @key AND \"Deleted\" = 0",
                connection);
            command.Parameters.AddWithValue("guid", entryGuid);
            command.Parameters.AddWithValue("type", (short)processingTypeId);
            command.Parameters.AddWithValue("key", key);

            await using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                return null;
            }

            var row = new Dictionary<string, object?>();

            for (var i = 0; i < reader.FieldCount; i++)
            {
                row[reader.GetName(i)] = await reader.IsDBNullAsync(i) ? null : reader.GetValue(i);
            }

            return row;
        }

        public static async Task<string?> WaitAsync(string sql, object value)
        {
            var deadline = DateTime.UtcNow.AddSeconds(90);
            string? found = null;

            while (DateTime.UtcNow < deadline && found == null)
            {
                await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
                await TransientStep.OpenAsync(connection);
                await using var command = new NpgsqlCommand(sql, connection);
                command.Parameters.AddWithValue(value is Guid ? "guid" : "model", value);
                found = await command.ExecuteScalarAsync() as string;

                if (found == null)
                {
                    await Task.Delay(500, CancellationToken.None);
                }
            }

            return found;
        }

        public static async Task<long> ScalarAsync(string sql, params (string Name, object Value)[] parameters)
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = new NpgsqlCommand(sql, connection);

            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }

            return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
        }
    }
}