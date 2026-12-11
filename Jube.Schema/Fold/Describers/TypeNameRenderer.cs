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

using System.Text;
using PgSqlParser;

namespace Jube.Schema.Fold.Describers
{
    internal static class TypeNameRenderer
    {
        private static readonly Dictionary<string, string> aliases = new(StringComparer.Ordinal)
        {
            { "int2", "smallint" },
            { "smallint", "smallint" },
            { "int4", "integer" },
            { "int", "integer" },
            { "integer", "integer" },
            { "int8", "bigint" },
            { "bigint", "bigint" },
            { "float4", "real" },
            { "real", "real" },
            { "float8", "double precision" },
            { "bool", "boolean" },
            { "boolean", "boolean" },
            { "varchar", "character varying" },
            { "bpchar", "character" },
            { "numeric", "numeric" },
            { "decimal", "numeric" },
            { "timestamptz", "timestamp with time zone" },
            { "timetz", "time with time zone" },
            { "varbit", "bit varying" }
        };

        public static string Render(TypeName type)
        {
            var names = type.Names.Select(n => n.String.Sval).ToList();

            if (names.Count > 1 && (names[0] == "pg_catalog" || names[0] == QualifiedNames.DefaultSchema))
            {
                names.RemoveAt(0);
            }

            var name = string.Join(".", names);
            var modifiers = type.Typmods.Select(Modifier).ToList();
            var builder = new StringBuilder();

            switch (name)
            {
                case "timestamp":
                    builder.Append("timestamp").Append(Modifiers(modifiers)).Append(" without time zone");

                    break;
                case "timestamptz":
                    builder.Append("timestamp").Append(Modifiers(modifiers)).Append(" with time zone");

                    break;
                case "time":
                    builder.Append("time").Append(Modifiers(modifiers)).Append(" without time zone");

                    break;
                case "timetz":
                    builder.Append("time").Append(Modifiers(modifiers)).Append(" with time zone");

                    break;
                default:
                    builder.Append(aliases.GetValueOrDefault(name, name)).Append(Modifiers(modifiers));

                    break;
            }

            for (var i = 0; i < type.ArrayBounds.Count; i++)
            {
                builder.Append("[]");
            }

            return builder.ToString();
        }

        public static bool IsSerial(TypeName type, out string underlying)
        {
            underlying = string.Empty;

            var last = type.Names.Select(n => n.String.Sval).LastOrDefault();

            switch (last)
            {
                case "serial" or "serial4":
                    underlying = "integer";

                    return true;
                case "bigserial" or "serial8":
                    underlying = "bigint";

                    return true;
                case "smallserial" or "serial2":
                    underlying = "smallint";

                    return true;
                default:
                    return false;
            }
        }

        private static string Modifier(Node node)
        {
            return node.NodeCase switch
            {
                Node.NodeOneofCase.AConst when node.AConst.Ival != null => node.AConst.Ival.Ival.ToString(),
                Node.NodeOneofCase.AConst when node.AConst.Sval != null => node.AConst.Sval.Sval,
                Node.NodeOneofCase.Integer => node.Integer.Ival.ToString(),
                _ => ExpressionText.Render(node)
            };
        }

        private static string Modifiers(List<string> modifiers)
        {
            return modifiers.Count == 0 ? string.Empty : "(" + string.Join(",", modifiers) + ")";
        }
    }
}
