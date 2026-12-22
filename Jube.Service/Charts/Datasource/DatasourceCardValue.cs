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

using System.Collections;
using System.Globalization;

namespace Jube.Service.Charts.Datasource
{
    public static class DatasourceCardValue
    {
        public static object? Normalise(object? value)
        {
            return value switch
            {
                null => null,
                double d => double.IsFinite(d) ? d : null,
                float f => float.IsFinite(f) ? f : null,
                DateTime t => DateTime
                    .SpecifyKind(t, t.Kind == DateTimeKind.Local ? DateTimeKind.Local : DateTimeKind.Utc)
                    .ToUniversalTime()
                    .ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", CultureInfo.InvariantCulture),
                DateTimeOffset o => o.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
                    CultureInfo.InvariantCulture),
                TimeSpan span => span.ToString("c", CultureInfo.InvariantCulture),
                Guid guid => guid.ToString(),
                byte[] => null,
                string or bool or byte or sbyte or short or ushort or int or uint or long or ulong or decimal => value,
                IEnumerable items => items.Cast<object?>().Select(Normalise).ToList(),
                _ => Convert.ToString(value, CultureInfo.InvariantCulture)
            };
        }
    }
}