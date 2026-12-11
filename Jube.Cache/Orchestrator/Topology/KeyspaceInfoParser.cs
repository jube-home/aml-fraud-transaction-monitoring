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

namespace Jube.Cache.Orchestrator.Topology
{
    public static class KeyspaceInfoParser
    {
        public static bool TryParse(string info, out bool holdsKeys)
        {
            holdsKeys = false;

            if (string.IsNullOrWhiteSpace(info))
            {
                return false;
            }

            var recognised = info.TrimStart().StartsWith("# Keyspace", StringComparison.OrdinalIgnoreCase);

            foreach (var (database, summary) in InfoReplyReader.Read(info))
            {
                if (!database.StartsWith("db", StringComparison.OrdinalIgnoreCase)
                    || !TryReadKeys(summary, out var keys))
                {
                    continue;
                }

                recognised = true;
                holdsKeys |= keys > 0;
            }

            return recognised;
        }

        private static bool TryReadKeys(string summary, out long keys)
        {
            keys = 0;
            const string prefix = "keys=";

            var part = summary.Split(',', StringSplitOptions.TrimEntries)
                .FirstOrDefault(value => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

            return part != null
                   && long.TryParse(part.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture,
                       out keys);
        }
    }
}
