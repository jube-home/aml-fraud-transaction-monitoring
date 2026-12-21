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
using Jube.Migrations.ArchiveKeyUpgrade.Models;
using Npgsql;

namespace Jube.Migrations.ArchiveKeyUpgrade
{
    public sealed class ArchiveKeyUpgradeLookupIndexes(ArchiveKeyUpgradeSession session)
    {
        public const string LiveRowsSuffix = "_Partial";

        public static IReadOnlyList<string> Statements =>
            [.. indexes.Select(i => CreateSql(i.Name + LiveRowsSuffix, i.Definition))];

        private static readonly (string Name, string Definition)[] indexes =
        [
            ("IX_ArchiveKey_Key_KeyValueString",
                "(\"Key\", \"KeyValueString\") INCLUDE (\"EntityAnalysisModelInstanceEntryGuid\")"),
            ("IX_ArchiveKey_Key_KeyValueInteger",
                "(\"Key\", \"KeyValueInteger\") INCLUDE (\"EntityAnalysisModelInstanceEntryGuid\")"),
            ("IX_ArchiveKey_Key_KeyValueFloat",
                "(\"Key\", \"KeyValueFloat\") INCLUDE (\"EntityAnalysisModelInstanceEntryGuid\")"),
            ("IX_ArchiveKey_Key_KeyValueBoolean",
                "(\"Key\", \"KeyValueBoolean\") INCLUDE (\"EntityAnalysisModelInstanceEntryGuid\")"),
            ("IX_ArchiveKey_Key_KeyValueDate",
                "(\"Key\", \"KeyValueDate\") INCLUDE (\"EntityAnalysisModelInstanceEntryGuid\")"),
            ("IX_ArchiveKey_EntryGuid",
                "(\"EntityAnalysisModelInstanceEntryGuid\") INCLUDE (\"Key\", \"KeyValueString\", " +
                "\"KeyValueInteger\", \"KeyValueFloat\", \"KeyValueLong\", \"Version\")")
        ];

        private const string StateSql = """
                                        SELECT i.indisvalid AND i.indisready AS "Usable",
                                               pg_get_indexdef(i.indexrelid) LIKE '%WHERE ("Deleted" = 0)' AS "Partial"
                                        FROM pg_index i JOIN pg_class c ON c.oid = i.indexrelid
                                        WHERE c.relname = @name AND c.relnamespace = current_schema()::regnamespace
                                        """;

        public async Task RunAsync()
        {
            var built = new List<string>();

            foreach (var (name, definition) in indexes)
            {
                session.Token.ThrowIfCancellationRequested();

                var original = await StateAsync(name).ConfigureAwait(false);
                var replacement = await StateAsync(name + LiveRowsSuffix).ConfigureAwait(false);

                if (original is { Usable: true, Partial: true } || replacement is { Usable: true, Partial: true })
                {
                    continue;
                }

                var target = original is { Partial: true } || (original is null && replacement is null)
                    ? name
                    : name + LiveRowsSuffix;

                await BuildAsync(target, definition, target == name ? original : replacement).ConfigureAwait(false);
                built.Add(target);
            }

            session.Log(built.Count == 0
                ? "every ArchiveKey lookup already has an index filtered on live rows."
                : $"{built.Count} ArchiveKey lookup indexes filtered on live rows were built, leaving any existing " +
                  $"index in place: {string.Join(", ", built)}.");
        }

        private static string CreateSql(string name, string definition)
        {
            return $"CREATE INDEX CONCURRENTLY IF NOT EXISTS \"{name}\" ON \"ArchiveKey\" {definition} " +
                   "WHERE \"Deleted\" = 0";
        }

        private async Task BuildAsync(string name, string definition, ArchiveKeyUpgradeIndexState existing)
        {
            session.Log($"building {name}.");

            await session.ExecuteAsync(existing is null
                    ? CreateSql(name, definition)
                    : $"REINDEX INDEX CONCURRENTLY \"{name}\"")
                .ConfigureAwait(false);

            if (await StateAsync(name).ConfigureAwait(false) is not { Usable: true, Partial: true })
            {
                throw new InvalidOperationException(
                    $"The index {name} on ArchiveKey is not a valid index filtered on live rows. A database " +
                    "administrator has to examine it before the application is started again.");
            }
        }

        private async Task<ArchiveKeyUpgradeIndexState> StateAsync(string name)
        {
            var rows = await session.QueryAsync(StateSql,
                r => new ArchiveKeyUpgradeIndexState(r.GetBoolean(0), r.GetBoolean(1)),
                new NpgsqlParameter("name", name)).ConfigureAwait(false);

            return rows.Count == 0 ? null : rows[0];
        }
    }
}