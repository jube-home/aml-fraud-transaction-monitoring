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

using Jube.Dto.Query.CaseKeyJournal;

namespace Jube.CaseRisk.Journal
{
    public static class DistributionCalculator
    {
        public const int MinimumBins = 5;
        public const int MaximumBins = 40;
        private const double FenceMultiple = 1.5;

        public static IReadOnlyList<CaseKeyJournalDistributionReport> Compute(IReadOnlyList<CaseKeyJournalEvent> events,
            IReadOnlyList<string> measures)
        {
            return
            [
                .. measures
                    .Select(field => (Field: field, Present: events.Where(e => e.Measures.ContainsKey(field)).ToList()))
                    .Where(item => item.Present.Count > 0)
                    .Select(item => (item.Field, item.Present,
                        Sorted: RobustStatistics.Sorted(item.Present.Select(e => e.Measures[item.Field]))))
                    .Where(item => item.Sorted.Length > 0)
                    .Select(item => Build(item.Field, item.Sorted,
                        item.Present.OrderByDescending(e => e.At).ThenByDescending(e => e.Id).First()
                            .Measures[item.Field]))
            ];
        }

        public static CaseKeyJournalDistributionReport Build(string field, double[] sorted, double latest)
        {
            var q1 = RobustStatistics.Quantile(sorted, 0.25);
            var q3 = RobustStatistics.Quantile(sorted, 0.75);
            var iqr = q3 - q1;
            var lower = q1 - FenceMultiple * iqr;
            var upper = q3 + FenceMultiple * iqr;

            var below = sorted.Count(value => value <= latest);
            var percentile = sorted.Length == 0 ? 0 : (double)below / sorted.Length;

            return new CaseKeyJournalDistributionReport(field, sorted.Length, sorted[0], sorted[^1], sorted.Average(),
                RobustStatistics.Quantile(sorted, 0.5), RobustStatistics.Quantile(sorted, 0.05),
                RobustStatistics.Quantile(sorted, 0.95), Bins(sorted, iqr),
                new CaseKeyJournalBoxSummary(q1, RobustStatistics.Quantile(sorted, 0.5), q3, lower, upper,
                    sorted.Count(value => value < lower || value > upper)), latest, percentile);
        }

        public static IReadOnlyList<CaseKeyJournalDistributionBin> Bins(double[] sorted, double iqr)
        {
            var range = sorted[^1] - sorted[0];

            if (range == 0)
            {
                return [new CaseKeyJournalDistributionBin(sorted[0], sorted[0], sorted.Length)];
            }

            var width = iqr > 0 ? 2 * iqr / Math.Cbrt(sorted.Length) : range / Math.Ceiling(Math.Sqrt(sorted.Length));
            var count = Math.Clamp((int)Math.Ceiling(range / width), MinimumBins, MaximumBins);
            var step = range / count;
            var counts = new int[count];

            foreach (var value in sorted)
            {
                counts[Math.Min(count - 1, (int)((value - sorted[0]) / step))]++;
            }

            return
            [
                .. Enumerable.Range(0, count)
                    .Select(index => new CaseKeyJournalDistributionBin(sorted[0] + index * step,
                        sorted[0] + (index + 1) * step,
                        counts[index]))
            ];
        }
    }
}