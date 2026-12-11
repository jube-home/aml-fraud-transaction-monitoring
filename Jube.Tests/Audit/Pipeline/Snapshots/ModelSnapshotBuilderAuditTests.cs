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

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Xunit;
using EngineModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Pipeline.Snapshots
{
    [Trait("Category", "Unit")]
    public sealed class ModelSnapshotBuilderAuditTests
    {
        private static EngineModel ModelWithActivationRule(int id, long evaluation, long activation)
        {
            var model = new EngineModel();
            var rule = new EntityAnalysisModelActivationRule
            {
                Id = id,
                Name = "R" + id,
                Counters = { EvaluationCounter = evaluation, ActivationCounter = activation }
            };
            model.Snapshot.ModelActivationRules.Add(rule);
            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot).Build());

            return model;
        }

        [Fact]
        public void ActivationRuleCountersAreCarriedForwardByIdAcrossAPublishAndNewRulesStartAtZero()
        {
            var model = ModelWithActivationRule(5, 3, 2);
            var before = model.Snapshot;
            var generationBefore = before.Generation;
            var carriedCounters = before.ModelActivationRules.Single().Counters;

            var builder = new ModelSnapshotBuilder(model.Snapshot)
            {
                ModelActivationRules =
                [
                    new EntityAnalysisModelActivationRule { Id = 5, Name = "R5" },
                    new EntityAnalysisModelActivationRule { Id = 6, Name = "R6" }
                ]
            };
            model.PublishSnapshot(builder.Build());

            using var scope = new AssertionScope();
            var rule5 = model.Snapshot.ModelActivationRules.Single(r => r.Id == 5);
            var rule6 = model.Snapshot.ModelActivationRules.Single(r => r.Id == 6);
            rule5.EvaluationCounter.Should().Be(3);
            rule5.ActivationCounter.Should().Be(2);
            rule5.Counters.Should().BeSameAs(carriedCounters);
            rule6.EvaluationCounter.Should().Be(0);
            rule6.ActivationCounter.Should().Be(0);
            model.Snapshot.Generation.Should().Be(generationBefore + 1);
        }

        [Fact]
        public void ARemovedActivationRuleLosesItsCountersAndARecreatedOneStartsAtZero()
        {
            var model = ModelWithActivationRule(5, 3, 2);

            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot)
            {
                ModelActivationRules = [new EntityAnalysisModelActivationRule { Id = 7, Name = "R7" }]
            }.Build());

            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot)
            {
                ModelActivationRules = [new EntityAnalysisModelActivationRule { Id = 5, Name = "R5" }]
            }.Build());

            using var scope = new AssertionScope();
            model.Snapshot.ModelActivationRules.Single().EvaluationCounter.Should().Be(0);
            model.Snapshot.ModelActivationRules.Single().ActivationCounter.Should().Be(0);
        }

        [Fact]
        public void GatewayRuleCountersAreCarriedForwardByIdAndARemovedGatewayRuleIsAbsent()
        {
            var model = new EngineModel();
            var nine = new EntityModelGatewayRule
            {
                EntityAnalysisModelGatewayRuleId = 9, Name = "Nine", Counters = { ActivationCounter = 4 }
            };
            var ten = new EntityModelGatewayRule { EntityAnalysisModelGatewayRuleId = 10, Name = "Ten" };
            model.Snapshot.ModelGatewayRules.AddRange([nine, ten]);
            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot).Build());

            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot)
            {
                ModelGatewayRules =
                [
                    new EntityModelGatewayRule { EntityAnalysisModelGatewayRuleId = 9, Name = "Nine" }
                ]
            }.Build());

            using var scope = new AssertionScope();
            model.Snapshot.ModelGatewayRules.Should().ContainSingle();
            model.Snapshot.ModelGatewayRules.Single().EntityAnalysisModelGatewayRuleId.Should().Be(9);
            model.Snapshot.ModelGatewayRules.Single().ActivationCounter.Should().Be(4);
        }
    }
}
