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

namespace Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models
{
    using System.Collections.Generic;
    using System.Linq;
    using AdvancedAnalytics.Models;
    using Data.Query.GetModelMonitoringThresholdsQuery;
    using Dto.Options;
    using Exhaustive.Models;
    using Models;

    public static class MonitoringThresholdDerivation
    {
        public static List<MonitoringThreshold> Derive(IEnumerable<ExhaustiveSearchInstance> exhaustive,
            IEnumerable<AdvancedAnalyticsModel> advancedAnalytics,
            IEnumerable<EntityAnalysisModelHttpAdaptation> adaptations)
        {
            return
            [
                .. (exhaustive ?? []).Select(model =>
                    Threshold(ModelDriftSource.Exhaustive, model.Name, model.MonitoringThreshold)),
                .. (advancedAnalytics ?? []).Select(model =>
                    Threshold(ModelDriftSource.AdvancedAnalytics, model.Name, model.MonitoringThreshold)),
                .. (adaptations ?? []).Select(model =>
                    Threshold(ModelDriftSource.HttpAdaptation, model.Name, model.MonitoringThreshold))
            ];
        }

        private static MonitoringThreshold Threshold(ModelDriftSource source, string name, double? threshold)
        {
            return new MonitoringThreshold
            {
                SourceId = (short)source,
                Name = name,
                Threshold = threshold ?? GetModelMonitoringThresholdsQuery.Default
            };
        }
    }
}
