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
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Middlewares
{
    [Trait("Category", "Unit")]
    public sealed class RequestHardeningCsrfAuditTests
    {
        private const string Callback = "/api/Invoke/EntityAnalysisModel/Callback/8e03978e-40d5-43e8-bc93-6894a57f9324";

        private static async Task<(int Status, int Calls)> SendAsync(string method, string path,
            Dictionary<string, string> headers, bool cookie = true, string csrfSetting = "True")
        {
            var next = new NextProbe();
            var middleware = new RequestHardeningMiddleware(next.InvokeAsync,
                TestDynamicEnvironment.Create(new Dictionary<string, string> { ["CsrfOriginCheck"] = csrfSetting }));
            var (context, _) = HttpContexts.Create(method, path);

            if (cookie)
            {
                context.Request.Headers.Cookie = "authentication-jwt=abc";
            }

            foreach (var (name, value) in headers)
            {
                context.Request.Headers[name] = value;
            }

            await middleware.InvokeAsync(context);

            return (context.Response.StatusCode, next.Calls);
        }

        private static Dictionary<string, string> Headers(params (string Name, string Value)[] pairs)
        {
            var headers = new Dictionary<string, string>();

            foreach (var (name, value) in pairs)
            {
                headers[name] = value;
            }

            return headers;
        }

        [Theory]
        [InlineData("cross-site", false)]
        [InlineData("same-site", false)]
        [InlineData("same-origin", true)]
        [InlineData("none", true)]
        public async Task ACookieSessionPostIsJudgedBySecFetchSiteWhenTheBrowserSendsItAsync(string site, bool allowed)
        {
            var (status, calls) = await SendAsync("POST", "/api/Cases", Headers(("Sec-Fetch-Site", site)));

            calls.Should().Be(allowed ? 1 : 0);
            status.Should().Be(allowed ? 200 : 403);
        }

        [Theory]
        [InlineData("Origin", "https://app.example.com", true)]
        [InlineData("Origin", "https://app.example.com:443", true)]
        [InlineData("Origin", "https://evil.example.com", false)]
        [InlineData("Origin", "null", false)]
        [InlineData("Referer", "https://app.example.com/page", true)]
        public async Task WithoutSecFetchSiteTheOriginOrRefererMustMatchTheHostAsync(string header, string value,
            bool allowed)
        {
            var (status, calls) = await SendAsync("POST", "/api/Cases", Headers((header, value)));

            calls.Should().Be(allowed ? 1 : 0);
            status.Should().Be(allowed ? 200 : 403);
        }

        [Fact]
        public async Task ACookiePostWithNeitherOriginNorRefererIsRefusedAsync()
        {
            var (status, calls) = await SendAsync("POST", "/api/Cases", Headers());

            (status, calls).Should().Be((403, 0));
        }

        [Fact]
        public async Task TheForwardedHostCountsAsTheRequestHostAsync()
        {
            var (status, calls) = await SendAsync("POST", "/api/Cases",
                Headers(("Origin", "https://proxy.example.com"), ("X-Forwarded-Host", "proxy.example.com, inner")));

            (status, calls).Should().Be((200, 1));
        }

        [Theory]
        [InlineData("Authorization", "Bearer x")]
        [InlineData("X-API-KEY", "k")]
        public async Task ACallerThatPresentsACredentialHeaderIsNeverOriginCheckedAsync(string header, string value)
        {
            var (status, calls) = await SendAsync("POST", "/api/Cases",
                Headers(("Sec-Fetch-Site", "cross-site"), (header, value)));

            (status, calls).Should().Be((200, 1));
        }

        [Fact]
        public async Task ARequestWithoutTheSessionCookieOrWithTheCheckSwitchedOffIsNeverOriginCheckedAsync()
        {
            var cookieless = await SendAsync("POST", "/api/Cases", Headers(("Sec-Fetch-Site", "cross-site")),
                cookie: false);
            var off = await SendAsync("POST", "/api/Cases", Headers(("Sec-Fetch-Site", "cross-site")),
                csrfSetting: "False");

            cookieless.Should().Be((200, 1));
            off.Should().Be((200, 1));
        }

        [Theory]
        [InlineData(Callback, "cross-site", 403)]
        [InlineData("/api/Session/Extend", "cross-site", 403)]
        [InlineData("/api/Cases", "cross-site", 200)]
        [InlineData(Callback, null, 200)]
        [InlineData(Callback, "same-origin", 200)]
        public async Task OnlyTheSideEffectingGetsAreRefusedWhenCrossSiteAsync(string path, string? site, int expected)
        {
            var headers = site == null ? Headers() : Headers(("Sec-Fetch-Site", site));

            var (status, calls) = await SendAsync("GET", path, headers);

            status.Should().Be(expected);
            calls.Should().Be(expected == 200 ? 1 : 0);
        }
    }
}
