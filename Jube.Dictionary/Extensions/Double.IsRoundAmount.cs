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
            "Checks if the value is an exact multiple of a given amount, e.g. a suspiciously round transaction amount.")]
        public static bool IsRoundAmount(this double @this,
            [Description("The multiple to test against (e.g. 100 or 1000).")]
            double nearest)
        {
            if (nearest <= 0)
            {
                return false;
            }

            var remainder = Math.Abs(@this % nearest);
            var tolerance = nearest * 1e-9;

            return remainder < tolerance || nearest - remainder < tolerance;
        }
    }
}