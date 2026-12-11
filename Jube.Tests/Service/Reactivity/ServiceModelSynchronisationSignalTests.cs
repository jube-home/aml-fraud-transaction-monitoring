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
using Jube.Engine.ModelSynchronisation.Models;
using Jube.Service.Reactivity.Models;
using Jube.Service.Repository.EntityAnalysisModelSynchronisationSchedule;
using Jube.Test.Infrastructure;
using Jube.Test.Service.Repository.EntityAnalysisModelSynchronisationSchedule.Models;
using Xunit;

namespace Jube.Test.Service.Reactivity
{
    [Trait("Category", "Unit")]
    public sealed class ServiceModelSynchronisationSignalTests
    {
        [Theory]
        [InlineData(ModelSynchronisationPhase.Started)]
        [InlineData(ModelSynchronisationPhase.Finished)]
        [InlineData(ModelSynchronisationPhase.Failed)]
        public void EachPhasePublishesOneTenantScopedEventWithNoPayload(ModelSynchronisationPhase phase)
        {
            var bus = new CapturingBus();

            new ServiceModelSynchronisationSignal(bus, TestLog.NoOp).Notify(42, phase);

            var published = bus.Published.Should().ContainSingle().Subject;
            published.Area.Should().Be("EntityAnalysisModelSynchronisationNodeStatusEntries");
            published.TenantRegistryId.Should().Be(42);
            published.Kind.Should().Be(ServiceChangeKind.Updated);
            published.EntityId.Should().BeNull();
            published.CorrelationId.Should().Be(phase.ToString());
        }
    }
}
