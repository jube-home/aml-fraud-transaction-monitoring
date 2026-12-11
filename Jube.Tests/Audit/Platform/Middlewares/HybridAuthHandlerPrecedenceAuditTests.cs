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
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.Audit.Platform.Middlewares
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class HybridAuthHandlerPrecedenceAuditTests(DatabaseFixture fixture)
    {
        [Fact]
        public async Task AnApiKeyIsTriedFirstAndItsFailureIsFinalEvenWithAValidBearerTokenAsync()
        {
            var host = await PenTestHost.GetAsync(fixture);

            var response = await host.As(PenTestUser.WithPermission).AsBearer().WithHeader("X-API-KEY", "not-a-key")
                .GetAsync("/api/Me");

            response.Status.Should().Be(401);
        }

        [Fact]
        public async Task AGarbageBearerTokenBeatsAValidCookieAndTheCookieAloneAuthenticatesAsync()
        {
            var host = await PenTestHost.GetAsync(fixture);

            var withBearer = await host.As(PenTestUser.WithPermission)
                .WithHeader("Authorization", "Bearer garbage").GetAsync("/api/Me");

            var cookieOnly = await host.As(PenTestUser.WithPermission).GetAsync("/api/Me");

            withBearer.Status.Should().Be(401);
            cookieOnly.Status.Should().Be(200);
            cookieOnly.Body.Should().Contain(fixture.Seed.UserWithPermission);
        }
    }
}
