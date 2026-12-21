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
        [Description("Replaces the value being tested with the value times the argument.")]
        public static Flow<double> Times(this Flow<double> flow,
            [Description("The number to multiply by.")]
            double factor)
        {
            return flow.Carry(flow.Value * factor);
        }

        [Description("The value times the argument, NaN if undefined.")]
        public static double Times(this double value, [Description("The number to multiply by.")] double factor)
        {
            return CalculationSupport.Finite(value * factor);
        }
    }
}