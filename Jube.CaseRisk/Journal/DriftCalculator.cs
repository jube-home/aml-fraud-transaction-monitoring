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
    public static class DriftCalculator
    {
        public const int MinimumEvents = 40;
        public const int MinimumPerSide = 20;
        private const double CriticalConstant = 1.358;

        public static CaseKeyJournalDriftReport Compute(IReadOnlyList<CaseKeyJournalEvent> events,
            IReadOnlyList<string> measures)
        {
            if (events.Count < MinimumEvents)
            {
                return new CaseKeyJournalDriftReport(null, 0, 0, []);
            }

            var ordered = events.OrderBy(e => e.At).ThenBy(e => e.Id).ToList();
            var half = ordered.Count / 2;
            var prior = ordered.Take(half).ToList();
            var recent = ordered.Skip(half).ToList();
            var fields = measures
                .Select(field => (Field: field,
                    Before: RobustStatistics.Sorted(prior.Where(e => e.Measures.ContainsKey(field))
                        .Select(e => e.Measures[field])),
                    After: RobustStatistics.Sorted(recent.Where(e => e.Measures.ContainsKey(field))
                        .Select(e => e.Measures[field]))))
                .Where(item => item.Before.Length >= MinimumPerSide && item.After.Length >= MinimumPerSide)
                .Select(item =>
                {
                    var statistic = Kolmogorov(item.Before, item.After);
                    var critical = CriticalConstant * Math.Sqrt((item.Before.Length + item.After.Length) /
                                                                ((double)item.Before.Length * item.After.Length));
                    var fit = RobustStatistics.Fit(item.Before);
                    var priorMedian = RobustStatistics.Quantile(item.Before, 0.5);
                    var recentMedian = RobustStatistics.Quantile(item.After, 0.5);

                    return new CaseKeyJournalFieldDrift(item.Field, statistic, critical, statistic > critical,
                        priorMedian,
                        recentMedian, fit.Scale > 0 ? (recentMedian - priorMedian) / fit.Scale : null);
                }).ToList();

            return new CaseKeyJournalDriftReport(recent[0].At, prior.Count, recent.Count,
                [.. fields.OrderByDescending(item => item.Statistic)]);
        }

        public static double Kolmogorov(double[] first, double[] second)
        {
            var maximum = 0d;
            int i = 0, j = 0;

            while (i < first.Length && j < second.Length)
            {
                var value = Math.Min(first[i], second[j]);

                while (i < first.Length && first[i] <= value)
                {
                    i++;
                }

                while (j < second.Length && second[j] <= value)
                {
                    j++;
                }

                maximum = Math.Max(maximum, Math.Abs((double)i / first.Length - (double)j / second.Length));
            }

            return maximum;
        }
    }
}