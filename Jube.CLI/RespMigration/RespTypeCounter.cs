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

namespace Jube.CLI.RespMigration
{
    using System.Collections.Concurrent;
    using System.Globalization;

    public sealed class RespTypeCounter
    {
        private readonly ConcurrentDictionary<string, long> counts = new(StringComparer.Ordinal);

        public long Total => counts.Values.Sum();

        public void Add(string type)
        {
            counts.AddOrUpdate(type, 1, (_, current) => current + 1);
        }

        public long Count(string type)
        {
            return counts.GetValueOrDefault(type);
        }

        public string Describe()
        {
            if (counts.IsEmpty)
            {
                return "none";
            }

            return string.Join(", ",
                counts.OrderBy(o => o.Key, StringComparer.Ordinal)
                    .Select(s => s.Key + " " + s.Value.ToString("N0", CultureInfo.InvariantCulture)));
        }
    }
}
