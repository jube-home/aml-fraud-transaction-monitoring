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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeHttpCountersByRouteAuditTests(ModelScaffoldFixture fixture)
        : IClassFixture<ModelScaffoldFixture>
    {
        private const string Route = "/api/Invoke/";

        [Theory]
        [InlineData("PUT", "Archive/Tag", 200, 0, 1, 0, 0)]
        [InlineData("POST", "ExhaustiveSearchInstance/{unknown}", 404, 0, 0, 1, 0)]
        [InlineData("GET", "EntityAnalysisModel/Callback/{unknown}?timeout=0", 408, 1, 0, 0, 1)]
        [InlineData("POST", "AdvancedAnalytics/{unknown}", 404, 0, 0, 0, 0)]
        public async Task EachRouteMovesItsOwnCountersAndTheRequestCounterByExactlyOneAsync(string method,
            string path, int status, int callback, int tag, int exhaustive, int callbackTimeout)
        {
            var counters = fixture.Engine.Engine.Context.Counters;
            var before = (counters.HttpCounterAllRequests, counters.HttpCounterCallback, counters.HttpCounterTag,
                counters.HttpCounterExhaustive, counters.HttpCounterCallbackTimeout, counters.HttpCounterAllError);

            var response = await fixture.Api.SendAsync(method,
                Route + path.Replace("{unknown}", Guid.NewGuid().ToString()),
                fixture.Shared.UserName, [.. "{}"u8], "application/json");

            response.Status.Should().Be(status);
            (counters.HttpCounterAllRequests - before.HttpCounterAllRequests,
                    counters.HttpCounterCallback - before.HttpCounterCallback,
                    counters.HttpCounterTag - before.HttpCounterTag,
                    counters.HttpCounterExhaustive - before.HttpCounterExhaustive,
                    counters.HttpCounterCallbackTimeout - before.HttpCounterCallbackTimeout,
                    counters.HttpCounterAllError - before.HttpCounterAllError).Should()
                .Be((1, callback, tag, exhaustive, callbackTimeout, 0));
        }
    }
}