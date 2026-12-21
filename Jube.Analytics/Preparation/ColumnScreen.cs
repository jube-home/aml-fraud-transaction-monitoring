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

using Jube.Analytics.Preparation.Models;

namespace Jube.Analytics.Preparation
{
    public static class ColumnScreen
    {
        public static IReadOnlyList<int> NeverVarying(double[][] rows, int columns)
        {
            return
            [
                .. Enumerable.Range(0, columns)
                    .Where(column => rows.All(row => row[column].Equals(rows[0][column])))
            ];
        }

        public static IReadOnlyList<int> SeparatingAlone(double[][] rows, double[] labels, int columns,
            double area = 0.98)
        {
            var positives = (long)labels.Sum();
            var negatives = labels.Length - positives;

            if (positives == 0 || negatives == 0)
            {
                return [];
            }

            return
            [
                .. Enumerable.Range(0, columns).Where(column =>
                {
                    var under = AreaUnderCurve(rows, labels, column, positives, negatives);

                    return under >= area || under <= 1 - area;
                })
            ];
        }

        public static IReadOnlyList<CorrelatedPair> Correlated(double[][] rows, int columns,
            double threshold = 0.95)
        {
            var centred = Enumerable.Range(0, columns).Select(column =>
            {
                var mean = rows.Length == 0 ? 0d : rows.Average(row => row[column]);

                return rows.Select(row => row[column] - mean).ToArray();
            }).ToArray();
            var lengths = centred.Select(column => Math.Sqrt(column.Sum(value => value * value))).ToArray();
            var pairs = new List<CorrelatedPair>();

            for (var first = 0; first < columns; first++)
            {
                for (var second = first + 1; second < columns; second++)
                {
                    if (!(lengths[first] > 0 && lengths[second] > 0))
                    {
                        continue;
                    }

                    var product = 0d;

                    for (var row = 0; row < rows.Length; row++)
                    {
                        product += centred[first][row] * centred[second][row];
                    }

                    var correlation = product / (lengths[first] * lengths[second]);

                    if (Math.Abs(correlation) >= threshold)
                    {
                        pairs.Add(new CorrelatedPair(first, second, correlation));
                    }
                }
            }

            return pairs;
        }

        private static double AreaUnderCurve(double[][] rows, double[] labels, int column, long positives,
            long negatives)
        {
            var ordered = rows.Select((row, index) => (Value: row[column], Label: labels[index]))
                .OrderBy(pair => pair.Value)
                .ToArray();

            var rankSum = 0d;

            for (var start = 0; start < ordered.Length;)
            {
                var end = start;

                while (end + 1 < ordered.Length && ordered[end + 1].Value.Equals(ordered[start].Value))
                {
                    end++;
                }

                var rank = (start + end) / 2d + 1;

                for (var at = start; at <= end; at++)
                {
                    rankSum += rank * ordered[at].Label;
                }

                start = end + 1;
            }

            return (rankSum - (double)positives * (positives + 1) / 2d) / (positives * (double)negatives);
        }
    }
}
