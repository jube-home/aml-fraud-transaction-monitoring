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

using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Middlewares;
using Jube.Test.Audit.Platform.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Xunit;

namespace Jube.Test.Audit.Platform.Middlewares
{
    [Trait("Category", "Unit")]
    public sealed class EmptyBodyGuardMiddlewareAuditTests
    {
        private const int Limit = 4 * 1024 * 1024;

        private static DefaultHttpContext JsonEndpoint(string method, byte[] body, bool setContentLength = true)
        {
            var context = MiddlewareProbe.Request(method, "/api/Thing", null, body, "application/json",
                setContentLength);

            context.SetEndpoint(new Endpoint(_ => Task.CompletedTask,
                new EndpointMetadataCollection(new AcceptsMetadata(["application/json"])), "audit"));

            return context;
        }

        private static async Task<MiddlewareProbe> RunAsync(DefaultHttpContext context)
        {
            var probe = new MiddlewareProbe();
            await new EmptyBodyGuardMiddleware(probe.Next).InvokeAsync(context);

            return probe;
        }

        private static byte[] JsonOfSize(int size)
        {
            const string prefix = "{\"a\":\"";
            const string suffix = "\"}";
            var text = prefix + new string('x', size - prefix.Length - suffix.Length) + suffix;

            return Encoding.UTF8.GetBytes(text);
        }

        [Theory]
        [InlineData("POST")]
        [InlineData("PUT")]
        [InlineData("PATCH")]
        [InlineData("DELETE")]
        public async Task AnEmptyJsonBodyOnAWriteMethodIsRefusedAsync(string method)
        {
            var context = JsonEndpoint(method, []);

            var probe = await RunAsync(context);

            context.Response.StatusCode.Should().Be(400);
            probe.NextCalled.Should().BeFalse();
        }

        [Fact]
        public async Task AnEmptyChunkedPostIsRefusedAsync()
        {
            var context = JsonEndpoint("POST", [], false);

            var probe = await RunAsync(context);

            context.Response.StatusCode.Should().Be(400);
            probe.NextCalled.Should().BeFalse();
        }

        [Fact]
        public async Task AGetWithNoBodyIsPassedOnAsync()
        {
            var context = JsonEndpoint("GET", []);

            (await RunAsync(context)).NextCalled.Should().BeTrue();
        }

        [Fact]
        public async Task ABodyOfExactlyTheInspectionLimitIsPassedOnReadableInFullFromTheStartAsync()
        {
            var body = JsonOfSize(Limit);

            var probe = await RunAsync(JsonEndpoint("POST", body));

            probe.NextCalled.Should().BeTrue();
            probe.BodySeenByNext.Should().Equal(body);
        }

        [Fact]
        public async Task ABodyOneByteOverTheLimitIsRefusedByContentLengthWithPayloadTooLargeAsync()
        {
            var context = JsonEndpoint("POST", JsonOfSize(Limit + 1));

            var probe = await RunAsync(context);

            context.Response.StatusCode.Should().Be(413);
            probe.NextCalled.Should().BeFalse();
        }

        [Fact]
        public async Task AChunkedBodyOneByteOverTheLimitIsRefusedByTheReadLoopWithPayloadTooLargeAsync()
        {
            var context = JsonEndpoint("POST", JsonOfSize(Limit + 1), false);

            var probe = await RunAsync(context);

            context.Response.StatusCode.Should().Be(413);
            probe.NextCalled.Should().BeFalse();
        }

        [Theory]
        [InlineData("{\"a\":\"x\\u0000y\"}", false)]
        [InlineData("{\"a\":1e999}", false)]
        [InlineData("{\"a\":-1e999}", false)]
        [InlineData("{\"a\":\"\\\\u0000\"}", true)]
        [InlineData("{\"a\":NaN}", true)]
        [InlineData("{\"a\":1e308}", true)]
        public async Task EscapedNulAndOverflowingNumbersAreRefusedAndTheControlsArePassedOnAsync(string json,
            bool passed)
        {
            var context = JsonEndpoint("POST", Encoding.UTF8.GetBytes(json));

            var probe = await RunAsync(context);

            probe.NextCalled.Should().Be(passed);

            if (!passed)
            {
                context.Response.StatusCode.Should().Be(400);
            }
        }

        [Fact]
        public async Task ARawNulByteInTheBodyIsRefusedAsync()
        {
            var body = "{\"a\":\"xy\"}"u8.ToArray().ToList();
            body[7] = 0;

            var context = JsonEndpoint("POST", [.. body]);

            var probe = await RunAsync(context);

            context.Response.StatusCode.Should().Be(400);
            probe.NextCalled.Should().BeFalse();
        }

        [Fact]
        public async Task ADeleteCarryingAnOverflowingNumberIsPassedOnBecauseOnlyPostPutAndPatchAreInspectedAsync()
        {
            var context = JsonEndpoint("DELETE", "{\"a\":1e999}"u8.ToArray());

            (await RunAsync(context)).NextCalled.Should().BeTrue();
        }

        [Fact]
        public async Task AnEndpointThatDoesNotAcceptJsonIsNeverInspectedAsync()
        {
            var context = MiddlewareProbe.Request("POST", "/api/Thing", null, [], "application/json");

            (await RunAsync(context)).NextCalled.Should().BeTrue();
        }
    }
}
