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
        [Description("The steady growth rate per period that takes the previous value to this one.")]
        public static double CompoundGrowthRate(this double @this,
            [Description("The earlier value the change is measured from.")]
            double previous,
            [Description("The number of periods between the previous value and this one.")]
            double periods)
        {
            return previous > 0 && periods > 0 && @this > 0
                ? CalculationSupport.Finite(Math.Pow(@this / previous, 1.0 / periods) - 1)
                : double.NaN;
        }
    }
}