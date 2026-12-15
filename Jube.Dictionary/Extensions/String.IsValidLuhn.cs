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

namespace Jube.Dictionary.Extensions
{
    public static partial class Extensions
    {
        [Description(
            "Checks if the string is a numeric string with a valid Luhn checksum digit, validates card numbers, IMEI numbers, etc.")]
        public static bool IsValidLuhn(this string? @this)
        {
            if (string.IsNullOrEmpty(@this) || @this.Length < 2)
            {
                return false;
            }

            var sum = 0;
            var doubleDigit = false;

            for (var i = @this.Length - 1; i >= 0; i--)
            {
                var c = @this[i];

                if (!char.IsDigit(c))
                {
                    return false;
                }

                var digit = c - '0';

                if (doubleDigit)
                {
                    digit *= 2;

                    if (digit > 9)
                    {
                        digit -= 9;
                    }
                }

                sum += digit;
                doubleDigit = !doubleDigit;
            }

            return sum % 10 == 0;
        }
    }
}