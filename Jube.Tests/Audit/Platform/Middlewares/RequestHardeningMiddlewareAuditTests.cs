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

using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Middlewares;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Audit.Platform.Middlewares
{
    [Trait("Category", "Unit")]
    public sealed class RequestHardeningMiddlewareAuditTests
    {
        private static async Task<(MiddlewareProbe Probe, DefaultHttpContext Context)> RunAsync(
            DefaultHttpContext context, IReadOnlyDictionary<string, string>? settings = null)
        {
            var probe = new MiddlewareProbe();
            var middleware = new RequestHardeningMiddleware(probe.Next, TestDynamicEnvironment.Create(settings));

            await middleware.InvokeAsync(context);

            return (probe, context);
        }

        private static DefaultHttpContext CookieOnly(string method, string path = "/api/Thing")
        {
            var context = MiddlewareProbe.Request(method, path);
            context.Request.Headers.Cookie = "authentication-jwt=x";

            return context;
        }

        [Theory]
        [InlineData("/api/x", "?a=%00")]
        [InlineData("/api/x", "?a=\0")]
        public async Task ANulInThePathOrQueryIsRefusedWithBadRequestBeforeTheNextMiddlewareAsync(string path,
            string? query)
        {
            var (probe, context) = await RunAsync(MiddlewareProbe.Request("GET", path, query));

            context.Response.StatusCode.Should().Be(400);
            probe.NextCalled.Should().BeFalse();
        }

        [Theory]
        [InlineData("?sortField=createdDate%20ASC%20--%20")]
        [InlineData("?sortField=createdDate'")]
        [InlineData("?sortField=1createdDate")]
        [InlineData("?sortField=created.date")]
        [InlineData("?sortField=createdDate&sortField=x;y")]
        [InlineData("?sortDirection=asc%20--")]
        [InlineData("?sortDirection=desc'")]
        [InlineData("?sortDirection=(SELECT%201)")]
        public async Task ASortFieldOrSortDirectionThatIsNotAPlainNameIsRefusedWithBadRequestAsync(
            string query)
        {
            var (probe, context) = await RunAsync(MiddlewareProbe.Request("GET", "/api/x", query));

            context.Response.StatusCode.Should().Be(400);
            probe.NextCalled.Should().BeFalse();
        }

        [Theory]
        [InlineData("/api/x", "?sortField=createdDate&sortDirection=asc")]
        [InlineData("/api/x", "?sortField=response_time1&sortDirection=DESC")]
        [InlineData("/api/x", "?sortField=&sortDirection=")]
        [InlineData("/api/x", "?sortField=sortField&sortDirection=sortDirection")]
        [InlineData("/api/x", "?take=10")]
        [InlineData("/page", "?sortField=not%20a%20name")]
        public async Task ANamedSortAnOmittedSortAndASortOutsideTheApiArePassedOnAsync(string path, string query)
        {
            var (probe, _) = await RunAsync(MiddlewareProbe.Request("GET", path, query));

            probe.NextCalled.Should().BeTrue();
        }

        [Theory]
        [InlineData("Sec-Fetch-Site", "cross-site")]
        [InlineData("Origin", "https://evil.test")]
        [InlineData("Referer", "https://evil.test/p")]
        [InlineData(null, null)]
        public async Task ACookieOnlyPostWithCrossOriginOrNoOriginEvidenceIsForbiddenAsync(string? header,
            string? value)
        {
            var context = CookieOnly("POST");

            if (header != null)
            {
                context.Request.Headers[header] = value;
            }

            var (probe, result) = await RunAsync(context);

            result.Response.StatusCode.Should().Be(403);
            probe.NextCalled.Should().BeFalse();
        }

        [Theory]
        [InlineData("Sec-Fetch-Site", "same-origin", null)]
        [InlineData("Sec-Fetch-Site", "none", null)]
        [InlineData("Origin", "https://app.test", null)]
        [InlineData("Referer", "https://app.test/page", null)]
        [InlineData("Origin", "https://front.test", "front.test")]
        public async Task ACookieOnlyPostWithSameOriginEvidenceIsPassedOnAsync(string header, string value,
            string? forwardedHost)
        {
            var context = CookieOnly("POST");
            context.Request.Headers[header] = value;

            if (forwardedHost != null)
            {
                context.Request.Headers["X-Forwarded-Host"] = forwardedHost;
            }

            var (probe, _) = await RunAsync(context);

            probe.NextCalled.Should().BeTrue();
        }

        [Fact]
        public async Task TheSameOriginRuleBindsOnlyCookieOnlySessionsAndIsOnUnlessTheSettingIsFalseAsync()
        {
            foreach (var credential in new[] { ("Authorization", "Bearer x"), ("X-API-KEY", "x"), (null, null) })
            {
                var context = MiddlewareProbe.Request("POST", "/api/Thing");
                context.Request.Headers.Origin = "https://evil.test";

                if (credential.Item1 != null)
                {
                    context.Request.Headers[credential.Item1] = credential.Item2;
                }

                (await RunAsync(context)).Probe.NextCalled.Should().BeTrue();
            }

            var cookieContext = CookieOnly("POST");
            cookieContext.Request.Headers.Origin = "https://evil.test";

            (await RunAsync(cookieContext, new Dictionary<string, string> { ["CsrfOriginCheck"] = "False" }))
                .Probe.NextCalled.Should().BeTrue();
        }

        [Theory]
        [InlineData("/api/ActivationWatcher/Replay")]
        [InlineData("/api/Watcher/Stream")]
        [InlineData("/api/ServiceChange/Stream")]
        [InlineData("/api/GetCaseByIdQuery")]
        [InlineData("/api/GetCaseBySessionCaseSearchCompileQuery")]
        [InlineData("/api/SessionCaseSearchCompiledSql")]
        [InlineData("/api/Invoke/EntityAnalysisModel/Callback")]
        [InlineData("/api/Session/Extend")]
        public async Task ACrossSiteGetToASideEffectingPrefixIsForbiddenForACookieSessionAsync(string path)
        {
            var context = CookieOnly("GET", path);
            context.Request.Headers["Sec-Fetch-Site"] = "cross-site";

            var (probe, result) = await RunAsync(context);

            result.Response.StatusCode.Should().Be(403);
            probe.NextCalled.Should().BeFalse();
        }

        [Fact]
        public async Task AnOrdinaryCrossSiteGetOfACookieSessionIsAllowedAsync()
        {
            var context = CookieOnly("GET", "/api/EntityAnalysisModel");
            context.Request.Headers["Sec-Fetch-Site"] = "cross-site";

            (await RunAsync(context)).Probe.NextCalled.Should().BeTrue();
        }

        [Theory]
        [InlineData("null", 400)]
        [InlineData(" null ", 400)]
        [InlineData("{\"a\":null}", 200)]
        public async Task ABareNullJsonBodyIsRefusedAndAnObjectHoldingNullIsPassedOnWithTheBodyIntactAsync(
            string body, int expected)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(body);
            var context = MiddlewareProbe.Request("POST", "/api/Thing", null, bytes, "application/json");

            var (probe, result) = await RunAsync(context);

            if (expected == 400)
            {
                result.Response.StatusCode.Should().Be(400);
                probe.NextCalled.Should().BeFalse();

                return;
            }

            probe.NextCalled.Should().BeTrue();
            probe.BodySeenByNext.Should().Equal(bytes);
        }

        [Theory]
        [InlineData("/api/Invoke/x")]
        [InlineData("/api/Mfa/x")]
        [InlineData("/api/MockHttpAdaptation/x")]
        [InlineData("/api/ExhaustiveInstanceJson/Upload")]
        public async Task ABareNullJsonBodyToAnExemptPrefixIsPassedOnAsync(string path)
        {
            var context = MiddlewareProbe.Request("POST", path, null, [.. "null"u8], "application/json");

            (await RunAsync(context)).Probe.NextCalled.Should().BeTrue();
        }

        [Theory]
        [InlineData("/api/Authentication/ByNegotiate")]
        [InlineData("/api/Authentication/ByNegotiateMfa")]
        public async Task TheNegotiateRoutesAreNotFoundUnlessNegotiateAuthenticationIsOnAsync(string path)
        {
            var (off, offContext) = await RunAsync(MiddlewareProbe.Request("POST", path));

            offContext.Response.StatusCode.Should().Be(404);
            off.NextCalled.Should().BeFalse();

            var (on, _) = await RunAsync(MiddlewareProbe.Request("POST", path),
                new Dictionary<string, string> { ["NegotiateAuthentication"] = "True" });

            on.NextCalled.Should().BeTrue();
        }

        [Theory]
        [InlineData("GET", "/anything", "X-Original-URL", "/api/ApplicationLogEntry", false)]
        [InlineData("GET", "/anything", "X-Rewrite-URL", "/api/ApplicationLogEntry?take=1", false)]
        [InlineData("GET", "/cases", "X-Original-URL", "/%20/api/ApplicationLogEntry", false)]
        [InlineData("POST", "/api/Me", "X-Rewrite-URL", "/api/UserRegistry", false)]
        [InlineData("GET", "/api/Me", "X-Original-URL", "/api/Me", true)]
        [InlineData("GET", "/cases", "X-Original-URL", "/cases", true)]
        [InlineData("GET", "/anything", "X-Rewrite-URL", "/cases/42", true)]
        public async Task ARewriteHeaderThatRedirectsToAnotherApiAddressIsRefusedWithBadRequestAsync(string method,
            string path, string header, string value, bool passedOn)
        {
            var context = MiddlewareProbe.Request(method, path);
            context.Request.Headers[header] = value;

            var (probe, result) = await RunAsync(context);

            probe.NextCalled.Should().Be(passedOn);

            if (!passedOn)
            {
                result.Response.StatusCode.Should().Be(400);
            }
        }
    }
}
