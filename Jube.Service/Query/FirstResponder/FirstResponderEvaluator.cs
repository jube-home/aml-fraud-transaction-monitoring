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

using Jube.Dto.Options;

namespace Jube.Service.Query.FirstResponder
{
    public static class FirstResponderEvaluator
    {
        public static bool Matches(FirstResponderComparison comparison, double value, double threshold)
        {
            if (double.IsNaN(value) || double.IsNaN(threshold))
            {
                return false;
            }

            return comparison switch
            {
                FirstResponderComparison.Above => value > threshold,
                FirstResponderComparison.Below => value < threshold,
                FirstResponderComparison.AtOrAbove => value >= threshold,
                FirstResponderComparison.AtOrBelow => value <= threshold,
                _ => false
            };
        }

        public static double Share(double? part, double? whole)
        {
            return part is null || whole is null || whole.Value <= 0 ? double.NaN : part.Value / whole.Value * 100d;
        }

        public static double? ShareOf(double? part, double? whole, double minimumWhole)
        {
            return part is null || whole is null || whole.Value <= 0 || whole.Value < minimumWhole
                ? null
                : part.Value / whole.Value * 100d;
        }

        public static double Finite(double value)
        {
            return double.IsInfinity(value) ? double.NaN : value;
        }
    }
}
