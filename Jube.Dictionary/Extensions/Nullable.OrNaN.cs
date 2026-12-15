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
        extension(double? @this)
        {
            [Description(
                "Reads a nullable number, NaN when it is null or not finite. For an HTTP Adaptation, HttpAdaptation.Name.OrNaN(), without .Value, which does not compile.")]
            public double OrNaN()
            {
                return @this.HasValue ? CalculationSupport.Finite(@this.Value) : double.NaN;
            }

            [Description(
                "Reads a nullable number, zero when it is null or not finite. Use it only where a missing value should read as zero.")]
            public double OrZero()
            {
                return @this.HasValue && double.IsFinite(@this.Value) ? @this.Value : 0;
            }
        }
    }
}