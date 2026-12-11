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
using FluentAssertions;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeParallelHttpAuditTests(ModelScaffoldFixture fixture) : IClassFixture<ModelScaffoldFixture>
    {
        [Fact]
        public async Task ThirtyTwoSynchronousAndThirtyTwoAsynchronousCallersEachGetTheirOwnAnswerAsync()
        {
            var scaffold = fixture.Shared;
            var counters = fixture.Engine.Engine.Context.Counters;
            var (model, modelAsync) = (counters.HttpCounterModel, counters.HttpCounterModelAsync);
            var run = Guid.NewGuid().ToString("N")[..8];

            var syncIds = Enumerable.Range(0, 32).Select(n => $"s{n}-{run}").ToArray();
            var syncTasks = syncIds.Select(id => fixture.Api.InvokeAsync(scaffold,
                Payloads.Example().With("TxnId", id).With("AccountId", id).ToBytes())).ToArray();
            var asyncIds = Enumerable.Range(0, 32).Select(n => $"a{n}-{run}").ToArray();
            var asyncTasks = asyncIds.Select(id => fixture.Api.InvokeAsync(scaffold,
                Payloads.Example().With("TxnId", id).With("AccountId", id).ToBytes(), true)).ToArray();

            var syncResponses = await Task.WhenAll(syncTasks);
            var tokens = await Task.WhenAll(asyncTasks);

            for (var n = 0; n < 32; n++)
            {
                syncResponses[n].Status.Should().Be(200);
                syncResponses[n].String("EntityInstanceEntryId").Should().Be(syncIds[n]);
                tokens[n].Status.Should().Be(200);
            }

            var callbacks = await Task.WhenAll(tokens.Select(t => fixture.Api.SendAsync("GET",
                $"/api/Invoke/EntityAnalysisModel/Callback/{t.String("entityAnalysisModelInstanceEntryGuid")}?timeout=30",
                scaffold.UserName)));

            for (var n = 0; n < 32; n++)
            {
                callbacks[n].Status.Should().Be(200);
                callbacks[n].String("EntityInstanceEntryId").Should().Be(asyncIds[n]);
            }

            syncResponses.Select(s => s.String("EntityAnalysisModelInstanceEntryGuid"))
                .Concat(callbacks.Select(s => s.String("EntityAnalysisModelInstanceEntryGuid"))).Distinct()
                .Should().HaveCount(64);
            (counters.HttpCounterModel - model, counters.HttpCounterModelAsync - modelAsync).Should().Be((64, 32));
        }
    }
}
