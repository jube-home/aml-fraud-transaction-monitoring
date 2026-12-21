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
            "Replaces the value being tested with the value divided by the argument; a zero divisor errors the pipeline.")]
        public static Flow<double> DividedBy(this Flow<double> flow,
            [Description("The number to divide by.")]
            double divisor)
        {
            if (flow.IsDecided)
            {
                return flow;
            }

            return divisor == 0
                ? flow.Decide(FlowOutcome.Errored, "Division by zero.")
                : flow.Carry(flow.Value / divisor);
        }

        [Description("The value divided by the divisor, NaN if undefined.")]
        public static double DividedBy(this double value, [Description("The number to divide by.")] double divisor)
        {
            return CalculationSupport.Finite(value / divisor);
        }
    }
}