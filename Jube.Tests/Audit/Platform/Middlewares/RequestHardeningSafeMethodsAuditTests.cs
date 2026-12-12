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
    public sealed class RequestHardeningSafeMethodsAuditTests
    {
        [Theory]
        [InlineData("HEAD", true)]
        [InlineData("OPTIONS", true)]
        [InlineData("PUT", false)]
        [InlineData("PATCH", false)]
        [InlineData("DELETE", false)]
        public async Task ACrossSiteCookieOnlyRequestPassesOnlyForTheSafeMethodsAsync(string method, bool passes)
        {
            var probe = new MiddlewareProbe();
            var middleware = new RequestHardeningMiddleware(probe.Next, TestDynamicEnvironment.Create());
            var context = MiddlewareProbe.Request(method, "/api/Thing");
            context.Request.Headers.Cookie = "authentication-jwt=x";
            context.Request.Headers.Origin = "https://evil.test";

            await middleware.InvokeAsync(context);

            probe.NextCalled.Should().Be(passes);

            if (!passes)
            {
                context.Response.StatusCode.Should().Be(403);
            }
        }
    }
}