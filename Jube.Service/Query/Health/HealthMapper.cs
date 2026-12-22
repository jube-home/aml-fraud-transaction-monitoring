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

using Jube.Dto.Options;
using Jube.Dto.Query.Health;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Service.Query.Health
{
    public static class HealthMapper
    {
        public const int MaximumSubjectLength = 500;

        public static HealthDto ToDto(FirstResponderWindow window, IReadOnlyList<IFirstResponderCheckSource> sources,
            IReadOnlyList<FirstResponderSourceOutcome> outcomes, IReadOnlyCollection<int> families,
            FirstResponderThresholdSet? thresholds, TimeSpan elapsed)
        {
            var applied = thresholds ?? FirstResponderThresholdSet.Empty;
            var rows = new List<HealthCheckDto>();
            var timedOut = 0;
            var errored = 0;

            for (var i = 0; i < sources.Count; i++)
            {
                var outcome = outcomes[i];
                var checks = sources[i].Checks.Where(w => !FirstResponderSourceChecks.IsFailedKey(w.Key)
                                                          && (families.Count == 0 || families.Contains((int)w.Family)));

                if (outcome.Failed)
                {
                    if (outcome.TimedOut)
                    {
                        timedOut++;
                    }
                    else
                    {
                        errored++;
                    }

                    rows.AddRange(checks.Select(s => Failed(s, applied.For(s), outcome.TimedOut)));

                    continue;
                }

                var byKey = outcome.Evaluations.ToLookup(l => l.Check.Key, StringComparer.Ordinal);

                foreach (var check in checks)
                {
                    var evaluations = byKey[check.Key].ToList();

                    if (evaluations.Count == 0)
                    {
                        rows.Add(Row(check, applied.For(check), HealthCheckStatus.NoData, null, null, null));

                        continue;
                    }

                    rows.AddRange(evaluations.Select(Evaluated));
                }
            }

            var alerts = rows.Count(c => c is { Breached: true, SeverityId: (int)FirstResponderSeverity.Alert });

            return new HealthDto
            {
                Breach = alerts > 0,
                EvaluatedDate = window.To,
                WindowFromDate = window.From,
                WindowToDate = window.To,
                CatalogueHash = FirstResponderCatalogue.Hash,
                ThresholdHash = applied.Hash,
                ThresholdsUnavailable = thresholds is null,
                ChecksEvaluated = rows.Count(c => c.Value is not null),
                AlertsBreached = alerts,
                NotesBreached = rows.Count(c => c.Breached && c.SeverityId != (int)FirstResponderSeverity.Alert),
                SourcesTimedOut = timedOut,
                SourcesErrored = errored,
                ElapsedMilliseconds = (long)elapsed.TotalMilliseconds,
                Checks = rows
            };
        }

        public static HealthDto AsCached(HealthDto source)
        {
            return Copy(source, true, source.Checks);
        }

        public static HealthDto WithoutSubjects(HealthDto source)
        {
            return Copy(source, source.Cached, [.. source.Checks.Select(s => Copy(s, null))]);
        }

        private static HealthCheckDto Evaluated(FirstResponderEvaluation evaluation)
        {
            var status = !evaluation.Threshold.Active
                ? HealthCheckStatus.Muted
                : evaluation.Matched
                    ? HealthCheckStatus.Breached
                    : HealthCheckStatus.Ok;

            return Row(evaluation.Check, evaluation.Threshold, status, evaluation.Observation.Subject,
                evaluation.Observation.Value, evaluation.Observation.SampleCount);
        }

        private static HealthCheckDto Failed(FirstResponderCheck check, FirstResponderResolvedThreshold threshold,
            bool timedOut)
        {
            return Row(check, threshold, timedOut ? HealthCheckStatus.TimedOut : HealthCheckStatus.Errored, null,
                null, null);
        }

        private static HealthCheckDto Row(FirstResponderCheck check, FirstResponderResolvedThreshold threshold,
            HealthCheckStatus status, string? subject, double? value, long? sampleCount)
        {
            return new HealthCheckDto
            {
                Check = check.Key,
                FamilyId = (int)check.Family,
                SeverityId = (int)check.Severity,
                Subject = subject is null || subject.Length <= MaximumSubjectLength
                    ? subject
                    : subject[..MaximumSubjectLength],
                Value = value,
                ComparisonId = (int)check.Comparison,
                Threshold = threshold.Value,
                ThresholdSourceId = (int)threshold.Source,
                Unit = check.Unit,
                SampleCount = sampleCount,
                StatusId = (int)status,
                Breached = status == HealthCheckStatus.Breached,
                Timeout = status == HealthCheckStatus.TimedOut,
                Errored = status == HealthCheckStatus.Errored
            };
        }

        private static HealthDto Copy(HealthDto source, bool cached, List<HealthCheckDto> checks)
        {
            return new HealthDto
            {
                Breach = source.Breach,
                EvaluatedDate = source.EvaluatedDate,
                WindowFromDate = source.WindowFromDate,
                WindowToDate = source.WindowToDate,
                Cached = cached,
                CatalogueHash = source.CatalogueHash,
                ThresholdHash = source.ThresholdHash,
                ThresholdsUnavailable = source.ThresholdsUnavailable,
                ChecksEvaluated = source.ChecksEvaluated,
                AlertsBreached = source.AlertsBreached,
                NotesBreached = source.NotesBreached,
                SourcesTimedOut = source.SourcesTimedOut,
                SourcesErrored = source.SourcesErrored,
                ElapsedMilliseconds = source.ElapsedMilliseconds,
                Checks = checks
            };
        }

        private static HealthCheckDto Copy(HealthCheckDto source, string? subject)
        {
            return new HealthCheckDto
            {
                Check = source.Check,
                FamilyId = source.FamilyId,
                SeverityId = source.SeverityId,
                Subject = subject,
                Value = source.Value,
                ComparisonId = source.ComparisonId,
                Threshold = source.Threshold,
                ThresholdSourceId = source.ThresholdSourceId,
                Unit = source.Unit,
                SampleCount = source.SampleCount,
                StatusId = source.StatusId,
                Breached = source.Breached,
                Timeout = source.Timeout,
                Errored = source.Errored
            };
        }
    }
}