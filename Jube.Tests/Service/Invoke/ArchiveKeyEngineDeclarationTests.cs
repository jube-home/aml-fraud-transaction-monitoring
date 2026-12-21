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
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Data.Query.GetArchiveKeyFieldsByEntityAnalysisModelIdQuery;
using Jube.Dto.Options;
using Jube.Engine.Integrity;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Infrastructure.Transient;
using Jube.Test.Service.Invoke.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Npgsql;
using Xunit;

namespace Jube.Test.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveKeyEngineDeclarationTests(InvokeModelFixture fixture, DatabaseFixture database)
        : IClassFixture<InvokeModelFixture>, IAsyncLifetime
    {
        private static readonly Guid seededGuid = Guid.Parse(InlineScriptEventsSeed.ModelGuid);

        private static readonly string[] flagged =
        [
            "AccountId", "CustomerGroupId", "AmountUsd", "VolumeIn24h", "DeclineRatio", "DeclinesByAccount",
            "DeviceRisk", "CustomerGroupReview"
        ];

        private ModelScaffold? model;

        private ModelScaffold Model => model ?? throw new InvalidOperationException();

        public async Task InitializeAsync()
        {
            await ApplySeedAsync();

            model = await fixture.CreateIsolatedAsync(new ModelScaffoldOptions
            {
                SourceModelId = (int)await ScalarAsync(
                    "SELECT \"Id\" FROM \"EntityAnalysisModel\" WHERE \"Guid\" = @guid AND coalesce(\"Deleted\", 0) = 0",
                    ("guid", seededGuid)),
                ModelGuid = null
            }, FlagAsync);
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = database.GetDbContext();

            await ArchiveKeySeed.CleanupAsync(dbContext, archiveGuids: archiveGuids);
        }

        private readonly List<Guid> archiveGuids = [];

        [Fact]
        public async Task ThePersistedSnapshotListsExactlyTheFlaggedFieldsWithTheDefinitionsOfTheFieldQueryAsync()
        {
            var state = await SnapshotAsync();

            Assert.NotNull(state.ArchiveKeys);
            Assert.Equal(flagged.OrderBy(n => n, StringComparer.Ordinal),
                state.ArchiveKeys!.Select(k => k.Key).OrderBy(n => n, StringComparer.Ordinal));
            Assert.DoesNotContain(state.ArchiveKeys!, k => k.Key is "Channel" or "CardNotPresentIn24h" or "AmountEur");

            await using var dbContext = database.GetDbContext();

            var fields = (await new GetArchiveKeyFieldsByEntityAnalysisModelIdQuery(dbContext)
                    .ExecuteAsync(Model.ModelId))
                .Where(f => f.IsArchiveKey && !f.IsEntryKey).ToList();

            Assert.Equal(flagged.Length, fields.Count);

            foreach (var declared in state.ArchiveKeys!)
            {
                var field = Assert.Single(fields, f => f.Guid == declared.SourceGuid);

                Assert.Equal((int)field.Kind, declared.SourceKindId);
                Assert.Equal(field.Name, declared.Key);
                Assert.Equal(field.ProcessingTypeId, declared.ProcessingTypeId);
                Assert.Equal((int)field.Column, declared.ValueColumnId);
                Assert.Equal(field.DataTypeId, declared.DataTypeId);
                Assert.Equal(field.PathSegments, declared.JsonPath);
                Assert.Equal((int)field.Extraction, declared.ExtractionId);
            }
        }

        [Fact]
        public async Task EveryKindsDeclaredPathResolvesInTheArchivedJsonAndMatchesItsKeyRowAsync()
        {
            var response = await fixture.Api.InvokeAsync(Model, Request());
            var entryGuid = Guid.Parse(response.String("EntityAnalysisModelInstanceEntryGuid")!);
            archiveGuids.Add(entryGuid);

            var archive = JObject.Parse((await WaitAsync(
                "SELECT \"Json\"::text FROM \"Archive\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid",
                entryGuid))!);

            await WaitForKeysAsync(entryGuid, flagged.Length);

            var state = await SnapshotAsync();
            var seen = new HashSet<ArchiveKeySourceKind>();

            foreach (var declared in state.ArchiveKeys!)
            {
                var kind = (ArchiveKeySourceKind)declared.SourceKindId;
                seen.Add(kind);

                var token = archive.SelectToken(string.Join(".", declared.JsonPath));
                Assert.True(token != null,
                    $"{kind} {declared.Key} did not resolve at {string.Join(".", declared.JsonPath)}.");

                var row = await KeyRowAsync(entryGuid, declared.ProcessingTypeId, declared.Key);

                switch ((ArchiveKeyValueColumn)declared.ValueColumnId)
                {
                    case ArchiveKeyValueColumn.String:
                        Assert.Equal(token!.Value<string>(), (string?)row["KeyValueString"]);
                        break;
                    case ArchiveKeyValueColumn.Float:
                        Assert.Equal(token!.Value<double>(), (double)row["KeyValueFloat"]!, 6);
                        break;
                    case ArchiveKeyValueColumn.Boolean:
                        Assert.Equal(ArchiveKeyExtraction.Presence, (ArchiveKeyExtraction)declared.ExtractionId);
                        Assert.IsType<JObject>(token);
                        Assert.Equal(1, Convert.ToInt32(row["KeyValueBoolean"], CultureInfo.InvariantCulture));
                        break;
                    case ArchiveKeyValueColumn.Long:
                        Assert.NotNull(row["KeyValueLong"]);
                        break;
                    case ArchiveKeyValueColumn.Integer:
                    case ArchiveKeyValueColumn.Date:
                    default:
                        throw new InvalidOperationException($"Unexpected column for {declared.Key}.");
                }
            }

            Assert.Equal(8, seen.Count);
        }

        private static async Task FlagAsync(ModelScaffold scaffold)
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

        private async Task<EngineModelState> SnapshotAsync()
        {
            await ModelSync.SettleAsync(Model.TenantRegistryId);

            var json = await WaitAsync(
                "SELECT \"Json\"::text FROM \"EntityAnalysisModelEngineSnapshot\" WHERE \"EntityAnalysisModelId\" = @model AND \"Deleted\" = 0 ORDER BY \"Id\" DESC LIMIT 1",
                Model.ModelId);

            return JsonConvert.DeserializeObject<EngineModelState>(json!)!;
        }

        private static byte[] Request()
        {
            return Encoding.UTF8.GetBytes($$"""
                                            {
                                              "TxnId": "{{Guid.NewGuid():N}}",
                                              "TxnDateTime": "{{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ss.fffZ}}",
                                              "AccountId": "G{{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}}-000123",
                                              "AccountType": "Personal",
                                              "Currency": "usd",
                                              "CurrencyAmount": 4.5,
                                              "Channel": "CardNotPresent",
                                              "Trusted": false,
                                              "IP": "10.1.2.3",
                                              "BusinessName": "Robert Mugabe Trading Limited",
                                              "PrecomputedScore": 0.42,
                                              "RelationshipManagerEmail": "manager@example.com",
                                              "Region": "EMEA",
                                              "AccountLatitude": 51.5074,
                                              "AccountLongitude": -0.1278
                                            }
                                            """);
        }

        private static async Task ApplySeedAsync()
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

        private static async Task WaitForKeysAsync(Guid entryGuid, int count)
        {
            var deadline = DateTime.UtcNow.AddSeconds(90);

            while (DateTime.UtcNow < deadline
                   && await ScalarAsync(
                       "SELECT count(*) FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid",
                       ("guid", entryGuid)) < count)
            {
                await Task.Delay(500);
            }
        }

        private static async Task<Dictionary<string, object?>> KeyRowAsync(Guid entryGuid, int processingTypeId,
            string key)
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand(
                "SELECT \"KeyValueString\", \"KeyValueFloat\", \"KeyValueBoolean\", \"KeyValueLong\" FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid AND \"ProcessingTypeId\" = @type AND \"Key\" = @key AND \"Deleted\" = 0",
                connection);
            command.Parameters.AddWithValue("guid", entryGuid);
            command.Parameters.AddWithValue("type", (short)processingTypeId);
            command.Parameters.AddWithValue("key", key);

            await using var reader = await command.ExecuteReaderAsync();

            Assert.True(await reader.ReadAsync(), $"No key row for {key}.");

            var row = new Dictionary<string, object?>();

            for (var i = 0; i < reader.FieldCount; i++)
            {
                row[reader.GetName(i)] = await reader.IsDBNullAsync(i) ? null : reader.GetValue(i);
            }

            return row;
        }

        private static async Task<string?> WaitAsync(string sql, object value)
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

        private static async Task<long> ScalarAsync(string sql, params (string Name, object Value)[] parameters)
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