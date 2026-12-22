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
using System.Threading.Tasks;
using Jube.Data.Poco;
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Engine.Integrity;
using Jube.Engine.Integrity.Models;
using Jube.Service.Query.ArchiveKeyReindex;
using Jube.Service.Query.ArchiveKeyReindex.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using LinqToDB.Async;
using LinqToDB.Data;
using Newtonsoft.Json;
using Npgsql;

namespace Jube.Test.Service.Query.ArchiveKeyReindex
{
    internal sealed class ArchiveKeyReindexScenario : IAsyncDisposable
    {
        public const string Ciphertext = "ENC";

        private readonly DatabaseFixture fx;

        private ArchiveKeyReindexScenario(DatabaseFixture fx)
        {
            this.fx = fx;
        }

        public string Suffix { get; } = Guid.NewGuid().ToString("N")[..8];

        public int TenantId { get; private set; }

        public int ModelId { get; private set; }

        public List<Guid> Guids { get; } = [];

        public string Instance(string label)
        {
            return $"{DatabaseFixture.Prefix}{label}{Suffix}";
        }

        public static async Task<ArchiveKeyReindexScenario> CreateAsync(DatabaseFixture fx)
        {
            var scenario = new ArchiveKeyReindexScenario(fx);

            scenario.TenantId = await scenario.ScalarAsync<int>("""
                                                                INSERT INTO "TenantRegistry" ("Name", "CreatedDate", "CreatedUser", "Active", "Locked", "Deleted", "Landlord", "Version")
                                                                VALUES (@name, now() at time zone 'utc', @user, 1, 0, 0, 0, 1) RETURNING "Id"
                                                                """,
                ("name", $"{DatabaseFixture.Prefix}ReindexTenant{scenario.Suffix}"),
                ("user", DatabaseFixture.Prefix));

            scenario.ModelId = await scenario.ScalarAsync<int>("""
                                                               INSERT INTO "EntityAnalysisModel" ("Name", "Guid", "Active", "Locked", "Deleted", "TenantRegistryId", "CreatedDate", "CreatedUser")
                                                               VALUES (@name, @guid, 1, 0, 0, @tenant, now() at time zone 'utc', @user) RETURNING "Id"
                                                               """,
                ("name", $"{DatabaseFixture.Prefix}Reindex{scenario.Suffix}"), ("guid", Guid.NewGuid()),
                ("tenant", scenario.TenantId), ("user", DatabaseFixture.Prefix));

            return scenario;
        }

        public ArchiveKeyReindexJob Job(ArchiveKeyReindexOptions options, string? connectionString = null)
        {
            return new ArchiveKeyReindexJob(connectionString ?? fx.ConnectionString, TestLog.NoOp, options);
        }

        public ArchiveKeyReindexReconciler Reconciler()
        {
            return new ArchiveKeyReindexReconciler(fx.ConnectionString, TestLog.NoOp);
        }

        public static EngineArchiveKey Declare(string name, int dataTypeId, Guid sourceGuid,
            ArchiveKeySourceKind kind = ArchiveKeySourceKind.EntityAnalysisModelRequestXPath)
        {
            var descriptor = ArchiveKeyKindDescriptor.For(kind);

            return new EngineArchiveKey((int)kind, sourceGuid, name, descriptor.ProcessingTypeId,
                (int)descriptor.ValueColumn(dataTypeId), descriptor.DataTypeId(dataTypeId),
                descriptor.PathSegments(name), (int)descriptor.Extraction);
        }

        public async Task NodeAsync(string instance, bool live = true)
        {
            await using var dbContext = fx.GetDbContext();

            await new EntityAnalysisModelSynchronisationNodeStatusEntryRepository(dbContext).UpsertHeartbeatAsync(
                new EntityAnalysisModelSynchronisationNodeStatusEntry
                    { Instance = instance, TenantRegistryId = TenantId });

            if (!live)
            {
                await ExecuteAsync(
                    "UPDATE \"EntityAnalysisModelSynchronisationNodeStatusEntry\" SET \"HeartbeatDate\" = now() at time zone 'utc' - interval '1 hour' WHERE \"Instance\" = @instance",
                    ("instance", instance));
            }
        }

        public async Task SnapshotAsync(string instance, params EngineArchiveKey[] keys)
        {
            var state = new EngineModelState(instance, ModelId, TenantId, true, DateTime.UtcNow, [], keys);

            await using var dbContext = fx.GetDbContext();

            await new EntityAnalysisModelEngineSnapshotRepository(dbContext).UpsertAsync(instance, TenantId, ModelId,
                JsonConvert.SerializeObject(state));
        }

        public async Task ArchiveAsync(int count, Func<int, string> json)
        {
            await using var dbContext = fx.GetDbContext();

            var rows = new List<Archive>(count);

            for (var i = 0; i < count; i++)
            {
                var guid = Guid.NewGuid();

                Guids.Add(guid);

                rows.Add(new Archive
                {
                    Json = json(i), EntityAnalysisModelInstanceEntryGuid = guid, EntryKeyValue = $"E{i}",
                    EntityAnalysisModelId = ModelId, ResponseElevation = 1, ActivationRuleCount = 0,
                    CreatedDate = DateTime.UtcNow, ReferenceDate = DateTime.UtcNow, Version = 1
                });
            }

            await dbContext.BulkCopyAsync(new BulkCopyOptions { BulkCopyType = BulkCopyType.ProviderSpecific }, rows);
        }

        public static string Payload(int i)
        {
            return "{\"payload\":{" + $"\"AccountId\":\"A{i}\"," +
                   $"\"Amount\":{(10.5 + i).ToString(CultureInfo.InvariantCulture)}," +
                   (i == 3 ? "\"Quantity\":\"x12\"," : $"\"Quantity\":{i},") + $"\"Secret\":\"{Ciphertext}{i}==\"" +
                   "}}";
        }

        public async Task<Data.Poco.ArchiveKeyReindex> RowAsync(Guid sourceGuid)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.ArchiveKeyReindex.FirstAsync(w =>
                w.EntityAnalysisModelId == ModelId && w.SourceGuid == sourceGuid && w.Deleted == 0);
        }

        public async Task<List<ArchiveKey>> KeysAsync(string key)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.ArchiveKey
                .Where(w => Guids.Contains(w.EntityAnalysisModelInstanceEntryGuid) && w.Key == key && w.Deleted == 0)
                .ToListAsync();
        }

        public Task UpdateRowAsync(Guid sourceGuid, string set, params (string Name, object Value)[] parameters)
        {
            return ExecuteAsync(
                $"UPDATE \"ArchiveKeyReindex\" SET {set} WHERE \"EntityAnalysisModelId\" = {ModelId} AND \"SourceGuid\" = @source",
                [.. parameters, ("source", sourceGuid)]);
        }

        public async Task<T> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters)
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = Command(sql, connection, parameters);

            return (T)Convert.ChangeType((await command.ExecuteScalarAsync())!, typeof(T),
                CultureInfo.InvariantCulture);
        }

        public async Task<int> ExecuteAsync(string sql, params (string Name, object Value)[] parameters)
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = Command(sql, connection, parameters);

            return await command.ExecuteNonQueryAsync();
        }

        public async ValueTask DisposeAsync()
        {
            var guids = Guids.ToArray();

            await ExecuteAsync(
                "DELETE FROM \"ArchiveKeyVersion\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@guids)",
                ("guids", guids));
            await ExecuteAsync(
                "DELETE FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@guids)",
                ("guids", guids));
            await ExecuteAsync("DELETE FROM \"Archive\" WHERE \"EntityAnalysisModelId\" = @model", ("model", ModelId));
            await ExecuteAsync("DELETE FROM \"ArchiveKeyReindex\" WHERE \"EntityAnalysisModelId\" = @model",
                ("model", ModelId));
            await ExecuteAsync(
                "DELETE FROM \"EntityAnalysisModelEngineSnapshot\" WHERE \"EntityAnalysisModelId\" = @model",
                ("model", ModelId));
            await ExecuteAsync(
                "DELETE FROM \"EntityAnalysisModelSynchronisationNodeStatusEntry\" WHERE \"TenantRegistryId\" = @tenant",
                ("tenant", TenantId));
            await ExecuteAsync("DELETE FROM \"EntityAnalysisModel\" WHERE \"Id\" = @model", ("model", ModelId));
        }

        private static NpgsqlCommand Command(string sql, NpgsqlConnection connection,
            (string Name, object Value)[] parameters)
        {
            var command = new NpgsqlCommand(sql, connection) { CommandTimeout = 0 };

            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }

            return command;
        }
    }
}