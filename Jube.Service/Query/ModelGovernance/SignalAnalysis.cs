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

using Jube.Data.Query.GetModelMonitoringThresholdsQuery;
using Jube.Data.Query.GetModelSignalAnalysisQuery;
using Jube.Dto.Options;
using Jube.Dto.Query.ModelGovernance;

namespace Jube.Service.Query.ModelGovernance
{
    public static class SignalAnalysis
    {
        public const int MinimumDays = 1;
        public const int MaximumDays = 366;

        public static ModelGovernanceSignalAnalysisDto Build(int days, DateTime from,
            IReadOnlyCollection<string?> modelTags,
            IReadOnlyCollection<string> rules, IReadOnlyCollection<GetModelMonitoringThresholdsQueryDto> thresholds,
            IReadOnlyCollection<GetModelSignalAnalysisQueryDto> counted)
        {
            var tags = modelTags.Where(t => !string.IsNullOrEmpty(t)).Select(t => t!)
                .Concat(counted.Where(c => c.Tag != null).Select(c => c.Tag).Order(StringComparer.Ordinal))
                .Distinct(StringComparer.Ordinal).ToList();
            var column = tags.Select((tag, index) => (tag, index)).ToDictionary(t => t.tag, t => t.index,
                StringComparer.Ordinal);

            var transactions = counted
                .Where(c => c is { SourceId: GetModelSignalAnalysisQuery.AllTransactions, Tag: null })
                .ToDictionary(c => c.Month ?? string.Empty, c => c.Observed, StringComparer.Ordinal);
            var months = transactions.Keys.Where(m => m.Length > 0).OrderDescending(StringComparer.Ordinal).ToList();

            List<(short SourceId, string Name, GetModelMonitoringThresholdsQueryDto? Score)> signals =
            [
                (GetModelSignalAnalysisQuery.AllTransactions, string.Empty, null),
                .. rules.Select(rule =>
                    ((short)ModelDriftSource.ActivationRule, rule, (GetModelMonitoringThresholdsQueryDto?)null)),
                .. counted.Where(c => c.SourceId == (short)ModelDriftSource.ActivationRule)
                    .Select(c => c.Name).Distinct(StringComparer.Ordinal).Except(rules, StringComparer.Ordinal)
                    .Order(StringComparer.Ordinal)
                    .Select(rule => ((short)ModelDriftSource.ActivationRule, rule,
                        (GetModelMonitoringThresholdsQueryDto?)null)),
                .. thresholds.Select(score =>
                    (score.SourceId, score.ScoreName, (GetModelMonitoringThresholdsQueryDto?)score))
            ];

            var bySignal = counted.ToLookup(c => (c.SourceId, c.Name ?? string.Empty, c.Month ?? string.Empty));
            var rows = new List<ModelGovernanceSignalRowDto>();

            foreach (var signal in signals)
            {
                foreach (var month in months.Prepend(string.Empty))
                {
                    var found = bySignal[(signal.SourceId, signal.Name, month)].ToList();
                    var counts = found.FirstOrDefault(c => c.Tag == null);
                    var tagCounts = new int[tags.Count];

                    foreach (var tag in found.Where(c => c.Tag != null))
                    {
                        tagCounts[column[tag.Tag]] = tag.Fired;
                    }

                    transactions.TryGetValue(month, out var processed);

                    rows.Add(new ModelGovernanceSignalRowDto
                    {
                        SourceId = signal.SourceId, Name = signal.Name, Month = month,
                        ModelKindId = signal.Score?.KindId, ModelGuid = signal.Score?.ModelGuid,
                        Threshold = signal.Score == null
                            ? null
                            : signal.Score.MonitoringThreshold ?? GetModelMonitoringThresholdsQuery.Default,
                        Transactions = processed,
                        Observed = signal.Score == null ? processed : counts?.Observed ?? 0,
                        Fired = counts?.Fired ?? 0, Held = counts?.Held ?? 0, Declined = counts?.Declined ?? 0,
                        Untagged = counts?.Untagged ?? 0, TagCounts = [.. tagCounts]
                    });
                }
            }

            return new ModelGovernanceSignalAnalysisDto
            {
                Days = days, From = DateTime.SpecifyKind(from, DateTimeKind.Utc), Tags = tags, Rows = rows
            };
        }
    }
}