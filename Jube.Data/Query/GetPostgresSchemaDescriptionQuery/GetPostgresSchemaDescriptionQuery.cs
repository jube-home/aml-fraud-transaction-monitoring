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

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Query.GetPostgresSchemaDescriptionQuery.Models;
using Npgsql;

namespace Jube.Data.Query.GetPostgresSchemaDescriptionQuery
{
    public sealed class GetPostgresSchemaDescriptionQuery(string connectionString)
    {
        public const string StorageOptionSeparator = "\u001f";

        public const string VisibleRelation = """
                                              n.nspname NOT IN ('pg_catalog', 'information_schema') AND n.nspname NOT LIKE 'pg_toast%' AND n.nspname NOT LIKE 'pg_temp%'
                                              AND NOT EXISTS (SELECT 1 FROM pg_depend d WHERE d.classid = 'pg_class'::regclass AND d.objid = c.oid AND d.deptype = 'e')
                                              """;

        public const string SchemasStatement = """
                                               SELECT nspname FROM pg_namespace n
                                               WHERE nspname NOT IN ('pg_catalog', 'information_schema') AND nspname NOT LIKE 'pg_toast%' AND nspname NOT LIKE 'pg_temp%'
                                               ORDER BY 1
                                               """;

        public const string ExtensionsStatement = "SELECT extname FROM pg_extension ORDER BY 1";

        public const string RelationsStatement = $"""
                                                  SELECT n.nspname, c.relname, c.relkind::text, pn.nspname, parent.relname,
                                                         CASE WHEN c.relispartition THEN pg_get_expr(c.relpartbound, c.oid) END,
                                                         CASE WHEN c.relkind = 'p' THEN pg_get_partkeydef(c.oid) END,
                                                         array_to_string(c.reloptions, chr(31)), obj_description(c.oid, 'pg_class')
                                                  FROM pg_class c
                                                  JOIN pg_namespace n ON n.oid = c.relnamespace
                                                  LEFT JOIN pg_inherits i ON i.inhrelid = c.oid AND c.relispartition
                                                  LEFT JOIN pg_class parent ON parent.oid = i.inhparent
                                                  LEFT JOIN pg_namespace pn ON pn.oid = parent.relnamespace
                                                  WHERE c.relkind IN ('r', 'p') AND {VisibleRelation}
                                                  ORDER BY n.nspname, c.relname
                                                  """;

        public const string ColumnsStatement = $"""
                                                SELECT n.nspname, c.relname, a.attnum::int, a.attname, format_type(a.atttypid, a.atttypmod), a.attnotnull,
                                                       pg_get_expr(d.adbin, d.adrelid), a.attidentity::text, a.attgenerated::text,
                                                       col_description(c.oid, a.attnum)
                                                FROM pg_attribute a
                                                JOIN pg_class c ON c.oid = a.attrelid
                                                JOIN pg_namespace n ON n.oid = c.relnamespace
                                                LEFT JOIN pg_attrdef d ON d.adrelid = a.attrelid AND d.adnum = a.attnum
                                                WHERE a.attnum > 0 AND NOT a.attisdropped AND c.relkind IN ('r', 'p') AND {VisibleRelation}
                                                ORDER BY n.nspname, c.relname, a.attnum
                                                """;

        public const string ConstraintsStatement = $"""
                                                    SELECT n.nspname, c.relname, k.conname, pg_get_constraintdef(k.oid, true)
                                                    FROM pg_constraint k
                                                    JOIN pg_class c ON c.oid = k.conrelid
                                                    JOIN pg_namespace n ON n.oid = c.relnamespace
                                                    WHERE k.contype IN ('p', 'u', 'f', 'c') AND c.relkind IN ('r', 'p') AND k.conparentid = 0 AND {VisibleRelation}
                                                    ORDER BY n.nspname, c.relname, k.conname
                                                    """;

        public const string IndexesStatement = $"""
                                                SELECT n.nspname, c.relname, ic.relname, pg_get_indexdef(i.indexrelid), i.indisvalid,
                                                       obj_description(i.indexrelid, 'pg_class')
                                                FROM pg_index i
                                                JOIN pg_class ic ON ic.oid = i.indexrelid
                                                JOIN pg_class c ON c.oid = i.indrelid
                                                JOIN pg_namespace n ON n.oid = c.relnamespace
                                                WHERE c.relkind IN ('r', 'p') AND {VisibleRelation}
                                                  AND NOT EXISTS (SELECT 1 FROM pg_constraint k WHERE k.conindid = i.indexrelid AND k.contype IN ('p', 'u', 'x'))
                                                  AND NOT c.relispartition
                                                ORDER BY n.nspname, ic.relname
                                                """;

        public const string ApplicationSchemaStatement = "SELECT current_schema()::text";

        public const string AppliedVersionsStatement = "SELECT \"Version\" FROM \"VersionInfo\" ORDER BY 1";

        public async Task<PostgresSchemaDescriptionRows> ExecuteAsync(CancellationToken token = default)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(token).ConfigureAwait(false);

            await using var transaction = await connection.BeginTransactionAsync(token).ConfigureAwait(false);

            await using (var readOnly = new NpgsqlCommand("SET TRANSACTION READ ONLY", connection, transaction))
            {
                await readOnly.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }

            var schemas = await ReadAsync(connection, transaction, SchemasStatement, r => r.GetString(0), token)
                .ConfigureAwait(false);

            var extensions = await ReadAsync(connection, transaction, ExtensionsStatement, r => r.GetString(0), token)
                .ConfigureAwait(false);

            var relations = await ReadAsync(connection, transaction, RelationsStatement,
                    r => new PostgresSchemaDescriptionRelationRow(r.GetString(0), r.GetString(1), r.GetString(2),
                        Text(r, 3), Text(r, 4), Text(r, 5), Text(r, 6), Text(r, 7), Text(r, 8)), token)
                .ConfigureAwait(false);

            var columns = await ReadAsync(connection, transaction, ColumnsStatement,
                r => new PostgresSchemaDescriptionColumnRow(r.GetString(0), r.GetString(1), r.GetInt32(2),
                    r.GetString(3), r.GetString(4), r.GetBoolean(5), Text(r, 6), r.GetString(7), r.GetString(8),
                    Text(r, 9)), token).ConfigureAwait(false);

            var constraints = await ReadAsync(connection, transaction, ConstraintsStatement,
                r => new PostgresSchemaDescriptionConstraintRow(r.GetString(0), r.GetString(1), r.GetString(2),
                    r.GetString(3)), token).ConfigureAwait(false);

            var indexes = await ReadAsync(connection, transaction, IndexesStatement,
                r => new PostgresSchemaDescriptionIndexRow(r.GetString(0), r.GetString(1), r.GetString(2),
                    r.GetString(3), r.GetBoolean(4), Text(r, 5)), token).ConfigureAwait(false);

            var applicationSchema = await ReadAsync(connection, transaction, ApplicationSchemaStatement,
                r => r.GetString(0), token).ConfigureAwait(false);

            return new PostgresSchemaDescriptionRows(schemas, extensions, relations, columns, constraints, indexes,
                applicationSchema[0]);
        }

        public async Task<IReadOnlyList<long>> ReadAppliedVersionsAsync(CancellationToken token = default)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(token).ConfigureAwait(false);

            await using var transaction = await connection.BeginTransactionAsync(token).ConfigureAwait(false);

            await using (var readOnly = new NpgsqlCommand("SET TRANSACTION READ ONLY", connection, transaction))
            {
                await readOnly.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }

            return await ReadAsync(connection, transaction, AppliedVersionsStatement, r => r.GetInt64(0), token)
                .ConfigureAwait(false);
        }

        private static string Text(NpgsqlDataReader reader, int ordinal)
        {
            return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        }

        private static async Task<List<T>> ReadAsync<T>(NpgsqlConnection connection, NpgsqlTransaction transaction,
            string sql, System.Func<NpgsqlDataReader, T> map, CancellationToken token)
        {
            await using var command = new NpgsqlCommand(sql, connection, transaction);

            command.CommandTimeout = 60;

            await using var reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false);

            var rows = new List<T>();

            while (await reader.ReadAsync(token).ConfigureAwait(false))
            {
                rows.Add(map(reader));
            }

            return rows;
        }
    }
}