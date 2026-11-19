/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Data;
using Npgsql;
using Xunit;

namespace Jube.Test.Migrations
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class RebuildArchiveKeyIndexesAsPartialScriptTests(DatabaseFixture fx)
    {
        private const string ScriptPath = "Jube.Migrations/Scripts/RebuildArchiveKeyIndexesAsPartial.sql";

        private static readonly string[] Names =
        [
            "IX_ArchiveKey_Key_KeyValueString", "IX_ArchiveKey_Key_KeyValueInteger", "IX_ArchiveKey_Key_KeyValueFloat",
            "IX_ArchiveKey_Key_KeyValueBoolean", "IX_ArchiveKey_Key_KeyValueDate", "IX_ArchiveKey_EntryGuid"
        ];

        private async Task<NpgsqlConnection> OpenAsync()
        {
            var connection = new NpgsqlConnection(fx.ConnectionString);
            await connection.OpenAsync();

            return connection;
        }

        private async Task ExecuteAsync(NpgsqlConnection connection, string sql)
        {
            await using var command = new NpgsqlCommand(sql, connection);
            command.CommandTimeout = 0;
            await command.ExecuteNonQueryAsync();
        }

        private async Task MakeAllFullAsync(NpgsqlConnection connection)
        {
            foreach (var name in Names)
            {
                await ExecuteAsync(connection, $"drop index if exists public.\"{name}\"");
            }

            await ExecuteAsync(connection, "create index \"IX_ArchiveKey_Key_KeyValueString\" on public.\"ArchiveKey\" (\"Key\", \"KeyValueString\") include (\"EntityAnalysisModelInstanceEntryGuid\")");
            await ExecuteAsync(connection, "create index \"IX_ArchiveKey_Key_KeyValueInteger\" on public.\"ArchiveKey\" (\"Key\", \"KeyValueInteger\") include (\"EntityAnalysisModelInstanceEntryGuid\")");
            await ExecuteAsync(connection, "create index \"IX_ArchiveKey_Key_KeyValueFloat\" on public.\"ArchiveKey\" (\"Key\", \"KeyValueFloat\") include (\"EntityAnalysisModelInstanceEntryGuid\")");
            await ExecuteAsync(connection, "create index \"IX_ArchiveKey_Key_KeyValueBoolean\" on public.\"ArchiveKey\" (\"Key\", \"KeyValueBoolean\") include (\"EntityAnalysisModelInstanceEntryGuid\")");
            await ExecuteAsync(connection, "create index \"IX_ArchiveKey_Key_KeyValueDate\" on public.\"ArchiveKey\" (\"Key\", \"KeyValueDate\") include (\"EntityAnalysisModelInstanceEntryGuid\")");
        }

        [Fact]
        public async Task TheScriptReplacesTheCoveringIndexesWithPartialOnesAndStopsWhenThereIsNothingToDoAsync()
        {
            var script = await File.ReadAllTextAsync(Path.Combine(SqlScriptSteps.SolutionDirectory(), ScriptPath));

            await using var connection = await OpenAsync();
            await MakeAllFullAsync(connection);

            foreach (var (_, sql) in SqlScriptSteps.Split(script))
            {
                await ExecuteAsync(connection, sql);
            }

            await using var dbContext = fx.GetDbContext();

            var rows = await dbContext.QueryToListAsync<IndexRow>(
                "select c.relname as \"Name\", pg_get_indexdef(i.indexrelid) as \"Definition\", i.indisvalid as \"Valid\" " +
                "from pg_index i join pg_class c on c.oid = i.indexrelid " +
                "where i.indrelid = 'public.\"ArchiveKey\"'::regclass");

            foreach (var name in Names)
            {
                var row = rows.Single(r => r.Name == name);
                row.Valid.Should().BeTrue();
                row.Definition.Should().EndWith("WHERE (\"Deleted\" = 0)", $"{name} must be partial");
            }

            rows.Should().NotContain(r => r.Name.EndsWith("_Partial") || r.Name.EndsWith("_Invalid"));
            rows.Single(r => r.Name == "IX_ArchiveKey_Entry_Request").Definition.Should().NotContain("Deleted");

            var again = async () =>
            {
                foreach (var (_, sql) in SqlScriptSteps.Split(script))
                {
                    await ExecuteAsync(connection, sql);
                }
            };

            (await again.Should().ThrowAsync<PostgresException>()).Which.MessageText.Should().Contain("nothing to do");
        }

        public sealed class IndexRow
        {
            public string Name { get; set; } = null!;
            public string Definition { get; set; } = null!;
            public bool Valid { get; set; }
        }
    }
}
