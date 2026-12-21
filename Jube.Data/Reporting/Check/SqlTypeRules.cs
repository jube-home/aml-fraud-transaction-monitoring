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

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Jube.Data.Reporting.Check.Models;

namespace Jube.Data.Reporting.Check
{
    internal static partial class SqlTypeRules
    {
        private static readonly HashSet<string> booleanWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "t", "tr", "tru", "true", "f", "fa", "fal", "fals", "false", "y", "ye", "yes", "n", "no", "on", "of",
            "off", "1", "0"
        };

        private static readonly HashSet<string> dateTimeWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "now", "today", "tomorrow", "yesterday", "infinity", "-infinity", "epoch", "allballs"
        };

        [GeneratedRegex(@"^[+-]?\d+$")]
        private static partial Regex IntegerPattern();

        [GeneratedRegex(@"^[+-]?(\d+\.?\d*|\.\d+)([eE][+-]?\d+)?$")]
        private static partial Regex NumberPattern();

        [GeneratedRegex("^[0-9a-fA-F]{32}$")]
        private static partial Regex HexPattern();

        public static SqlTypeCategory CategoryOf(string typeName, string typeCategory)
        {
            return typeName switch
            {
                "bool" => SqlTypeCategory.Bool,
                "uuid" => SqlTypeCategory.Uuid,
                "json" or "jsonb" => SqlTypeCategory.Json,
                "money" => SqlTypeCategory.Other,
                _ => typeCategory switch
                {
                    "N" => SqlTypeCategory.Numeric,
                    "S" => SqlTypeCategory.Text,
                    "D" => SqlTypeCategory.DateTime,
                    "A" => SqlTypeCategory.Array,
                    _ => SqlTypeCategory.Other
                }
            };
        }

        public static SqlTypeCategory CategoryOfTypeName(string typeName)
        {
            return typeName switch
            {
                "int2" or "int4" or "int8" or "numeric" or "float4" or "float8" or "oid" => SqlTypeCategory.Numeric,
                "text" or "varchar" or "bpchar" or "name" => SqlTypeCategory.Text,
                "bool" => SqlTypeCategory.Bool,
                "timestamp" or "timestamptz" or "date" or "time" or "timetz" => SqlTypeCategory.DateTime,
                "uuid" => SqlTypeCategory.Uuid,
                "json" or "jsonb" => SqlTypeCategory.Json,
                _ => SqlTypeCategory.Other
            };
        }

        public static string DisplayName(string typeName)
        {
            return typeName switch
            {
                "int2" => "smallint",
                "int4" => "integer",
                "int8" => "bigint",
                "float4" => "real",
                "float8" => "double precision",
                "bool" => "boolean",
                "timestamptz" => "timestamp with time zone",
                _ => typeName
            };
        }

        public static string Name(SqlTypeCategory category)
        {
            return category switch
            {
                SqlTypeCategory.Numeric => "number",
                SqlTypeCategory.Text => "text",
                SqlTypeCategory.Bool => "boolean",
                SqlTypeCategory.DateTime => "date and time",
                SqlTypeCategory.Uuid => "uuid",
                SqlTypeCategory.Json => "json",
                SqlTypeCategory.Array => "array",
                SqlTypeCategory.UntypedString => "text",
                _ => "unknown"
            };
        }

        public static bool Clash(SqlExprType left, SqlExprType right)
        {
            return left.IsKnownScalar && right.IsKnownScalar && left.Category != right.Category;
        }

        public static bool LiteralInvalid(string literal, string typeName)
        {
            var text = literal.Trim();

            return typeName switch
            {
                "int2" => !FitsInteger(text, short.MinValue, short.MaxValue),
                "int4" => !FitsInteger(text, int.MinValue, int.MaxValue),
                "int8" or "oid" => !FitsInteger(text, long.MinValue, long.MaxValue),
                "numeric" => !(NumberPattern().IsMatch(text) ||
                               text.Equals("NaN", StringComparison.OrdinalIgnoreCase)),
                "float4" or "float8" => !(NumberPattern().IsMatch(text) || text.ToLowerInvariant() is "nan"
                    or "infinity" or "-infinity" or "+infinity" or "inf" or "-inf" or "+inf"),
                "bool" => !booleanWords.Contains(text),
                "uuid" => !HexPattern().IsMatch(text.Trim('{', '}').Replace("-", string.Empty)),
                "date" or "timestamp" or "timestamptz" => text.Length > 0 && !HasDigit(text) &&
                                                          !dateTimeWords.Contains(text),
                _ => false
            };
        }

        private static bool HasDigit(string text)
        {
            return text.Any(char.IsDigit);
        }

        private static bool FitsInteger(string text, long minimum, long maximum)
        {
            return IntegerPattern().IsMatch(text) && long.TryParse(text, NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out var value) && value >= minimum && value <= maximum;
        }
    }
}