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
using FluentAssertions;
using Jube.Engine.ModelSynchronisation;
using Jube.Engine.ModelSynchronisation.Interfaces;
using Jube.Engine.ModelSynchronisation.Models;
using Jube.Test.Service.ModelScaffolding.Models;
using Xunit;

namespace Jube.Test.Engine.ModelSynchronisation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ModelSynchronisationSignalTests
    {
        [Fact]
        public void NotifyWithNoRegisteredSignalDoesNothing()
        {
            var previous = ModelSynchronisationSignalRegistry.Current;
            ModelSynchronisationSignalRegistry.Current = null!;

            try
            {
                var act = () => ModelSynchronisationSignal.Notify(1, ModelSynchronisationPhase.Started);

                act.Should().NotThrow();
            }
            finally
            {
                ModelSynchronisationSignalRegistry.Current = previous;
            }
        }

        [Fact]
        public void NotifyPassesTheTenantAndThePhaseToTheRegisteredSignal()
        {
            var previous = ModelSynchronisationSignalRegistry.Current;
            var capture = new CapturingModelSynchronisationSignal();
            ModelSynchronisationSignalRegistry.Current = capture;

            try
            {
                ModelSynchronisationSignal.Notify(7, ModelSynchronisationPhase.Started);
                ModelSynchronisationSignal.Notify(7, ModelSynchronisationPhase.Failed);

                capture.Notices.Should().Equal((7, ModelSynchronisationPhase.Started),
                    (7, ModelSynchronisationPhase.Failed));
            }
            finally
            {
                ModelSynchronisationSignalRegistry.Current = previous;
            }
        }

        [Fact]
        public void AThrowingSignalNeverReachesTheEngine()
        {
            var previous = ModelSynchronisationSignalRegistry.Current;
            ModelSynchronisationSignalRegistry.Current = new ThrowingSignal();

            try
            {
                var act = () => ModelSynchronisationSignal.Notify(1, ModelSynchronisationPhase.Finished);

                act.Should().NotThrow();
            }
            finally
            {
                ModelSynchronisationSignalRegistry.Current = previous;
            }
        }

        private sealed class ThrowingSignal : IModelSynchronisationSignal
        {
            public void Notify(int tenantRegistryId, ModelSynchronisationPhase phase)
            {
                throw new InvalidOperationException("The bus is down.");
            }
        }
    }
}
