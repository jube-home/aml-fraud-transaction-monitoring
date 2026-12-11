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
using Jube.Test.Audit.Platform.Support;
using Xunit;

namespace Jube.Test.Audit.Platform.Code
{
    [Trait("Category", "Unit")]
    public sealed class AntiforgeryEndpointExtensionsAuditTests
    {
        private const string Cookie = "authentication-jwt=x";

        [Fact]
        public async Task ACookieOnlySessionWithNoAntiforgeryHeaderIsRefusedAndTheHandlerDoesNotRunAsync()
        {
            await using var host = await AntiforgeryFilterHost.StartAsync();

            var (status, body) = await host.PostAsync(("Cookie", Cookie));

            status.Should().Be(400);
            body.Should().Contain("Missing antiforgery token.");
            host.HandlerRuns().Should().Be(0);
        }

        [Fact]
        public async Task ACookieOnlySessionWithAGarbageAntiforgeryHeaderIsRefusedAsInvalidAsync()
        {
            await using var host = await AntiforgeryFilterHost.StartAsync();

            var (status, body) = await host.PostAsync(("Cookie", Cookie), ("X-XSRF-TOKEN", "garbage"));

            status.Should().Be(400);
            body.Should().Contain("Invalid antiforgery token.");
            host.HandlerRuns().Should().Be(0);
        }

        [Fact]
        public async Task ARequestWithABearerTokenAnApiKeyOrNoCredentialsIsNotBoundByTheFilterAsync()
        {
            await using var host = await AntiforgeryFilterHost.StartAsync();

            (await host.PostAsync(("Cookie", Cookie), ("Authorization", "Bearer x"))).Status.Should().Be(200);
            (await host.PostAsync(("X-API-KEY", "x"))).Status.Should().Be(200);
            (await host.PostAsync()).Status.Should().Be(200);

            host.HandlerRuns().Should().Be(3);
        }
    }
}
