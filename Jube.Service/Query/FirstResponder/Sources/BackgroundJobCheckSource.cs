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

using Jube.Data.Context;
using Jube.Data.Query.GetFirstResponderBackgroundJobObservationsQuery;
using Jube.Data.Query.GetFirstResponderLastSampleDateQuery;
using Jube.Data.Query.GetFirstResponderLastSampleDateQuery.Models;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Service.Query.FirstResponder.Sources
{
    public sealed class BackgroundJobCheckSource : IFirstResponderCheckSource
    {
        public const string Source = "BackgroundJobs";
        public const string ConsecutiveFailures = "BackgroundJobs.ConsecutiveFailures";
        public const string RunningMinutes = "BackgroundJobs.RunningMinutes";
        public const string FailureShare = "BackgroundJobs.FailureShare";

        private static readonly IReadOnlyList<FirstResponderCheck> checks =
        [
            Alert(ConsecutiveFailures, FirstResponderComparison.AtOrAbove, 3, "count",
                "A background job keeps failing",
                "The number of runs in a row a background job had failed at its last sample in the window. Three or more is the point at which the platform itself logs the job as failing."),
            Alert(RunningMinutes, FirstResponderComparison.AtOrAbove, 10, "minutes",
                "A background job looks stuck",
                "How long a background job had been inside one cycle at its last sample in the window. Ten minutes is the platform's own default for calling a job stuck."),
            Alert(FailureShare, FirstResponderComparison.Above, 50, "percent",
                "Most runs of a background job failed",
                "The share of the runs a background job made in the window that failed."),
            FirstResponderSourceChecks.Freshness(Source, FirstResponderFamily.BackgroundJobs,
                "background job counters"),
            FirstResponderSourceChecks.Failed(Source, FirstResponderFamily.BackgroundJobs, "background jobs")
        ];

        public string Name => Source;

        public IReadOnlyList<FirstResponderCheck> Checks => checks;

        public static IReadOnlyList<FirstResponderObservation> Observe(
            IEnumerable<GetFirstResponderBackgroundJobObservationsQueryDto> rows)
        {
            var observations = new List<FirstResponderObservation>();

            foreach (var row in rows)
            {
                var subject = $"{row.Instance} / {row.Job}";

                if (row.ConsecutiveFailures is not null)
                {
                    observations.Add(new FirstResponderObservation(ConsecutiveFailures, subject,
                        row.ConsecutiveFailures.Value, row.Samples));
                }

                if (row.RunningMilliseconds is not null)
                {
                    observations.Add(new FirstResponderObservation(RunningMinutes, subject,
                        row.RunningMilliseconds.Value / 60000d, row.Samples));
                }

                var share = FirstResponderEvaluator.Share(row.Failures, row.Runs);

                if (!double.IsNaN(share))
                {
                    observations.Add(new FirstResponderObservation(FailureShare, subject, share, row.Samples));
                }
            }

            return observations;
        }

        public async Task<IReadOnlyList<FirstResponderObservation>> ObserveAsync(DbContext dbContext,
            FirstResponderWindow window, CancellationToken token = default)
        {
            var rows = await new GetFirstResponderBackgroundJobObservationsQuery(dbContext)
                .ExecuteAsync(window.From, window.To, token).ConfigureAwait(false);

            var last = await new GetFirstResponderLastSampleDateQuery(dbContext)
                .ExecuteAsync(FirstResponderSampledTable.BackgroundJobPerformanceCounter, window.To, token)
                .ConfigureAwait(false);

            var observations = new List<FirstResponderObservation>(Observe(rows));
            var freshness = FirstResponderSourceChecks.FreshnessObservation(Source, last.LastSampleDate, window, true);

            if (freshness is not null)
            {
                observations.Add(freshness);
            }

            return observations;
        }

        private static FirstResponderCheck Alert(string key, FirstResponderComparison comparison, double threshold,
            string unit, string title, string meaning)
        {
            return new FirstResponderCheck(key, FirstResponderFamily.BackgroundJobs, FirstResponderSeverity.Alert,
                comparison, threshold, unit, title, meaning);
        }
    }
}