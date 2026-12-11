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

namespace Jube.Service.Invoke
{
    public static class IdempotencyKeyHeader
    {
        public const string Name = "Idempotency-Key";
        public const int MaximumLength = 255;

        public static bool TryParse(IReadOnlyList<string?>? values, out string? key)
        {
            key = null;

            if (values == null || values.Count == 0)
            {
                return true;
            }

            if (values.Count != 1)
            {
                return false;
            }

            var value = values[0]?.Trim() ?? string.Empty;

            if (value is ['"', .., '"'])
            {
                value = value[1..^1];
            }
            else if (value.Contains(','))
            {
                return false;
            }

            if (value.Length is 0 or > MaximumLength)
            {
                return false;
            }

            foreach (var character in value)
            {
                if (character is < ' ' or > '~' or '"' or '\\')
                {
                    return false;
                }
            }

            key = value;

            return true;
        }
    }
}
