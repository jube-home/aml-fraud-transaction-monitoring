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
using Jube.App.Middlewares;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Platform.Middlewares
{
    [Trait("Category", "Unit")]
    public sealed class RequestHardeningOriginEdgeAuditTests
    {
        private static async Task<bool> PassedAsync(string header, string value, string? secFetchSite = null)
        {
            var probe = new MiddlewareProbe();
            var middleware = new RequestHardeningMiddleware(probe.Next, TestDynamicEnvironment.Create());
            var context = MiddlewareProbe.Request("POST", "/api/Thing");
            context.Request.Headers.Cookie = "authentication-jwt=x";
            context.Request.Headers[header] = value;

            if (secFetchSite != null)
            {
                context.Request.Headers["Sec-Fetch-Site"] = secFetchSite;
            }

            await middleware.InvokeAsync(context);

            if (!probe.NextCalled)
            {
                context.Response.StatusCode.Should().Be(403);
            }

            return probe.NextCalled;
        }

        [Theory]
        [InlineData("Origin", "null", false)]
        [InlineData("Origin", "https://app.test.evil.test", false)]
        [InlineData("Origin", "https://APP.TEST", true)]
        [InlineData("Origin", "https://app.test:8443", false)]
        [InlineData("Origin", "https://app.test:443", true)]
        [InlineData("Origin", "ftp://app.test", false)]
        [InlineData("Referer", "not a url", false)]
        public async Task TheOriginMustMatchTheRequestAuthorityExactlyAsync(string header, string value, bool allowed)
        {
            (await PassedAsync(header, value)).Should().Be(allowed);
        }

        [Fact]
        public async Task WhenSecFetchSiteIsPresentItAloneDecidesEvenWithAMatchingOriginAsync()
        {
            (await PassedAsync("Origin", "https://app.test", "cross-site")).Should().BeFalse();
        }
    }
}