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


using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokePublicGateAuditTests(DisabledInvokeFixture fixture)
        : IClassFixture<DisabledInvokeFixture>
    {
        private const string Route = "/api/Invoke/";

        [Theory]
        [InlineData("POST", "EntityAnalysisModel/{0}")]
        [InlineData("POST", "EntityAnalysisModel/{0}/Async")]
        [InlineData("POST", "Queue/EntityAnalysisModel/{0}")]
        [InlineData("GET", "EntityAnalysisModel/Callback/{0}")]
        [InlineData("GET", "Sanction?multiPartString=Robert&distance=1")]
        [InlineData("PUT", "Archive/Tag")]
        [InlineData("POST", "ExhaustiveSearchInstance/{0}")]
        [InlineData("POST", "AdvancedAnalytics/{0}")]
        public async Task WithThePublicControllerSwitchedOffEveryInvokeRouteIsNotFoundAndCountsNothingAsync(
            string method, string path)
        {
            var scaffold = fixture.Shared;
            var counters = fixture.Engine.Engine.Context.Counters;
            var before = (counters.HttpCounterModel, counters.HttpCounterModelAsync, counters.HttpCounterCallback,
                counters.HttpCounterCallbackTimeout, counters.HttpCounterSanction, counters.HttpCounterTag,
                counters.HttpCounterExhaustive, counters.HttpCounterAllError);

            var response = await fixture.Api.SendAsync(method, Route + string.Format(path, scaffold.ModelGuid),
                scaffold.UserName, Payloads.Example().ToBytes(), "application/json");

            response.Status.Should().Be(404);
            response.BodyBytes.Should().BeEmpty();
            (counters.HttpCounterModel, counters.HttpCounterModelAsync, counters.HttpCounterCallback,
                counters.HttpCounterCallbackTimeout, counters.HttpCounterSanction, counters.HttpCounterTag,
                counters.HttpCounterExhaustive, counters.HttpCounterAllError).Should().Be(before);
        }

        [Fact]
        public async Task TheBatchRouteIsNotFoundWithThePublicControllerSwitchedOffBeforeItsMediaTypeIsReadAsync()
        {
            var scaffold = fixture.Shared;
            var counters = fixture.Engine.Engine.Context.Counters;
            var before = (counters.HttpCounterExhaustive, counters.HttpCounterAllError);

            var response = await fixture.Api.SendAsync("POST",
                $"{Route}ExhaustiveSearchInstance/{scaffold.ModelGuid}/Batch", scaffold.UserName,
                Payloads.Example().ToBytes(), "application/json");

            response.Status.Should().Be(404);
            response.BodyBytes.Should().BeEmpty();
            (counters.HttpCounterExhaustive, counters.HttpCounterAllError).Should().Be(before);
        }
    }
}
