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
    public sealed class RequestHardeningMatrixAuditTests
    {
        [Theory]
        [MemberData(nameof(Cases))]
        public async Task OnlyACookieOnlyStateChangingRequestWithCrossSiteOrNoEvidenceIsForbiddenAsync(
            string method, string credential, string evidence)
        {
            var context = MiddlewareProbe.Request(method, "/api/Thing");

            switch (credential)
            {
                case "cookie":
                    context.Request.Headers.Cookie = "authentication-jwt=x";
                    break;
                case "cookie+bearer":
                    context.Request.Headers.Cookie = "authentication-jwt=x";
                    context.Request.Headers.Authorization = "Bearer x";
                    break;
                case "cookie+apikey":
                    context.Request.Headers.Cookie = "authentication-jwt=x";
                    context.Request.Headers["X-API-KEY"] = "x";
                    break;
            }

            if (evidence != "none")
            {
                context.Request.Headers["Sec-Fetch-Site"] = evidence;
            }

            var probe = new MiddlewareProbe();
            await new RequestHardeningMiddleware(probe.Next, TestDynamicEnvironment.Create()).InvokeAsync(context);

            var forbidden = credential == "cookie" && evidence != "same-origin";

            if (forbidden)
            {
                context.Response.StatusCode.Should().Be(403);
                probe.NextCalled.Should().BeFalse();

                return;
            }

            probe.NextCalled.Should().BeTrue();
        }

        public static TheoryData<string, string, string> Cases()
        {
            var data = new TheoryData<string, string, string>();

            foreach (var method in new[] { "POST", "PUT", "PATCH", "DELETE" })
            {
                foreach (var credential in new[] { "cookie", "cookie+bearer", "cookie+apikey", "none" })
                {
                    foreach (var evidence in new[] { "same-origin", "cross-site", "none" })
                    {
                        data.Add(method, credential, evidence);
                    }
                }
            }

            return data;
        }
    }
}
