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
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Endpoints
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeBodyLimitAuditTests(BodyLimitFixture fixture) : IClassFixture<BodyLimitFixture>
    {
        private const string Exceeded = "Exceeded the maximum allowed bytes in POST body.";

        private static byte[] Padded(int length)
        {
            return Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(Payloads.Example().ToBytes()).PadRight(length, ' '));
        }

        [Fact]
        public async Task AnOversizeChunkedBodyIsRefusedForItsSizeBeforeItsMissingLengthAsync()
        {
            var scaffold = fixture.Shared;

            var response = await fixture.Api.SendAsync("POST", $"/api/Invoke/EntityAnalysisModel/{scaffold.ModelGuid}",
                scaffold.UserName, Padded(4001), "application/json", sendContentLength: false);

            response.Status.Should().Be(400);
            response.Json.GetString().Should().Be(Exceeded);
        }

        [Theory]
        [InlineData("ExhaustiveSearchInstance")]
        [InlineData("AdvancedAnalytics")]
        public async Task TheBodyIsReadBeforeTheGuidIsResolvedSoSizeAndEmptinessAreRefusedForAnyGuidAsync(string route)
        {
            var scaffold = fixture.Shared;
            var path = $"/api/Invoke/{route}/{Guid.NewGuid()}";

            var oversize =
                await fixture.Api.SendAsync("POST", path, scaffold.UserName, Padded(4001), "application/json");
            var empty = await fixture.Api.SendAsync("POST", path, scaffold.UserName, [], "application/json");

            oversize.Status.Should().Be(400);
            oversize.Json.GetString().Should().Be(Exceeded);
            empty.Status.Should().Be(400);
            empty.Json.GetString().Should().Be("Empty POST body.");
        }
    }
}