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


using FluentAssertions;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Xunit;
using EngineContext = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;

namespace Jube.Test.Audit.Ingestion.Context.Extensions
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class AdmissionExtensionsAuditTests
    {
        private static int InFlight => PlatformHoldGate.Snapshot().InvocationsInFlight;

        [Fact]
        public void AdmittingTwiceCountsOnceAndReleasingTwiceUncountsOnce()
        {
            var baseline = InFlight;
            var context = new EngineContext();

            context.Admit();
            context.Admit();
            InFlight.Should().Be(baseline + 1);
            context.ReleaseAdmission();
            context.ReleaseAdmission();

            InFlight.Should().Be(baseline);
        }

        [Fact]
        public void AdoptingAdmissionMovesTheCountWithoutChangingItAndOnlyTheHolderCanRelease()
        {
            var baseline = InFlight;
            var from = new EngineContext();
            var to = new EngineContext();

            from.Admit();
            to.AdoptAdmission(from);

            from.Admitted.Should().BeFalse();
            to.Admitted.Should().BeTrue();
            InFlight.Should().Be(baseline + 1);
            from.ReleaseAdmission();
            InFlight.Should().Be(baseline + 1);
            to.ReleaseAdmission();
            InFlight.Should().Be(baseline);
        }

        [Fact]
        public void AdoptingFromAContextThatWasNeverAdmittedAdmitsNothing()
        {
            var baseline = InFlight;
            var to = new EngineContext();

            to.AdoptAdmission(new EngineContext());

            to.Admitted.Should().BeFalse();
            InFlight.Should().Be(baseline);
        }
    }
}
