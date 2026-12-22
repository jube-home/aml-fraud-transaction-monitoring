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

using Jube.Analytics.Preparation;
using System;
using System.Linq;
using log4net;

namespace Jube.Engine.Exhaustive.Preparation
{
    internal class DatasetBalancer(ILog log, Random seeded)
    {
        internal void DatasetSymmetry(double[][] inData, double[] inOutputs, out double[][] outData,
            out double[] outOutputs)
        {
            var countPositive = (int)inOutputs.Sum();
            var countNegative = inOutputs.Length - countPositive;
            DatasetSymmetry(inData, inOutputs, Math.Min(countPositive, countNegative), out outData, out outOutputs);
        }

        internal void DatasetSymmetry(double[][] inData, double[] inOutputs, int targetPerClass,
            out double[][] outData, out double[] outOutputs)
        {
            var countPositive = (int)inOutputs.Sum();
            var countNegative = inOutputs.Length - countPositive;

            if (log.IsInfoEnabled)
            {
                log.Info(
                    $"Exhaustive Training: There are {countPositive} values in the affirmative and " +
                    $"{countNegative} values in the negative, against a target per class of {targetPerClass}.");
            }

            var kept = ClassBalancer.Downsample(inOutputs, targetPerClass, seeded);
            var symmetricData = kept.Select(row => inData[row]).ToArray();
            var symmetricOutputs = kept.Select(row => inOutputs[row]).ToArray();

            if (log.IsInfoEnabled)
            {
                log.Info(
                    $"Exhaustive Training: Has rebuilt the array and it is now {symmetricOutputs.Length} records long. Setting output variables.");
            }

            outData = symmetricData;
            outOutputs = symmetricOutputs;

            if (log.IsInfoEnabled)
            {
                log.Info("Exhaustive Training: Set output variables. Symmetry concluded.");
            }
        }
    }
}