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
using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke.Replay
{
    [Trait("Category", "Unit")]
    public sealed class ReplayEffectsTests
    {
        private static readonly ReplayEffect[] allEffects = Enum.GetValues<ReplayEffect>();

        [Fact]
        public void ALiveInvocationAllowsEveryEffect()
        {
            var live = ReplayEffects.Live;

            live.IsReplay.Should().BeFalse();

            foreach (var effect in allEffects)
            {
                live.Allows(effect).Should().BeTrue(effect.ToString());
            }
        }

        [Fact]
        public void ALiveInvocationAllowsEveryEffectEvenWhenOptInsAreSet()
        {
            var live = new ReplayEffects(false, ReplayOptIn.CallHttpAdaptations | ReplayOptIn.RemoteSvirfd);

            allEffects.Should().OnlyContain(effect => live.Allows(effect));
        }

        [Fact]
        public void AReplayAllowsNoEffectByDefault()
        {
            var replay = new ReplayEffects(true, ReplayOptIn.None);

            replay.IsReplay.Should().BeTrue();

            foreach (var effect in allEffects)
            {
                replay.Allows(effect).Should().BeFalse(effect.ToString());
            }
        }

        [Fact]
        public void TheHttpAdaptationOptInAllowsOnlyTheHttpAdaptationCall()
        {
            var replay = new ReplayEffects(true, ReplayOptIn.CallHttpAdaptations);

            allEffects.Where(replay.Allows).Should().Equal(ReplayEffect.HttpAdaptationCall);
        }

        [Fact]
        public void TheRemoteSvirfdOptInAllowsOnlyTheRemoteSvirfdLookup()
        {
            var replay = new ReplayEffects(true, ReplayOptIn.RemoteSvirfd);

            allEffects.Where(replay.Allows).Should().Equal(ReplayEffect.SvirfdRemoteLookup);
        }

        [Fact]
        public void NoOptInEverAllowsAnAmqpPublishOrAnyEffectWithoutAnOptIn()
        {
            var replay = new ReplayEffects(true, ReplayOptIn.CallHttpAdaptations | ReplayOptIn.RemoteSvirfd);

            replay.Allows(ReplayEffect.AmqpPublish).Should().BeFalse();

            allEffects.Where(replay.Allows).Should()
                .BeEquivalentTo([ReplayEffect.HttpAdaptationCall, ReplayEffect.SvirfdRemoteLookup]);
        }

        [Fact]
        public void TheGateIsDerivedFromTheReprocessingInstanceOnThePayload()
        {
            var live = new Context
            {
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload()
            };

            var replay = new Context
            {
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    EntityAnalysisModelReprocessingRuleInstanceId = 7
                }
            };

            live.Effects.IsReplay.Should().BeFalse();
            replay.Effects.IsReplay.Should().BeTrue();
            replay.Effects.Allows(ReplayEffect.HttpAdaptationCall).Should().BeFalse();
        }

        [Fact]
        public void AContextWithNoPayloadIsLive()
        {
            new Context().Effects.IsReplay.Should().BeFalse();
        }

        [Fact]
        public void TheOptInsAreCarriedOnTheContextAndOnlyApplyToAReplay()
        {
            var replay = new Context
            {
                ReplayOptIns = ReplayOptIn.CallHttpAdaptations,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    EntityAnalysisModelReprocessingRuleInstanceId = 7
                }
            };

            replay.Effects.Allows(ReplayEffect.HttpAdaptationCall).Should().BeTrue();
            replay.Effects.Allows(ReplayEffect.AmqpPublish).Should().BeFalse();
        }

        [Fact]
        public void TheGateIsAStructSoTheLivePathAllocatesNothing()
        {
            typeof(ReplayEffects).IsValueType.Should().BeTrue();

            var before = GC.GetAllocatedBytesForCurrentThread();

            var allowed = 0;

            for (var i = 0; i < 1000; i++)
            {
                if (ReplayEffects.Live.Allows(ReplayEffect.AmqpPublish))
                {
                    allowed++;
                }
            }

            allowed.Should().Be(1000);
            (GC.GetAllocatedBytesForCurrentThread() - before).Should().BeLessThan(8192);
        }
    }
}
