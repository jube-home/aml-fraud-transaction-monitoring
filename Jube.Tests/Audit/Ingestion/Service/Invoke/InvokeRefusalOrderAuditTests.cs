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
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class InvokeRefusalOrderAuditTests(BodyLimitFixture fixture) : IClassFixture<BodyLimitFixture>
    {
        private const string Route = "/api/Invoke/EntityAnalysisModel/";

        private static byte[] Oversize()
        {
            return Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(Payloads.Example().ToBytes()).PadRight(4001, ' '));
        }

        [Fact]
        public async Task AnUngrantedModelAndAnUnknownModelRefuseWithTheSameBodiesForEveryMalformedRequestAsync()
        {
            var scaffold = fixture.Shared;
            var user = scaffold.OtherUserName;
            var valid = Payloads.Example().ToBytes();

            var ungranted = await ForAsync(scaffold.ModelGuid.ToString());
            var unknown = await ForAsync(Guid.NewGuid().ToString());

            ungranted.Select(s => s.Status).Should().Equal(403, 400, 400, 400);
            unknown.Select(s => s.Status).Should().Equal(404, 400, 400, 400);
            ungranted[1].Json.GetString().Should().Be("Empty POST body.");
            ungranted[2].Json.GetString().Should().Be("Exceeded the maximum allowed bytes in POST body.");
            ungranted[3].Json.GetString().Should().Be("The Idempotency-Key header is not valid.");

            foreach (var index in new[] { 1, 2, 3 })
            {
                unknown[index].BodyBytes.Should().Equal(ungranted[index].BodyBytes);
                unknown[index].ContentType.Should().StartWith("application/json");
            }

            ungranted[0].BodyBytes.Should().BeEmpty();
            unknown[0].BodyBytes.Should().BeEmpty();

            return;

            async Task<InvokeResponse[]> ForAsync(string guid)
            {
                return
                [
                    await fixture.Api.SendAsync("POST", Route + guid, user, valid, "application/json"),
                    await fixture.Api.SendAsync("POST", Route + guid, user, [], "application/json"),
                    await fixture.Api.SendAsync("POST", Route + guid, user, Oversize(), "application/json"),
                    await fixture.Api.SendAsync("POST", Route + guid, user, valid, "application/json", true,
                        CancellationToken.None,
                        ("Idempotency-Key", "a\"b"))
                ];
            }
        }

        [Fact]
        public async Task AChunkedBodyIsRefusedAsNotFoundForAnUnknownModelAndForbiddenForAnUngrantedUserAsync()
        {
            var scaffold = fixture.Shared;
            var body = Payloads.Example().ToBytes();

            var unknown = await fixture.Api.SendAsync("POST", Route + Guid.NewGuid(), scaffold.UserName, body,
                "application/json", sendContentLength: false);
            var ungranted = await fixture.Api.SendAsync("POST", Route + scaffold.ModelGuid, scaffold.OtherUserName,
                body, "application/json", sendContentLength: false);
            var counters = fixture.Engine.Engine.Context.Counters;
            var model = counters.HttpCounterModel;
            var granted = await fixture.Api.SendAsync("POST", Route + scaffold.ModelGuid, scaffold.UserName, body,
                "application/json", sendContentLength: false);

            unknown.Status.Should().Be(404);
            ungranted.Status.Should().Be(403);
            granted.Status.Should().Be(400);
            granted.Json.GetString().Should().Be("Content body is zero length.");
            (counters.HttpCounterModel - model).Should().Be(1);
        }
    }
}