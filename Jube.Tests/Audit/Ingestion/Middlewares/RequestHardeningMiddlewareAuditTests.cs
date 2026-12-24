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
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Middlewares;
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Middlewares
{
    [Trait("Category", "Unit")]
    public sealed class RequestHardeningMiddlewareAuditTests
    {
        private const string Json = "application/json";

        private static RequestHardeningMiddleware Middleware(NextProbe next,
            Dictionary<string, string>? settings = null)
        {
            return new RequestHardeningMiddleware(next.InvokeAsync,
                TestDynamicEnvironment.Create(settings ?? new Dictionary<string, string>()));
        }

        private static byte[] Bytes(string text)
        {
            return Encoding.UTF8.GetBytes(text);
        }

        [Theory]
        [InlineData("/api/Invoke/Sanction", "?multiPartString=a%00b")]
        [InlineData("/api/x\0y", "")]
        public async Task ANulByteOrItsPercentEncodingInThePathOrQueryIsRefusedAsync(string path, string query)
        {
            var next = new NextProbe();
            var (context, _) = HttpContexts.Create("GET", path, query);

            await Middleware(next).InvokeAsync(context);

            context.Response.StatusCode.Should().Be(400);
            next.Calls.Should().Be(0);
        }

        [Fact]
        public async Task AnEncodedPercentFollowedByTwoZerosIsNotANulAndIsPassedOnAsync()
        {
            var next = new NextProbe();
            var (context, _) = HttpContexts.Create("GET", "/api/x", "?a=%2500");

            await Middleware(next).InvokeAsync(context);

            next.Calls.Should().Be(1);
            context.Response.StatusCode.Should().Be(200);
        }

        [Fact]
        public async Task AnOrdinaryRequestIsPassedOnExactlyOnceAsync()
        {
            var next = new NextProbe();
            var (context, _) = HttpContexts.Create("GET", "/api/x", "?a=b");

            await Middleware(next).InvokeAsync(context);

            next.Calls.Should().Be(1);
            context.Response.StatusCode.Should().Be(200);
        }

        public static TheoryData<string, string> NullBodies()
        {
            var rows = new TheoryData<string, string>();

            foreach (var method in new[] { "POST", "PUT", "PATCH", "DELETE" })
            {
                rows.Add(method, "null");
                rows.Add(method, "  null\r\n");
                rows.Add(method, "﻿null");
            }

            return rows;
        }

        [Theory]
        [MemberData(nameof(NullBodies))]
        public async Task AJsonBodyThatIsTheNullLiteralIsRefusedForEveryStateChangingMethodAsync(string method,
            string body)
        {
            var next = new NextProbe();
            var (context, _) = HttpContexts.Create(method, "/api/Something", contentType: Json,
                body: Bytes(body));

            await Middleware(next).InvokeAsync(context);

            context.Response.StatusCode.Should().Be(400);
            next.Calls.Should().Be(0);
        }

        [Theory]
        [InlineData("nul")]
        [InlineData("NULL")]
        [InlineData("[null]")]
        [InlineData("{}")]
        public async Task ABodyThatOnlyResemblesNullIsPassedOnWithTheBodyRewoundAsync(string body)
        {
            string? seen = null;
            var next = new NextProbe(async c =>
            {
                c.Request.Body.Position.Should().Be(0);
                using var reader = new StreamReader(c.Request.Body, leaveOpen: true);
                seen = await reader.ReadToEndAsync();
            });
            var (context, _) = HttpContexts.Create("POST", "/api/Something", contentType: Json, body: Bytes(body));

            await Middleware(next).InvokeAsync(context);

            next.Calls.Should().Be(1);
            seen.Should().Be(body);
        }

        [Fact]
        public async Task TheNullLiteralIsOnlyRefusedForStateChangingJsonRequestsAsync()
        {
            var getNext = new NextProbe();
            var textNext = new NextProbe();
            var problemNext = new NextProbe();
            var (get, _) = HttpContexts.Create("GET", "/api/Something", contentType: Json, body: Bytes("null"));
            var (text, _) = HttpContexts.Create("POST", "/api/Something", contentType: "text/plain",
                body: Bytes("null"));
            var (problem, _) = HttpContexts.Create("POST", "/api/Something", contentType: "application/problem+json",
                body: Bytes("null"));

            await Middleware(getNext).InvokeAsync(get);
            await Middleware(textNext).InvokeAsync(text);
            await Middleware(problemNext).InvokeAsync(problem);

            getNext.Calls.Should().Be(1);
            textNext.Calls.Should().Be(1);
            problemNext.Calls.Should().Be(0);
            problem.Response.StatusCode.Should().Be(400);
        }

        [Theory]
        [InlineData("/api/Invoke/EntityAnalysisModel/8e03978e-40d5-43e8-bc93-6894a57f9324", true)]
        [InlineData("/API/INVOKE/Archive/Tag", true)]
        [InlineData("/api/MockHttpAdaptation/x", true)]
        [InlineData("/api/Mfa/Verify", true)]
        [InlineData("/api/ExhaustiveInstanceJson/Upload", true)]
        [InlineData("/api/InvokeOther", true)]
        [InlineData("/api/Cases", false)]
        public async Task TheNullLiteralCheckIsSkippedForTheRoutesThatAnswerForThemselvesAsync(string path,
            bool exempt)
        {
            var next = new NextProbe(c =>
            {
                c.Request.Body.Position.Should().Be(0);

                return Task.CompletedTask;
            });
            var (context, _) = HttpContexts.Create("POST", path, contentType: Json, body: Bytes("null"));

            await Middleware(next).InvokeAsync(context);

            next.Calls.Should().Be(exempt ? 1 : 0);
            context.Response.StatusCode.Should().Be(exempt ? 200 : 400);
        }

        [Theory]
        [InlineData(1023, 1023, 400)]
        [InlineData(1024, 1024, 200)]
        [InlineData(1025, 1025, 200)]
        [InlineData(1024, -2, 200)]
        public async Task OnlyABodyShorterThanTheInspectionWindowIsTestedForTheNullLiteralAsync(int length,
            int declared, int expectedStatus)
        {
            var body = "null".PadRight(length, ' ');
            var next = new NextProbe();
            var (context, _) = HttpContexts.Create("POST", "/api/Cases", contentType: Json, body: Bytes(body),
                contentLength: declared == -2 ? null : declared);

            await Middleware(next).InvokeAsync(context);

            context.Response.StatusCode.Should().Be(expectedStatus);
            next.Calls.Should().Be(expectedStatus == 200 ? 1 : 0);
        }

        [Fact]
        public async Task EveryResponseIsStampedNosniffUnlessTheHandlerSetItsOwnValueAsync()
        {
            var plain = new NextProbe();
            var custom = new NextProbe(c =>
            {
                c.Response.Headers.XContentTypeOptions = "custom";

                return Task.CompletedTask;
            });
            var (plainContext, plainResponse) = HttpContexts.Create("GET", "/api/x");
            var (customContext, customResponse) = HttpContexts.Create("GET", "/api/x");

            await Middleware(plain).InvokeAsync(plainContext);
            await plainResponse.FireAsync();
            await Middleware(custom).InvokeAsync(customContext);
            await customResponse.FireAsync();

            plainContext.Response.Headers.XContentTypeOptions.ToString().Should().Be("nosniff");
            customContext.Response.Headers.XContentTypeOptions.ToString().Should().Be("custom");
        }

        [Fact]
        public async Task ABadHttpRequestFromTheHandlerBecomesItsOwnStatusWithoutAnExceptionAsync()
        {
            var next = new NextProbe(_ => throw new BadHttpRequestException("too large", 413));
            var (context, _) = HttpContexts.Create("POST", "/api/x");

            await Middleware(next).InvokeAsync(context);

            context.Response.StatusCode.Should().Be(413);
        }

        [Fact]
        public async Task InvalidUtf8AndAnUnknownCharsetBecome400AndAnyOtherFailureStillPropagatesAsync()
        {
            var utf8 = new NextProbe(_ => throw new InvalidOperationException("x", new DecoderFallbackException()));
            var charset = new NextProbe(_ => throw new InvalidOperationException(
                "The character set provided in ContentType is invalid: charset 'x' is not a known encoding"));
            var other = new NextProbe(_ => throw new InvalidOperationException("other"));
            var (utf8Context, _) = HttpContexts.Create("POST", "/api/x");
            var (charsetContext, _) = HttpContexts.Create("POST", "/api/x");
            var (otherContext, _) = HttpContexts.Create("POST", "/api/x");

            await Middleware(utf8).InvokeAsync(utf8Context);
            await Middleware(charset).InvokeAsync(charsetContext);
            var act = () => Middleware(other).InvokeAsync(otherContext);

            utf8Context.Response.StatusCode.Should().Be(400);
            charsetContext.Response.StatusCode.Should().Be(400);
            await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("other");
        }

        [Fact]
        public async Task NegotiateAuthenticationIsNotFoundUnlessSwitchedOnAsync()
        {
            var offNext = new NextProbe();
            var onNext = new NextProbe();
            var (off, _) = HttpContexts.Create("GET", "/api/Authentication/ByNegotiate");
            var (on, _) = HttpContexts.Create("GET", "/api/Authentication/ByNegotiate");

            await Middleware(offNext, new Dictionary<string, string> { ["NegotiateAuthentication"] = "False" })
                .InvokeAsync(off);
            await Middleware(onNext, new Dictionary<string, string> { ["NegotiateAuthentication"] = "True" })
                .InvokeAsync(on);

            off.Response.StatusCode.Should().Be(404);
            offNext.Calls.Should().Be(0);
            onNext.Calls.Should().Be(1);
        }
    }
}