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
    public static class NotableCalculator
    {
        public const double DefaultThreshold = 3;
        public const int DefaultMaximumRows = 200;

        public static CaseKeyJournalNotableReport Compute(IReadOnlyList<CaseKeyJournalEvent> events,
            IReadOnlyList<string> measures,
            double threshold = DefaultThreshold, int maximumRows = DefaultMaximumRows)
        {
            var fits = measures.ToDictionary(field => field, field => RobustStatistics.Fit(
                events.Where(e => e.Measures.ContainsKey(field)).Select(e => e.Measures[field])));

            var rows = new List<CaseKeyJournalNotableRow>();

            foreach (var evt in events)
            {
                var reasons = new List<CaseKeyJournalNotableReason>();

                foreach (var field in measures)
                {
                    if (!evt.Measures.TryGetValue(field, out var value))
                    {
                        continue;
                    }

                    var fit = fits[field];
                    var z = RobustStatistics.ZScore(fit, value);

                    if (z is { } score && Math.Abs(score) >= threshold)
                    {
                        reasons.Add(new CaseKeyJournalNotableReason(field, value, fit.Median, score));
                    }
                }

                if (reasons.Count == 0)
                {
                    continue;
                }

                var ordered = reasons.OrderByDescending(reason => Math.Abs(reason.Z)).ToList();

                rows.Add(new CaseKeyJournalNotableRow(evt.Id, Math.Abs(ordered[0].Z), ordered[0].Field, ordered));
            }

            return new CaseKeyJournalNotableReport(
                [
                    .. measures.Select(field => new CaseKeyJournalFieldNorm(field, fits[field].Count,
                        Finite(fits[field].Median),
                        Finite(fits[field].Scale), fits[field].Confident))
                ],
                [.. rows.OrderByDescending(row => row.Score).ThenByDescending(row => row.Id).Take(maximumRows)],
                [.. measures.Where(field => fits[field].Count > 0 && !fits[field].Confident)]);
        }

        private static double Finite(double value)
        {
            return double.IsFinite(value) ? value : 0;
        }
    }
}