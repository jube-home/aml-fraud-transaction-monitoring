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
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Npgsql;

namespace Jube.Test.Migrations
{
    internal sealed class ArchiveKeyUpgradeSeed(DatabaseFixture fx)
    {
        public const int RowsA = 12;
        public const int RowsB = 6;
        public const string Ciphertext = "ENC";
        public const string UniqueIndexName = "IX_ArchiveKey_Entry_Kind_Key";

        public static readonly DateTime SeenDate =
            new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Unspecified).AddTicks(1234560);

        private const string Script = """
                                      public class Group
                                      {
                                          [ReportTable]
                                          public string ScriptProp { get; set; }

                                          public string Other { get; set; }
                                      }
                                      """;

        private readonly List<int> inlineScriptIds = [];

        public string Suffix { get; } = Guid.NewGuid().ToString("N")[..8];

        public int TenantId { get; private set; }

        public int ModelA { get; private set; }

        public int ModelB { get; private set; }

        public List<Guid> GuidsA { get; } = [];

        public List<Guid> GuidsB { get; } = [];

        public string UnflaggedName => "Unflagged" + Suffix;

        public string OrphanName => "Orphan" + Suffix;

        public string UnflaggedIndex => "IX_Archive_Journal_Unflagged" + Suffix;

        public string OrphanIndex => "IX_Archive_Journal_Orphan" + Suffix;

        public int UnflaggedXPathId { get; private set; }

        public List<long> ArchiveIds { get; } = [];

        public IEnumerable<int> Models => [ModelA, ModelB];

        public IEnumerable<Guid> Guids => GuidsA.Concat(GuidsB);

        public async Task InitializeAsync()
        {
            await ExecuteAsync("DROP INDEX IF EXISTS \"IX_ArchiveKey_Entry_Kind_Key\"");

            await using var dbContext = fx.GetDbContext();

            TenantId = await dbContext.UserInTenant.Where(w => w.User == fx.Seed.UserWithPermission)
                .Select(s => s.TenantRegistryId).FirstAsync();

            ModelA = await ModelAsync("A");
            ModelB = await ModelAsync("B");

            await SeedFieldsAsync();

            for (var i = 0; i < RowsA; i++)
            {
                GuidsA.Add(await ArchiveAsync(ModelA, i, JsonA(i)));
            }

            for (var i = 0; i < RowsB; i++)
            {
                GuidsB.Add(await ArchiveAsync(ModelB, i, JsonB(i)));
            }

            await SeedKeysAsync(dbContext);
            await SeedIndexesAsync();
        }

        public async Task DisposeAsync()
        {
            await ExecuteAsync("DROP INDEX IF EXISTS \"IX_ArchiveKey_Entry_Request\"");

            var models = Models.ToArray();
            var guids = Guids.ToArray();

            foreach (var index in new[] { UnflaggedIndex, OrphanIndex })
            {
                await ExecuteAsync($"DROP INDEX IF EXISTS \"{index}\"");
            }

            await ExecuteAsync("DELETE FROM \"ArchiveKeyReindex\" WHERE \"EntityAnalysisModelId\" = ANY(@models)",
                ("models", models));
            await ExecuteAsync(
                "DELETE FROM \"ArchiveKeyVersion\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@guids)",
                ("guids", guids));
            await ExecuteAsync(
                "DELETE FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@guids)",
                ("guids", guids));
            await ExecuteAsync("DELETE FROM \"Archive\" WHERE \"EntityAnalysisModelId\" = ANY(@models)",
                ("models", models));
            await ExecuteAsync(
                "DELETE FROM \"EntityApproval\" WHERE \"EntityId\" = @id AND \"EntityApprovalKindId\" = 6",
                ("id", UnflaggedXPathId));
            await ExecuteAsync(
                "DELETE FROM \"EntityAnalysisModelRequestXpathVersion\" WHERE \"EntityAnalysisModelId\" = ANY(@models)",
                ("models", models));

            foreach (var table in new[]
                     {
                         "EntityAnalysisModelRequestXpath", "EntityAnalysisModelInlineFunction",
                         "EntityAnalysisModelAbstractionRule", "EntityAnalysisModelTtlCounter",
                         "EntityAnalysisModelAbstractionCalculation", "EntityAnalysisModelHttpAdaptation",
                         "EntityAnalysisModelActivationRule", "EntityAnalysisModelInlineScript"
                     })
            {
                await ExecuteAsync($"DELETE FROM \"{table}\" WHERE \"EntityAnalysisModelId\" = ANY(@models)",
                    ("models", models));
            }

            await ExecuteAsync("DELETE FROM \"EntityAnalysisInlineScript\" WHERE \"Id\" = ANY(@ids)",
                ("ids", inlineScriptIds.ToArray()));
            await ExecuteAsync("DELETE FROM \"EntityAnalysisModel\" WHERE \"Id\" = ANY(@models)", ("models", models));

            await ExecuteAsync(
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ArchiveKey_Entry_Kind_Key\" ON \"ArchiveKey\" (\"EntityAnalysisModelInstanceEntryGuid\", \"ProcessingTypeId\", \"Key\") WHERE \"Deleted\" = 0");
        }

        public string JsonA(int i)
        {
            var seen = i < 6 ? "\"SeenDate\":\"2026-03-04T05:06:07.1234560Z\"," : string.Empty;
            var quantity = i switch
            {
                9 => "\"Quantity\":\"x12\",",
                10 => string.Empty,
                _ => $"\"Quantity\":{i},"
            };
            var activation = i % 3 == 0 ? "\"activation\":{\"Rule\":{\"Visible\":1}}," : string.Empty;

            return "{\"payload\":{" +
                   $"\"AccountId\":\"A{i}\",\"Amount_Usd\":{(10.5 + i).ToString(CultureInfo.InvariantCulture)}," +
                   quantity + $"\"Approved\":{(i % 2 == 0 ? "true" : "false")}," + seen +
                   $"\"Secret\":\"{Ciphertext}{i}==\",\"{UnflaggedName}\":\"U{i}\",\"Fn\":4.5,\"ScriptProp\":\"S{i}\",\"OnlyB\":\"ob\",\"NotFlagged\":\"nf\"" +
                   "}," +
                   activation +
                   $"\"abstraction\":{{\"Shared\":{(2.25 + i).ToString(CultureInfo.InvariantCulture)}}}," +
                   $"\"ttlCounter\":{{\"Shared\":{7 + i}}}," +
                   "\"abstractionCalculation\":{\"Calc\":0.5}," +
                   "\"httpAdaptation\":{\"Http\":{\"value\":0.75}}}";
        }

        public static string JsonB(int i)
        {
            return $"{{\"payload\":{{\"AccountId\":\"B{i}\",\"OnlyB\":\"ob{i}\"}}}}";
        }

        public Task<long> ScalarAsync(string sql, params (string Name, object Value)[] parameters)
        {
            return ScalarAsync<long>(sql, parameters);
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

        private Task<int> ModelAsync(string label)
        {
            return ScalarAsync<int>("""
                                    INSERT INTO "EntityAnalysisModel" ("Name", "Guid", "Active", "Locked", "Deleted", "TenantRegistryId", "CreatedDate", "CreatedUser")
                                    VALUES (@name, @guid, 1, 0, 0, @tenant, now() at time zone 'utc', @user) RETURNING "Id"
                                    """, ("name", $"{DatabaseFixture.Prefix}Upgrade{label}{Suffix}"),
                ("guid", Guid.NewGuid()),
                ("tenant", TenantId), ("user", DatabaseFixture.Prefix));
        }

        private async Task SeedFieldsAsync()
        {
            foreach (var (name, dataType, reportTable, encryption) in new[]
                     {
                         ("AccountId", 1, 1, 0), ("Amount Usd", 3, 1, 0), ("Quantity", 2, 1, 0), ("Approved", 5, 1, 0),
                         ("SeenDate", 4, 1, 0), ("Secret", 1, 1, 1), (UnflaggedName, 1, 0, 0), ("NotFlagged", 1, 0, 0)
                     })
            {
                var id = await XPathAsync(ModelA, name, dataType, reportTable, encryption);

                if (name != UnflaggedName)
                {
                    continue;
                }

                UnflaggedXPathId = id;

                foreach (var version in new[] { 1, 2 })
                {
                    await ExecuteAsync("""
                                       INSERT INTO "EntityAnalysisModelRequestXpathVersion" ("EntityAnalysisModelRequestXpathId", "EntityAnalysisModelId", "Name", "DataTypeId", "Active", "Deleted", "ReportTable", "Version", "Guid", "CreatedDate", "CreatedUser")
                                       VALUES (@id, @model, @name, 1, 1, 0, 0, @version, @guid, now() at time zone 'utc', @user)
                                       """, ("id", id), ("model", ModelA), ("name", name), ("version", version),
                        ("guid", Guid.NewGuid()), ("user", DatabaseFixture.Prefix));
                }
            }

            await XPathAsync(ModelB, "AccountId", 1, 1, 0);
            await XPathAsync(ModelB, "OnlyB", 1, 1, 0);

            await ChildAsync("EntityAnalysisModelInlineFunction", ModelA, "Fn", ("ReturnDataTypeId", 3));
            await ChildAsync("EntityAnalysisModelAbstractionRule", ModelA, "Shared");
            await ChildAsync("EntityAnalysisModelTtlCounter", ModelA, "Shared");
            await ChildAsync("EntityAnalysisModelAbstractionCalculation", ModelA, "Calc");
            await ChildAsync("EntityAnalysisModelHttpAdaptation", ModelA, "Http");
            await ChildAsync("EntityAnalysisModelActivationRule", ModelA, "Rule");

            await using var dbContext = fx.GetDbContext();

            var scriptId = await dbContext.InsertWithInt32IdentityAsync(new EntityAnalysisInlineScript
            {
                Name = DatabaseFixture.Prefix + "Script" + Suffix, Code = Script, LanguageId = 2,
                CreatedDate = DateTime.UtcNow
            });

            inlineScriptIds.Add(scriptId);

            await dbContext.InsertAsync(new EntityAnalysisModelInlineScript
            {
                EntityAnalysisModelId = ModelA, EntityAnalysisInlineScriptId = scriptId,
                Name = DatabaseFixture.Prefix + "Registration" + Suffix, Active = 1, Locked = 0, Deleted = 0,
                Version = 1, Guid = Guid.NewGuid(), CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });
        }

        private Task<int> XPathAsync(int model, string name, int dataType, int reportTable, int encryption)
        {
            return ScalarAsync<int>("""
                                    INSERT INTO "EntityAnalysisModelRequestXpath" ("EntityAnalysisModelId", "Name", "DataTypeId", "XPath", "ReportTable", "EncryptionId", "Active", "Locked", "Deleted", "Version", "Guid", "CreatedDate", "CreatedUser")
                                    VALUES (@model, @name, @dataType, '$.x', @reportTable, @encryption, 1, 0, 0, 1, @guid, now() at time zone 'utc', @user) RETURNING "Id"
                                    """, ("model", model), ("name", name), ("dataType", dataType),
                ("reportTable", reportTable),
                ("encryption", encryption), ("guid", Guid.NewGuid()), ("user", DatabaseFixture.Prefix));
        }

        private Task<int> ChildAsync(string table, int model, string name, (string Column, int Value)? extra = null)
        {
            return ExecuteAsync($"""
                                 INSERT INTO "{table}" ("EntityAnalysisModelId", "Name", "ReportTable", "Active", "Locked", "Deleted", "Version", "Guid", "CreatedDate", "CreatedUser"{(extra.HasValue ? ", \"" + extra.Value.Column + "\"" : string.Empty)})
                                 VALUES (@model, @name, 1, 1, 0, 0, 1, @guid, now() at time zone 'utc', @user{(extra.HasValue ? ", " + extra.Value.Value.ToString(CultureInfo.InvariantCulture) : string.Empty)})
                                 """, ("model", model), ("name", name), ("guid", Guid.NewGuid()),
                ("user", DatabaseFixture.Prefix));
        }

        private async Task<Guid> ArchiveAsync(int model, int i, string json)
        {
            var guid = Guid.NewGuid();
            await using var dbContext = fx.GetDbContext();

            ArchiveIds.Add(await dbContext.InsertWithInt64IdentityAsync(new Archive
            {
                Json = json, EntityAnalysisModelInstanceEntryGuid = guid, EntryKeyValue = $"E{i}",
                EntityAnalysisModelId = model, ResponseElevation = 1, ActivationRuleCount = 0,
                CreatedDate = DateTime.UtcNow, ReferenceDate = DateTime.UtcNow, Version = 1
            }));

            return guid;
        }

        private Task<BulkCopyRowsCopied> SeedKeysAsync(DbContext dbContext)
        {
            var keys = new List<ArchiveKey>();

            for (var i = 0; i <= 2; i++)
            {
                keys.Add(Key(GuidsA[i], 1, "AccountId", s: $"A{i}"));
            }

            keys.Add(Key(GuidsA[3], 1, "AccountId", s: "WRONG"));
            keys.Add(Key(GuidsA[4], 1, "AccountId", s: "A4"));
            keys.Add(Key(GuidsA[4], 1, "AccountId", s: "A4"));
            keys.Add(Key(GuidsA[5], 5, "Shared", f: 2.25 + 5));
            keys.Add(Key(GuidsA[5], 5, "Shared", f: 2.25 + 5));
            keys.Add(Key(GuidsA[6], 1, "Quantity", i: 6));
            keys.Add(Key(GuidsA[6], 1, "Quantity", i: 6));
            keys.Add(Key(GuidsA[7], 1, "AccountId", s: "OLD", deleted: 1));
            keys.Add(Key(GuidsA[8], 3, "Fn", f: 4.5));
            keys.Add(Key(GuidsA[8], 3, "Fn", f: 4.5));

            for (var i = 0; i <= 4; i++)
            {
                keys.Add(Key(GuidsA[i], 5, "Shared", f: 2.25 + i));
                keys.Add(Key(GuidsA[i], 5, "Shared", l: 7 + i));
            }

            return dbContext.BulkCopyAsync(keys);
        }

        private static ArchiveKey Key(Guid guid, byte type, string key, string? s = null, int? i = null,
            double? f = null, long? l = null, byte deleted = 0)
        {
            return new ArchiveKey
            {
                EntityAnalysisModelInstanceEntryGuid = guid, ProcessingTypeId = type, Key = key,
                KeyValueString = s, KeyValueInteger = i, KeyValueFloat = f, KeyValueLong = l, Version = 1,
                Deleted = deleted, DeletedDate = deleted == 1 ? DateTime.UtcNow : null
            };
        }

        private async Task SeedIndexesAsync()
        {
            await ExecuteAsync("DROP INDEX IF EXISTS \"IX_ArchiveKey_Key_KeyValueFloat\"");
            await ExecuteAsync(
                "CREATE INDEX \"IX_ArchiveKey_Key_KeyValueFloat\" ON \"ArchiveKey\" (\"Key\", \"KeyValueFloat\") INCLUDE (\"EntityAnalysisModelInstanceEntryGuid\")");
            await ExecuteAsync("DROP INDEX IF EXISTS \"IX_ArchiveKey_Entry_Request\"");
            await ExecuteAsync(
                "CREATE INDEX \"IX_ArchiveKey_Entry_Request\" ON \"ArchiveKey\" (\"EntityAnalysisModelInstanceEntryGuid\", \"Key\") WHERE \"ProcessingTypeId\" = 1");

            foreach (var (name, index) in new[] { (UnflaggedName, UnflaggedIndex), (OrphanName, OrphanIndex) })
            {
                await ExecuteAsync(
                    $"CREATE INDEX \"{index}\" ON \"Archive\" (\"EntityAnalysisModelId\", ((\"Json\" -> 'payload') ->> '{name}'), \"Id\")");
            }
        }
    }
}