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

using Jube.Data.Poco;
using Jube.Data.Query.GetModelMonitoringThresholdsQuery;
using Jube.Dto.Options;

namespace Jube.Service.Query.ModelGovernance
{
    public static class ApprovedMonitoringThresholds
    {
        public static List<GetModelMonitoringThresholdsQueryDto> Apply(
            IEnumerable<GetModelMonitoringThresholdsQueryDto> rows,
            IEnumerable<ExhaustiveSearchInstance> exhaustive,
            IEnumerable<AskJoobyAnalyticsInstance> instances,
            IEnumerable<Jube.Data.Poco.EntityAnalysisModelHttpAdaptation> adaptations)
        {
            var approved = new Dictionary<(ModelGovernanceKind Kind, int Id), double?>();

            foreach (var model in exhaustive)
            {
                approved[(ModelGovernanceKind.ExhaustiveAdaptation, model.Id)] = model.MonitoringThreshold;
            }

            foreach (var instance in instances)
            {
                approved[(ModelGovernanceKind.AdvancedAnalyticsTrainedModel, instance.Id)] =
                    instance.MonitoringThreshold;
            }

            foreach (var adaptation in adaptations)
            {
                approved[(ModelGovernanceKind.HttpAdaptation, adaptation.Id)] = adaptation.MonitoringThreshold;
            }

            return
            [
                .. rows.Select(row =>
                {
                    approved.TryGetValue(((ModelGovernanceKind)row.KindId, row.EntityId), out var threshold);
                    row.MonitoringThreshold = threshold ?? GetModelMonitoringThresholdsQuery.Default;

                    return row;
                })
            ];
        }
    }
}
