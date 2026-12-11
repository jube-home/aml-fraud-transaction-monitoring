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

using PgSqlParser;

namespace Jube.Schema.Fold.Describers
{
    internal static class QualifiedNames
    {
        public const string DefaultSchema = "public";

        public static (string? Schema, string Name) FromRangeVar(RangeVar variable)
        {
            return (string.IsNullOrEmpty(variable.Schemaname) ? null : variable.Schemaname, variable.Relname);
        }

        public static IReadOnlyList<string> Names(Node? node)
        {
            if (node == null)
            {
                return [];
            }

            return node.NodeCase switch
            {
                Node.NodeOneofCase.List => node.List.Items.SelectMany(Names).ToList(),
                Node.NodeOneofCase.String => [node.String.Sval],
                Node.NodeOneofCase.ObjectWithArgs => node.ObjectWithArgs.Objname.SelectMany(Names).ToList(),
                _ => []
            };
        }

        public static (string? Schema, string Name) FromNames(IReadOnlyList<string> names)
        {
            return names.Count switch
            {
                0 => (null, string.Empty),
                1 => (null, names[0]),
                _ => (names[^2], names[^1])
            };
        }

        public static bool IsTemporarySchema(string? schema)
        {
            return schema != null && (schema == "pg_temp" || schema.StartsWith("pg_temp_", StringComparison.Ordinal));
        }

        public static string Resolve(string? schema)
        {
            return string.IsNullOrEmpty(schema) ? DefaultSchema : schema;
        }
    }
}
