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

using System;
using System.Collections.Generic;
using System.Linq;
using Accord.Statistics;
using Accord.Statistics.Visualizations;
using Jube.Dto.Payload;

namespace Jube.Data.Helpers
{
    public static class SummaryStatistics
    {
        public const int StatementTimeoutSeconds = 10;

        public const int MaximumRows = 100000;

        public const int MaximumOutliers = 100;

        public static int Cap(int requested)
        {
            return Math.Clamp(requested, 1, MaximumRows);
        }

        public static ColumnStatistics Compute(double[] values)
        {
            if (values.Length == 0)
            {
                return new ColumnStatistics(0, 0, 0, 0, 0, [], 0, 0, 0, 0, 0, 0, []);
            }

            var histogram = new Histogram();
            histogram.Compute(values, 10);

            var standardDeviation = values.Length == 1 ? 0 : values.StandardDeviation();

            var sorted = (double[])values.Clone();
            Array.Sort(sorted);

            var firstQuartile = Quantile(sorted, 0.25);
            var thirdQuartile = Quantile(sorted, 0.75);
            var reach = 1.5 * (thirdQuartile - firstQuartile);
            var lowerFence = firstQuartile - reach;
            var upperFence = thirdQuartile + reach;
            var lowerWhisker = firstQuartile;
            var upperWhisker = thirdQuartile;
            var outliers = new List<double>();

            foreach (var value in sorted)
            {
                if (value < lowerFence || value > upperFence)
                {
                    outliers.Add(value);
                    continue;
                }

                lowerWhisker = Math.Min(lowerWhisker, value);
                upperWhisker = Math.Max(upperWhisker, value);
            }

            return new ColumnStatistics(
                values.Min(), values.Max(), values.Mean(), sorted.Median(true), standardDeviation,
                [.. histogram.Bins.Select(b => new HistogramBucket(Math.Round(b.Range.Min, 2), b.Value))],
                values.Length, firstQuartile, thirdQuartile, lowerWhisker, upperWhisker, outliers.Count,
                Sample(outliers));
        }

        private static double Quantile(double[] sorted, double probability)
        {
            var position = (sorted.Length - 1) * probability;
            var below = (int)Math.Floor(position);
            var above = (int)Math.Ceiling(position);

            return sorted[below] + (sorted[above] - sorted[below]) * (position - below);
        }

        private static double[] Sample(List<double> outliers)
        {
            if (outliers.Count <= MaximumOutliers)
            {
                return [.. outliers];
            }

            var step = (outliers.Count - 1) / (double)(MaximumOutliers - 1);

            return [.. Enumerable.Range(0, MaximumOutliers).Select(i => outliers[(int)Math.Round(i * step)])];
        }

        public static PayloadStatistics Build(IDictionary<string, double[]> columnValues)
        {
            return new PayloadStatistics(columnValues.ToDictionary(kv => kv.Key, kv => Compute(kv.Value)));
        }
    }
}