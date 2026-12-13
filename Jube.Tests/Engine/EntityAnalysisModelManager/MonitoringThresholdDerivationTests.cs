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

using System.Linq;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Engine.AdvancedAnalytics.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.Exhaustive.Models;
using Xunit;

namespace Jube.Test.Engine.EntityAnalysisModelManager
{
    [Trait("Category", "Unit")]
    public sealed class MonitoringThresholdDerivationTests
    {
        private static EntityAnalysisModelHttpAdaptation Adaptation(string name, double? threshold) =>
            new(1, true, 1000) { Name = name, MonitoringThreshold = threshold };

        [Fact]
        public void EachModelOfEachSourceHasOneEntryUnderItsPayloadName()
        {
            var thresholds = MonitoringThresholdDerivation.Derive(
                [new ExhaustiveSearchInstance { Name = "Fraud_Score", MonitoringThreshold = 0.8 }],
                [new AdvancedAnalyticsModel { Name = "Analytics", MonitoringThreshold = 0.7 }],
                [Adaptation("Remote", 0.6)]);

            thresholds.Select(t => (t.SourceId, t.Name, t.Threshold)).Should().Equal(
                ((short)ModelDriftSource.Exhaustive, "Fraud_Score", 0.8),
                ((short)ModelDriftSource.AdvancedAnalytics, "Analytics", 0.7),
                ((short)ModelDriftSource.HttpAdaptation, "Remote", 0.6));
        }

        [Fact]
        public void AModelWithNoThresholdBreachesAtAHalf()
        {
            var thresholds = MonitoringThresholdDerivation.Derive(
                [new ExhaustiveSearchInstance { Name = "A" }],
                [new AdvancedAnalyticsModel { Name = "B" }],
                [Adaptation("C", null)]);

            // ReSharper disable once CompareOfFloatsByEqualityOperator
            thresholds.Should().HaveCount(3).And.OnlyContain(t => t.Threshold == 0.5);
        }

        [Fact]
        public void NoModelsGiveNoThresholds()
        {
            MonitoringThresholdDerivation.Derive([], [], []).Should().BeEmpty();
        }
    }
}
