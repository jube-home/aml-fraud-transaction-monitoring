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

using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Jube.Data.QueryBuilder
{
    public static class BuilderIsoDate
    {
        private static readonly Regex iso = new(
            @"^(\d{4})-(\d{2})-(\d{2})(?:[T ](\d{2}):(\d{2})(?::(\d{2})(?:\.(\d+))?)?)?(Z|z|[+-]\d{2}:?\d{2})?$",
            RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        public static string Normalise(string text)
        {
            var match = iso.Match(text.Trim());

            if (!match.Success)
            {
                return null;
            }

            var year = Number(match, 1);
            var month = Number(match, 2);
            var day = Number(match, 3);
            var hour = Number(match, 4);
            var minute = Number(match, 5);
            var second = Number(match, 6);
            var fraction = match.Groups[7].Success ? match.Groups[7].Value : string.Empty;
            var milliseconds = fraction.Length == 0
                ? 0
                : int.Parse(fraction.PadRight(3, '0')[..3], CultureInfo.InvariantCulture);

            if (year < 1 || month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month) ||
                hour > 23 || minute > 59 || second > 59)
            {
                return null;
            }

            var offset = TimeSpan.Zero;
            var zone = match.Groups[8].Value;

            if (zone.Length > 1)
            {
                var digits = zone.Replace(":", string.Empty);
                var hours = int.Parse(digits.AsSpan(1, 2), CultureInfo.InvariantCulture);
                var minutes = int.Parse(digits.AsSpan(3, 2), CultureInfo.InvariantCulture);

                if (hours > 14 || minutes > 59)
                {
                    return null;
                }

                offset = new TimeSpan(hours, minutes, 0) * (digits[0] == '-' ? -1 : 1);
            }

            try
            {
                var utc = new DateTimeOffset(year, month, day, hour, minute, second, milliseconds, offset).UtcDateTime;

                return utc.ToString("yyyy-MM-dd'T'HH:mm:ss.FFF'Z'", CultureInfo.InvariantCulture);
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
        }

        private static int Number(Match match, int group)
        {
            return match.Groups[group].Success
                ? int.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture)
                : 0;
        }
    }
}