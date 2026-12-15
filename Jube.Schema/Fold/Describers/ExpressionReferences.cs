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

using System.Text.Json;
using PgSqlParser;

namespace Jube.Schema.Fold.Describers
{
    internal static class ExpressionReferences
    {
        public static IReadOnlyList<string> Columns(Node? expression)
        {
            if (expression == null)
            {
                return [];
            }

            using var document = JsonDocument.Parse(expression.ToString());

            var found = new List<string>();

            Walk(document.RootElement, found);

            return [.. found.Distinct(StringComparer.Ordinal)];
        }

        private static void Walk(JsonElement element, List<string> found)
        {
            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            switch (element.ValueKind)
            {
                case JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                    {
                        Walk(item, found);
                    }

                    break;
                case JsonValueKind.Object:
                    foreach (var property in element.EnumerateObject())
                    {
                        if (property.Name == "ColumnRef" && property.Value.TryGetProperty("fields", out var fields))
                        {
                            var last = fields.EnumerateArray()
                                .Select(f =>
                                    f.TryGetProperty("String", out var s) ? s.GetProperty("sval").GetString() : null)
                                .LastOrDefault(v => v != null);

                            if (last != null)
                            {
                                found.Add(last);
                            }
                        }

                        Walk(property.Value, found);
                    }

                    break;
            }
        }
    }
}