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

using System.Globalization;
using Jube.Dto.Options;
using Jube.Dto.Query.CaseSearch;
using Jube.Service.Query.CaseSearch.Models;

namespace Jube.Service.Query.CaseSearch
{
    internal static class CaseSearchColumnMapper
    {
        public static List<CaseSearchColumnDto> Columns(IReadOnlyList<CaseSearchColumn> columns) =>
        [
            .. columns
                .Where(c => c.Shown)
                .Select(c => new CaseSearchColumnDto { Field = c.Field, Label = c.Label, KindId = (int)c.Kind })
        ];

        public static List<object?> Values(IReadOnlyList<CaseSearchColumn> columns, IReadOnlyList<object> raw)
        {
            var values = new List<object?>();

            for (var index = 0; index < columns.Count && index < raw.Count; index++)
            {
                if (columns[index].Shown)
                {
                    values.Add(Value(columns[index].Kind, raw[index]));
                }
            }

            return values;
        }

        private static object? Value(CaseSearchColumnKind kind, object? value)
        {
            if (value is null or DBNull)
            {
                return null;
            }

            return kind switch
            {
                CaseSearchColumnKind.Text => Convert.ToString(value, CultureInfo.InvariantCulture),
                CaseSearchColumnKind.Number => value is double or float or decimal
                    ? Convert.ToDouble(value, CultureInfo.InvariantCulture)
                    : Convert.ToInt64(value, CultureInfo.InvariantCulture),
                CaseSearchColumnKind.Date => Date(value),
                _ => value is bool flag ? flag ? 1L : 0L : Convert.ToInt64(value, CultureInfo.InvariantCulture)
            };
        }

        private static string Date(object value) => value switch
        {
            DateTimeOffset offset => offset.UtcDateTime.ToString("o", CultureInfo.InvariantCulture),
            DateTime date => DateTime.SpecifyKind(date, DateTimeKind.Utc).ToString("o", CultureInfo.InvariantCulture),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
        };
    }
}