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

namespace Jube.Analytics.Preparation
{
    public static class ClassBalancer
    {
        public static int[] Downsample(double[] labels, int targetPerClass, Random random)
        {
            var positives = (int)labels.Sum();
            var removed = new HashSet<int>();

            Remove(1, positives);
            Remove(0, labels.Length - positives);

            return [.. Enumerable.Range(0, labels.Length).Where(row => !removed.Contains(row))];

            void Remove(double classValue, int held)
            {
                var excess = held - targetPerClass;

                while (excess > 0)
                {
                    var row = random.Next(0, labels.Length);

                    if (Math.Abs(labels[row] - classValue) < 0.0001 && removed.Add(row))
                    {
                        excess--;
                    }
                }
            }
        }
    }
}
