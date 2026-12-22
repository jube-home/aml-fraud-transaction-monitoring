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

namespace Jube.Dictionary.Extensions
{
    public static partial class Extensions
    {
        [Description("The text as a number, NaN if it is not one, so it fits a rule that returns a number.")]
        public static double ToDoubleOrNaN(this string? @this)
        {
            return double.TryParse(@this, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                ? CalculationSupport.Finite(parsed)
                : double.NaN;
        }
    }
}