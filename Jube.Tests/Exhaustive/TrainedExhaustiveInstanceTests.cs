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
using System.Threading.Tasks;
using Accord.Neuro;
using FluentAssertions;
using Jube.Engine.Exhaustive.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Exhaustive
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class TrainedExhaustiveInstanceTests(ModelScaffoldFixture fixture)
        : IClassFixture<ModelScaffoldFixture>
    {
        private const string Json = "application/json";

        private static ActivationNetwork Network()
        {
            var network = new ActivationNetwork(new SigmoidFunction(), 1, null, 1);
            var neuron = (ActivationNeuron)network.Layers[0].Neurons[0];
            neuron.Weights[0] = 1;
            neuron.Threshold = 0;

            return network;
        }

        [Fact]
        public async Task AnInstanceInsertedInMemoryIsDroppedByTheNextSynchronisationAsync()
        {
            var engineModel = fixture.Engine.FindActiveModel(fixture.Shared.ModelGuid).Required();
            var instance = new ExhaustiveSearchInstance { Name = "InMemory", Id = -1, Guid = Guid.NewGuid() };
            engineModel.Snapshot.ExhaustiveModels.Add(instance);

            await ModelSync.SyncAsync(fixture.Engine, fixture.Shared);

            fixture.Engine.FindActiveModel(fixture.Shared.ModelGuid).Required().Snapshot.ExhaustiveModels
                .Should().NotContain(c => c.Guid == instance.Guid);
        }

        [Fact]
        public async Task ATrainedInstanceIsHeldByTheEngineAndSurvivesFurtherSynchronisationsAsync()
        {
            await using var trained = await TrainedExhaustiveInstance.CreateAsync(fixture,
                new TrainedExhaustiveOptions("TrainedHeld", Network(), [new TrainedExhaustiveVariable("X")]));

            for (var pass = 0; pass < 3; pass++)
            {
                await ModelSync.SyncAsync(fixture.Engine, fixture.Shared);

                fixture.Engine.FindActiveModel(fixture.Shared.ModelGuid).Required().Snapshot.ExhaustiveModels
                    // ReSharper disable once AccessToDisposedClosure
                    .Should().Contain(c => c.Guid == trained.Guid);

                var response = await fixture.Api.SendAsync("POST",
                    "/api/Invoke/ExhaustiveSearchInstance/" + trained.Guid, fixture.Shared.UserName,
                    [.. "{\"X\": 0.5}"u8], Json);

                response.Status.Should().Be(200);
                response.Json.GetProperty("score").GetDouble().Should()
                    .Be(Math.Round(1 / (1 + Math.Exp(-1.0)), 4));
            }
        }

        [Fact]
        public async Task ATrainedInstanceIsDroppedFromTheEngineOnceItsRowsAreRemovedAsync()
        {
            Guid guid;

            await using (var trained = await TrainedExhaustiveInstance.CreateAsync(fixture,
                             new TrainedExhaustiveOptions("TrainedRemoved", Network(),
                                 [new TrainedExhaustiveVariable("X")])))
            {
                guid = trained.Guid;
            }

            await ModelSync.SyncAsync(fixture.Engine, fixture.Shared);

            fixture.Engine.FindActiveModel(fixture.Shared.ModelGuid).Required().Snapshot.ExhaustiveModels
                .Any(a => a.Guid == guid).Should().BeFalse();
        }
    }
}