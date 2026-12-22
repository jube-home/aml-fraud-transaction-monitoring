/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using Jube.Dictionary;
using Jube.Dto.Options;
using Jube.Engine.AdvancedAnalytics.Models;
using Jube.Engine.Exhaustive.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.HttpAdaptationProtocol;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    public sealed class ThresholdBreachExtensionsTests
    {
        private static Context NewContext(params MonitoringThreshold[] thresholds)
        {
            var model = new EntityAnalysisModel { Instance = { Id = 41, Guid = Guid.NewGuid(), Name = "Payments" } };

            var builder = new ModelSnapshotBuilder(model.Snapshot)
            {
                ExhaustiveModels =
                [
                    .. thresholds.Where(t => t.SourceId == (short)ModelDriftSource.Exhaustive)
                        .Select(t => new ExhaustiveSearchInstance { Name = t.Name, MonitoringThreshold = t.Threshold })
                ],
                AdvancedAnalyticsModels =
                [
                    .. thresholds
                        .Where(t => t.SourceId == (short)ModelDriftSource.AdvancedAnalytics)
                        .Select(t => new AdvancedAnalyticsModel { Name = t.Name, MonitoringThreshold = t.Threshold })
                ],
                EntityAnalysisModelAdaptations =
                [
                    .. thresholds
                        .Where(t => t.SourceId == (short)ModelDriftSource.HttpAdaptation)
                        .Select(t => new EntityAnalysisModelHttpAdaptation(1, true, 1000)
                            { Name = t.Name, MonitoringThreshold = t.Threshold })
                ]
            };

            model.PublishSnapshot(builder.Build());

            return new Context
            {
                EntityAnalysisModel = model,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    ExhaustiveAdaptation = new PooledDictionary<string, double>(),
                    AdvancedAnalyticsAdaptation = new PooledDictionary<string, double>(),
                    HttpAdaptation = new PooledDictionary<string, Adaptation>()
                }
            };
        }

        private static MonitoringThreshold Threshold(short source, string name, double threshold) =>
            new() { SourceId = source, Name = name, Threshold = threshold };

        [Fact]
        public void AModelWithNoScoresLeavesThePayloadWithoutABreachFacet()
        {
            var context = NewContext().ComputeThresholdBreaches();

            context.EntityAnalysisModelInstanceEntryPayload.ThresholdBreach.Should().BeNull();
            context.EntityAnalysisModelInstanceEntryPayload.ThresholdBreached.Should().BeEmpty();
        }

        [Theory]
        [InlineData(0.8, true)]
        [InlineData(0.9, true)]
        [InlineData(0.79, false)]
        public void AScoreAtOrAboveItsThresholdBreachesAndBelowDoesNot(double score, bool expected)
        {
            var context = NewContext(Threshold(1, "FraudScore", 0.8));
            context.EntityAnalysisModelInstanceEntryPayload.ExhaustiveAdaptation["FraudScore"] = score;

            var payload = context.ComputeThresholdBreaches().EntityAnalysisModelInstanceEntryPayload;

            payload.ThresholdBreach.Should().ContainKey("FraudScore").WhoseValue.Should().Be(expected);
            payload.ThresholdBreached.Contains("FraudScore").Should().Be(expected);
        }

        [Fact]
        public void EachKindOfScoreIsReadFromItsOwnFacetAndAScoreNotComputedIsLeftOut()
        {
            var context = NewContext(Threshold(1, "Exhaustive", 0.5), Threshold(2, "Analytics", 0.5),
                Threshold(3, "Remote", 0.5), Threshold(3, "Suppressed", 0.5), Threshold(1, "NotScored", 0.5));
            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            payload.ExhaustiveAdaptation["Exhaustive"] = 0.2;
            payload.AdvancedAnalyticsAdaptation["Analytics"] = 0.7;
            payload.HttpAdaptation["Remote"] = new Adaptation { Value = 0.5 };
            payload.HttpAdaptation["Suppressed"] = new Adaptation { Value = 0.9, Error = "timeout" };

            context.ComputeThresholdBreaches();

            payload.ThresholdBreach.Should().Equal(new System.Collections.Generic.Dictionary<string, bool>
            {
                ["Exhaustive"] = false, ["Analytics"] = true, ["Remote"] = true
            });
            payload.ThresholdBreached.Should().BeEquivalentTo("Analytics", "Remote");
        }

        [Fact]
        public void TwoScoresOfOneNameBreachWhenEitherDoes()
        {
            var context = NewContext(Threshold(1, "Score", 0.5), Threshold(2, "Score", 0.5));
            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            payload.ExhaustiveAdaptation["Score"] = 0.1;
            payload.AdvancedAnalyticsAdaptation["Score"] = 0.9;

            context.ComputeThresholdBreaches();

            payload.ThresholdBreach["Score"].Should().BeTrue();
            payload.ThresholdBreached.Should().Equal("Score");
        }
    }
}