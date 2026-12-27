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
using System.IO;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Middlewares;
using Jube.Test.Audit.Ingestion.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Metadata;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Middlewares
{
    [Trait("Category", "Unit")]
    public sealed class EmptyBodyGuardMiddlewareAuditTests
    {
        private const int FourMebibytes = 4 * 1024 * 1024;

        private static async Task<(DefaultHttpContext Context, NextProbe Next, string? Seen)> SendAsync(string method,
            byte[] body, long? contentLength, string[]? accepts = null, IRequestSizeLimitMetadata? limit = null,
            FakeMaxBodySizeFeature? feature = null)
        {
            string? seen = null;
            var next = new NextProbe(async c =>
            {
                c.Request.Body.Position.Should().Be(0);
                using var reader = new StreamReader(c.Request.Body, leaveOpen: true);
                seen = await reader.ReadToEndAsync();
            });
            var (context, _) = HttpContexts.Create(method, "/api/x", body: body, contentLength: contentLength);
            var metadata = new EndpointMetadataCollection(BuildMetadata(accepts ?? ["application/json"], limit));
            context.SetEndpoint(new Endpoint(null, metadata, "test"));

            if (feature != null)
            {
                context.Features.Set<IHttpMaxRequestBodySizeFeature>(feature);
            }

            await new EmptyBodyGuardMiddleware(next.InvokeAsync).InvokeAsync(context);

            return (context, next, seen);
        }

        private static object[] BuildMetadata(string[] accepts, IRequestSizeLimitMetadata? limit)
        {
            return limit == null
                ? [new AcceptsMetadata(accepts, typeof(object))]
                : [new AcceptsMetadata(accepts, typeof(object)), limit];
        }

        [Theory]
        [InlineData("POST")]
        [InlineData("PUT")]
        [InlineData("PATCH")]
        [InlineData("DELETE")]
        public async Task ABodyDeclaredEmptyIsRefusedForEveryStateChangingMethodAsync(string method)
        {
            var (context, next, _) = await SendAsync(method, [], 0);

            context.Response.StatusCode.Should().Be(400);
            next.Calls.Should().Be(0);
        }

        [Fact]
        public async Task AnEmptyChunkedPostIsRefusedButAnEmptyChunkedDeleteAndAGetAreNotAsync()
        {
            var post = await SendAsync("POST", [], null);
            var delete = await SendAsync("DELETE", [], null);
            var get = await SendAsync("GET", [], 0);

            post.Context.Response.StatusCode.Should().Be(400);
            post.Next.Calls.Should().Be(0);
            delete.Next.Calls.Should().Be(1);
            get.Next.Calls.Should().Be(1);
        }

        [Fact]
        public async Task AnEndpointThatDoesNotAcceptJsonIsNotGuardedAsync()
        {
            var multipart = await SendAsync("POST", [], 0, ["multipart/form-data"]);

            multipart.Next.Calls.Should().Be(1);
            multipart.Context.Response.StatusCode.Should().Be(200);
        }

        [Fact]
        public async Task AnEndpointWithNoAcceptsMetadataIsNotGuardedAsync()
        {
            var next = new NextProbe();
            var (context, _) = HttpContexts.Create("POST", "/api/x", body: [], contentLength: 0);
            context.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(), "test"));

            await new EmptyBodyGuardMiddleware(next.InvokeAsync).InvokeAsync(context);

            next.Calls.Should().Be(1);
        }

        [Theory]
        [InlineData("{\"a\":\"x\\u0000y\"}")]
        [InlineData("{\"a\":1e999}")]
        [InlineData("{\"a\":-1e999}")]
        public async Task ABodyWithAnEscapedNulOrAnOverflowingNumberIsRefusedAsync(string json)
        {
            var body = Encoding.UTF8.GetBytes(json);

            var (context, next, _) = await SendAsync("POST", body, body.Length);

            context.Response.StatusCode.Should().Be(400);
            next.Calls.Should().Be(0);
        }

        [Fact]
        public async Task ABodyWithARawNulByteIsRefusedAsync()
        {
            var body = "{\"\0\"}"u8.ToArray();

            var (context, next, _) = await SendAsync("POST", body, body.Length);

            context.Response.StatusCode.Should().Be(400);
            next.Calls.Should().Be(0);
        }

        [Theory]
        [InlineData("{\"a\":\"x\\\\u0000y\"}")]
        [InlineData("{\"a\":NaN}")]
        [InlineData("{\"a\":1.7976931348623157e308}")]
        [InlineData("{\"a\":\"1e999\"}")]
        [InlineData("{\"a\":1}")]
        public async Task ABodyThatOnlyLooksHostileIsPassedOnRewoundAndReadableInFullAsync(string json)
        {
            var body = Encoding.UTF8.GetBytes(json);

            var (_, next, seen) = await SendAsync("POST", body, body.Length);

            next.Calls.Should().Be(1);
            seen.Should().Be(json);
        }

        private static byte[] Padded(int length)
        {
            var body = new byte[length];
            body.AsSpan().Fill((byte)' ');
            body[0] = (byte)'{';
            body[^1] = (byte)'}';

            return body;
        }

        [Fact]
        public async Task ABodyOfExactlyFourMebibytesIsPassedOnAndOneByteMoreIsRefusedUnreadAsync()
        {
            var exact = await SendAsync("POST", Padded(FourMebibytes), FourMebibytes);
            var over = await SendAsync("POST", Padded(FourMebibytes + 1), FourMebibytes + 1);
            var chunked = await SendAsync("POST", Padded(FourMebibytes + 1), null);

            exact.Next.Calls.Should().Be(1);
            over.Context.Response.StatusCode.Should().Be(413);
            over.Next.Calls.Should().Be(0);
            chunked.Context.Response.StatusCode.Should().Be(413);
            chunked.Next.Calls.Should().Be(0);
        }

        [Fact]
        public async Task AnEndpointWithItsOwnLargerLimitIsInspectedUpToThatLimitAndTheServerLimitIsRaisedAsync()
        {
            var feature = new FakeMaxBodySizeFeature();

            var (context, next, _) = await SendAsync("POST", Padded(FourMebibytes + 1), FourMebibytes + 1,
                limit: new FakeRequestSizeLimit(8388608), feature: feature);

            next.Calls.Should().Be(1);
            context.Response.StatusCode.Should().Be(200);
            feature.MaxRequestBodySize.Should().Be(8388608);
        }
    }
}