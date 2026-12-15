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
            "Returns the first non-zero digit of the value, ignoring sign and magnitude, the input to a Benford's Law check. Zero, infinity and NaN give 0.")]
        public static int LeadingSignificantDigit(this double @this)
        {
            var value = Math.Abs(@this);

            if (value == 0 || !double.IsFinite(value))
            {
                return 0;
            }

            while (value < 1)
            {
                value *= 10;
            }

            while (value >= 10)
            {
                value /= 10;
            }

            return (int)value;
        }
    }
}