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

using Npgsql;

namespace Jube.Data.Query.GetApplicationSchemaStateQuery
{
    public sealed class GetApplicationSchemaStateQuery(string connectionString)
    {
        private const string Sql =
            """
            WITH configured AS (
                SELECT (pg_catalog.parse_ident(btrim(p.entry), false))[1] AS name, p.position
                FROM unnest(string_to_array(current_setting('search_path'), ',')) WITH ORDINALITY AS p(entry, position)
                WHERE btrim(p.entry, ' "') <> ''
            )
            SELECT ARRAY(SELECT name FROM configured ORDER BY position),
                   current_schema()::text,
                   ARRAY(SELECT n.nspname::text
                         FROM pg_catalog.pg_class c
                         JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
                         WHERE c.relname = 'VersionInfo'
                           AND c.relkind = 'r'
                           AND (n.nspname IN ('public', 'jube')
                                OR n.nspname::text IN (SELECT name FROM configured WHERE name <> '$user')))
            """;

        public GetApplicationSchemaStateQueryDto Execute()
        {
            using var connection = new NpgsqlConnection(connectionString);
            connection.Open();

            using var command = new NpgsqlCommand(Sql, connection);
            using var reader = command.ExecuteReader();
            reader.Read();

            return new GetApplicationSchemaStateQueryDto(reader.GetFieldValue<string[]>(0),
                reader.IsDBNull(1) ? null : reader.GetString(1), reader.GetFieldValue<string[]>(2));
        }
    }
}
