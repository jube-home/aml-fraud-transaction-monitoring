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
using System.Linq;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Query.GetModelMonitoringThresholdsQuery;
using Jube.Dto.Options;
using Jube.Service.Query.ModelGovernance;
using Xunit;
using ExhaustiveInstancePoco = Jube.Data.Poco.ExhaustiveSearchInstance;
using HttpAdaptationPoco = Jube.Data.Poco.EntityAnalysisModelHttpAdaptation;

namespace Jube.Test.Service.Query.ModelGovernance
{
    [Trait("Category", "Unit")]
    public sealed class ApprovedMonitoringThresholdsTests
    {
        private static GetModelMonitoringThresholdsQueryDto Row(ModelGovernanceKind kind, int entityId) =>
            new()
            {
                KindId = (short)kind, EntityId = entityId, ModelGuid = Guid.NewGuid(), ScoreName = "Score",
                MonitoringThreshold = 0.99
            };

        [Fact]
        public void TheApprovedValueWinsAndATrainedModelTakesItsInstancesValue()
        {
            var rows = ApprovedMonitoringThresholds.Apply(
                [
                    Row(ModelGovernanceKind.ExhaustiveAdaptation, 1),
                    Row(ModelGovernanceKind.AdvancedAnalyticsTrainedModel, 2),
                    Row(ModelGovernanceKind.AdvancedAnalyticsTrainedModel, 2),
                    Row(ModelGovernanceKind.HttpAdaptation, 3)
                ],
                [new ExhaustiveInstancePoco { Id = 1, MonitoringThreshold = 0.8 }],
                [new AskJoobyAnalyticsInstance { Id = 2, MonitoringThreshold = 0.7 }],
                [new HttpAdaptationPoco { Id = 3, MonitoringThreshold = 0.6 }]);

            rows.Select(r => r.MonitoringThreshold).Should().Equal(0.8, 0.7, 0.7, 0.6);
        }

        [Fact]
        public void NothingApprovedOrNoApprovedValueGivesAHalf()
        {
            var rows = ApprovedMonitoringThresholds.Apply(
                [Row(ModelGovernanceKind.ExhaustiveAdaptation, 1), Row(ModelGovernanceKind.HttpAdaptation, 1)],
                [new ExhaustiveInstancePoco { Id = 1 }], [], []);

            rows.Select(r => r.MonitoringThreshold).Should().Equal(0.5, 0.5);
        }
    }
}
