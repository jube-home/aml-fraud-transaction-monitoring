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
using System.Text;

namespace Jube.Service.AskJoobyConversation
{
    public static class AskJoobyConversationCursor
    {
        public const int MaximumCharacters = 64;

        public static string Format(DateTime activityDate, int id)
        {
            var text = activityDate.Ticks.ToString(CultureInfo.InvariantCulture) + ":"
                                                                                 + id.ToString(CultureInfo.InvariantCulture);

            return Convert.ToBase64String(Encoding.ASCII.GetBytes(text)).TrimEnd('=').Replace('+', '-')
                .Replace('/', '_');
        }

        public static bool TryParse(string? cursor, out DateTime activityDate, out int id)
        {
            activityDate = default;
            id = 0;

            if (string.IsNullOrEmpty(cursor) || cursor.Length > MaximumCharacters)
            {
                return false;
            }

            var padded = cursor.Replace('-', '+').Replace('_', '/');
            padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');

            var bytes = new byte[padded.Length];

            if (!Convert.TryFromBase64String(padded, bytes, out var written))
            {
                return false;
            }

            var parts = Encoding.ASCII.GetString(bytes, 0, written).Split(':');

            if (parts.Length != 2
                || !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
                || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out id)
                || ticks > DateTime.MaxValue.Ticks || id < 1)
            {
                return false;
            }

            activityDate = new DateTime(ticks, DateTimeKind.Unspecified);

            return true;
        }
    }
}