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

namespace Jube.Schema.Recording
{
    public static class DataOnlyMigrations
    {
        private static readonly Dictionary<long, string> reasons = new()
        {
            {
                20250405191701,
                "Renames legacy keys in Redis through the cache service and issues no database statements."
            },
            {
                20260706133100,
                "Renames counter keys in Redis through the cache service and issues no database statements."
            }
        };

        public static bool TryGetReason(long version, out string reason)
        {
            return reasons.TryGetValue(version, out reason!);
        }

        public static IReadOnlyCollection<long> Versions => [.. reasons.Keys.OrderBy(v => v)];
    }
}