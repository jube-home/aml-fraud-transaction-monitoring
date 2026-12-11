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
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Replay
{
    [Trait("Category", "Unit")]
    public sealed class ReplayDeclarationsTableAuditTests
    {
        [Fact]
        public void EveryInvokeStageHasExactlyOneDeclaration()
        {
            var declared = ReplayDeclarations.Stages.Select(s => s.Stage).ToArray();

            declared.Should().BeEquivalentTo(Enum.GetValues<InvokeStage>());
            declared.Should().OnlyHaveUniqueItems();
        }

        [Theory]
        [InlineData(InvokeStage.Parse, ReplayBehaviour.CarriedOver)]
        [InlineData(InvokeStage.Idempotency, ReplayBehaviour.Suppressed)]
        [InlineData(InvokeStage.CheckIntegrityAndUpsert, ReplayBehaviour.Allowed)]
        [InlineData(InvokeStage.Svirfd, ReplayBehaviour.Recomputed)]
        [InlineData(InvokeStage.InlineFunctions, ReplayBehaviour.Recomputed)]
        [InlineData(InvokeStage.InlineScripts, ReplayBehaviour.Recomputed)]
        [InlineData(InvokeStage.Gateway, ReplayBehaviour.Recomputed)]
        [InlineData(InvokeStage.CacheDbStorage, ReplayBehaviour.Suppressed)]
        [InlineData(InvokeStage.Sanctions, ReplayBehaviour.Recomputed)]
        [InlineData(InvokeStage.TtlCounters, ReplayBehaviour.CarriedOver)]
        [InlineData(InvokeStage.Graph, ReplayBehaviour.Recomputed)]
        [InlineData(InvokeStage.AbstractionRulesWithSearchKeys, ReplayBehaviour.Recomputed)]
        [InlineData(InvokeStage.JoinReadTasks, ReplayBehaviour.Allowed)]
        [InlineData(InvokeStage.AbstractionRulesWithoutSearchKeys, ReplayBehaviour.Recomputed)]
        [InlineData(InvokeStage.AbstractionCalculations, ReplayBehaviour.Recomputed)]
        [InlineData(InvokeStage.ExhaustiveAdaptation, ReplayBehaviour.Recomputed)]
        [InlineData(InvokeStage.AdvancedAnalyticsAdaptation, ReplayBehaviour.Recomputed)]
        [InlineData(InvokeStage.HttpAdaptation, ReplayBehaviour.CarriedOver)]
        [InlineData(InvokeStage.Activation, ReplayBehaviour.Recomputed)]
        [InlineData(InvokeStage.JoinWriteTasks, ReplayBehaviour.Allowed)]
        [InlineData(InvokeStage.WriteResponse, ReplayBehaviour.Recomputed)]
        [InlineData(InvokeStage.BuildArchivePayload, ReplayBehaviour.Allowed)]
        public void EachStageDeclaresTheBehaviourAReplayHasItRun(InvokeStage stage, ReplayBehaviour behaviour)
        {
            ReplayDeclarations.Stages.Single(s => s.Stage == stage).Behaviour.Should().Be(behaviour);
        }
    }
}
