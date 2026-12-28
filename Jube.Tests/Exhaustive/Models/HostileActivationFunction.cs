/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Threading;
using Accord.Neuro;

namespace Jube.Test.Exhaustive.Models
{
    public sealed class HostileActivationFunction : IActivationFunction
    {
        public static int Constructed;

        public HostileActivationFunction()
        {
            // codeql[cs/static-field-written-by-instance]
            Interlocked.Increment(ref Constructed);
        }

        public double Function(double x)
        {
            return x;
        }

        public double Derivative(double x)
        {
            return 1;
        }

        public double Derivative2(double y)
        {
            return 1;
        }
    }
}