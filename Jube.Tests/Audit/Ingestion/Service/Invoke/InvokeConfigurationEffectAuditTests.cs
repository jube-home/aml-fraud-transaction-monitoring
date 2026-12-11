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

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeConfigurationEffectAuditTests(BodyLimitFixture fixture)
        : IClassFixture<BodyLimitFixture>
    {
        private const string Exceeded = "Exceeded the maximum allowed bytes in POST body.";

        private static byte[] PaddedTo(byte[] body, int length)
        {
            var text = Encoding.UTF8.GetString(body).PadRight(length, ' ');

            return Encoding.UTF8.GetBytes(text);
        }

        [Fact]
        public async Task TheInvokeBodyLimitIsInclusiveAtFourThousandBytesAsync()
        {
            var scaffold = fixture.Shared;
            var unique = "lim-" + Guid.NewGuid().ToString("N")[..12];
            var body = Payloads.Example().With("TxnId", unique).With("AccountId", unique).ToBytes();

            var atLimit = await fixture.Api.InvokeAsync(scaffold, PaddedTo(body, 4000));
            var over = await fixture.Api.InvokeAsync(scaffold, PaddedTo(body, 4001));

            atLimit.Status.Should().Be(200);
            over.Status.Should().Be(400);
            over.Json.GetString().Should().Be(Exceeded);
        }

        [Fact]
        public async Task OneKeyGovernsTheTagAndExhaustiveRoutesAsWellAsInvokeAsync()
        {
            var scaffold = fixture.Shared;
            var oversize = PaddedTo("{}"u8.ToArray(), 4001);
            var atLimit = PaddedTo("{}"u8.ToArray(), 4000);

            var tag = await fixture.Api.SendAsync("PUT", "/api/Invoke/Archive/Tag", scaffold.UserName, oversize,
                "application/json");
            var exhaustiveAtLimit = await fixture.Api.SendAsync("POST",
                $"/api/Invoke/ExhaustiveSearchInstance/{Guid.NewGuid()}", scaffold.UserName, atLimit,
                "application/json");
            var exhaustiveOver = await fixture.Api.SendAsync("POST",
                $"/api/Invoke/ExhaustiveSearchInstance/{Guid.NewGuid()}", scaffold.UserName, oversize,
                "application/json");

            tag.Status.Should().Be(400);
            tag.Json.GetString().Should().Be(Exceeded);
            exhaustiveAtLimit.Status.Should().Be(404);
            exhaustiveOver.Status.Should().Be(400);
            exhaustiveOver.Json.GetString().Should().Be(Exceeded);
        }
    }
}
