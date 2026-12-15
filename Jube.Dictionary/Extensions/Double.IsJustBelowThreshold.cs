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
            "Checks if the value is below a threshold but within a percentage margin of it, a classic structuring/smurfing indicator.")]
        public static bool IsJustBelowThreshold(this double @this,
            [Description("The threshold (e.g. a reporting limit).")]
            double threshold,
            [Description("The margin below the threshold, as a percentage of it.")]
            double marginPercent)
        {
            if (@this >= threshold)
            {
                return false;
            }

            var margin = threshold * (marginPercent / 100.0);

            return @this >= threshold - margin;
        }
    }
}