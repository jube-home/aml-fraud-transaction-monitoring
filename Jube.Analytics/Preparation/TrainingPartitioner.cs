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

using Jube.Analytics.Models;
using Jube.Analytics.Preparation.Models;

namespace Jube.Analytics.Preparation
{
    public static class TrainingPartitioner
    {
        public static byte[] Assign(double[] labels, double validationFraction, double testFraction, int seed)
        {
            var split = DataSplit.Split(labels, 1d - validationFraction - testFraction, validationFraction,
                testFraction, seed);
            var partitions = new byte[labels.Length];

            foreach (var row in split.Validation)
            {
                partitions[row] = (byte)PartitionKind.Validation;
            }

            foreach (var row in split.Test)
            {
                partitions[row] = (byte)PartitionKind.Test;
            }

            return partitions;
        }

        public static DataSplitIndices Indices(byte[] partitions)
        {
            return new DataSplitIndices(Of(PartitionKind.Train), Of(PartitionKind.Validation),
                Of(PartitionKind.Test));

            int[] Of(PartitionKind kind)
            {
                return [.. Enumerable.Range(0, partitions.Length).Where(row => partitions[row] == (byte)kind)];
            }
        }
    }
}
