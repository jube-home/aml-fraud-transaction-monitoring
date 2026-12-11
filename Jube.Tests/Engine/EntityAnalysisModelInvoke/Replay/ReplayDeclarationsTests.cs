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

namespace Jube.Test.Engine.EntityAnalysisModelInvoke.Replay
{
    [Trait("Category", "Unit")]
    public sealed class ReplayDeclarationsTests
    {
        [Fact]
        public void EveryInvokeStageHasExactlyOneDeclaredReplayBehaviour()
        {
            foreach (var stage in Enum.GetValues<InvokeStage>())
            {
                ReplayDeclarations.Stages.Count(c => c.Stage == stage).Should().Be(1,
                    $"the invoke stage {stage} must declare how a replay treats it in ReplayDeclarations.Stages");
            }

            ReplayDeclarations.Stages.Should().HaveCount(Enum.GetValues<InvokeStage>().Length);
        }

        [Fact]
        public void EveryReplayEffectHasExactlyOneDeclaredReplayBehaviour()
        {
            foreach (var effect in Enum.GetValues<ReplayEffect>())
            {
                ReplayDeclarations.Effects.Count(c => c.Effect == effect).Should().Be(1,
                    $"the effect {effect} must be declared in ReplayDeclarations.Effects");
            }

            ReplayDeclarations.Effects.Should().HaveCount(Enum.GetValues<ReplayEffect>().Length);
        }

        [Fact]
        public void EveryDeclarationHasAStableNameADefinedBehaviourAndASummary()
        {
            ReplayDeclarations.Stages.Select(s => s.Name).Should().OnlyHaveUniqueItems();
            ReplayDeclarations.Effects.Select(s => s.Name).Should().OnlyHaveUniqueItems();

            foreach (var stage in ReplayDeclarations.Stages)
            {
                stage.Name.Should().Be(stage.Stage.ToString());
                Enum.IsDefined(stage.Behaviour).Should().BeTrue(stage.Name);
                stage.Summary.Should().NotBeNullOrWhiteSpace(stage.Name);
            }

            foreach (var effect in ReplayDeclarations.Effects)
            {
                effect.Name.Should().Be(effect.Effect.ToString());
                Enum.IsDefined(effect.Behaviour).Should().BeTrue(effect.Name);
                effect.Summary.Should().NotBeNullOrWhiteSpace(effect.Name);
            }
        }

        [Fact]
        public void TheEnumIdsOfTheDeclaredBehavioursAreStable()
        {
            ((int)ReplayBehaviour.Allowed).Should().Be(1);
            ((int)ReplayBehaviour.Suppressed).Should().Be(2);
            ((int)ReplayBehaviour.Recomputed).Should().Be(3);
            ((int)ReplayBehaviour.CarriedOver).Should().Be(4);
        }

        [Fact]
        public void EveryDeclaredEffectIsSuppressedAndOnlyTwoCanBeOptedInto()
        {
            ReplayDeclarations.Effects.Should().OnlyContain(c => c.Behaviour == ReplayBehaviour.Suppressed);

            ReplayDeclarations.Effects.Where(w => w.OptIn != ReplayOptIn.None).Select(s => s.Effect).Should()
                .BeEquivalentTo([ReplayEffect.HttpAdaptationCall, ReplayEffect.SvirfdRemoteLookup]);
        }

        [Fact]
        public void AStageThatLeavesTheProcessIsDeclaredSuppressedOrCarriedOver()
        {
            ReplayDeclarations.Stages.Single(s => s.Stage == InvokeStage.HttpAdaptation).Behaviour.Should()
                .Be(ReplayBehaviour.CarriedOver);

            ReplayDeclarations.Effects.Single(e => e.Effect == ReplayEffect.HttpAdaptationCall).Behaviour.Should()
                .Be(ReplayBehaviour.Suppressed);

            ReplayDeclarations.Stages.Single(s => s.Stage == InvokeStage.TtlCounters).Behaviour.Should()
                .Be(ReplayBehaviour.CarriedOver);

            ReplayDeclarations.Stages.Single(s => s.Stage == InvokeStage.CacheDbStorage).Behaviour.Should()
                .Be(ReplayBehaviour.Suppressed);
        }
    }
}
