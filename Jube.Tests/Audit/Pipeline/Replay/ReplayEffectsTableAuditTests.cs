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
using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Replay
{
    [Trait("Category", "Unit")]
    public sealed class ReplayEffectsTableAuditTests
    {
        public static TheoryData<ReplayEffect> AllEffects()
        {
            var data = new TheoryData<ReplayEffect>();

            foreach (var effect in Enum.GetValues<ReplayEffect>())
            {
                data.Add(effect);
            }

            return data;
        }

        [Theory]
        [MemberData(nameof(AllEffects))]
        public void LiveAllowsEveryEffectAndAReplayAllowsNoneWithoutAnOptIn(ReplayEffect effect)
        {
            ReplayEffects.Live.Allows(effect).Should().BeTrue();
            new ReplayEffects(true, ReplayOptIn.None).Allows(effect).Should().BeFalse();
        }

        [Theory]
        [InlineData(ReplayOptIn.CallHttpAdaptations, ReplayEffect.HttpAdaptationCall)]
        [InlineData(ReplayOptIn.RemoteSvirfd, ReplayEffect.SvirfdRemoteLookup)]
        public void AnOptInReleasesOnlyTheEffectThatDeclaresItAsRequired(ReplayOptIn optIn, ReplayEffect released)
        {
            var effects = new ReplayEffects(true, optIn);

            foreach (var effect in Enum.GetValues<ReplayEffect>())
            {
                effects.Allows(effect).Should().Be(effect == released, effect.ToString());
            }
        }

        [Fact]
        public void EveryEffectIsDeclaredExactlyOnceAndOnlyTheTwoRemoteEffectsNameAnOptIn()
        {
            var declared = ReplayDeclarations.Effects.Select(e => e.Effect).ToArray();

            declared.Should().BeEquivalentTo(Enum.GetValues<ReplayEffect>());
            declared.Should().OnlyHaveUniqueItems();
            Enum.GetValues<ReplayEffect>().Where(e => ReplayDeclarations.RequiredOptIn(e) != ReplayOptIn.None)
                .Should().BeEquivalentTo([ReplayEffect.HttpAdaptationCall, ReplayEffect.SvirfdRemoteLookup]);
        }
    }
}
