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
    public static class JournalSummaryCalculator
    {
        public static CaseKeyJournalSummary Compute(IReadOnlyList<CaseKeyJournalEvent> events,
            IReadOnlyList<string> measures)
        {
            if (events.Count == 0)
            {
                return new CaseKeyJournalSummary(0, null, null, 0, 0, 0, 0, []);
            }

            var fields = measures
                .Select(field => (Field: field, Present: events.Where(e => e.Measures.ContainsKey(field)).ToList()))
                .Where(item => item.Present.Count > 0)
                .Select(item => (item.Field, item.Present,
                    Values: item.Present.Select(e => e.Measures[item.Field]).Where(double.IsFinite).ToArray()))
                .Where(item => item.Values.Length > 0)
                .Select(item => new CaseKeyJournalFieldSummary(item.Field, item.Values.Length, item.Values.Sum(),
                    item.Values.Average(), RobustStatistics.Quantile(RobustStatistics.Sorted(item.Values), 0.5),
                    item.Values.Max(),
                    item.Present.OrderByDescending(e => e.At).ThenByDescending(e => e.Id).First()
                        .Measures[item.Field]))
                .ToList();

            return new CaseKeyJournalSummary(events.Count, events.Min(e => e.At), events.Max(e => e.At),
                events.Select(e => e.At.Date).Distinct().Count(), events.Sum(e => e.Activations),
                events.Count(e => e.Activations > 0), events.Max(e => e.Elevation), fields);
        }
    }
}