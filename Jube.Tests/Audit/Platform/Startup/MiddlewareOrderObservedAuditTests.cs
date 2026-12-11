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

namespace Jube.Test.Audit.Platform.Startup
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class MiddlewareOrderObservedAuditTests(DatabaseFixture fixture)
    {
        [Fact]
        public async Task HardeningRunsBeforeAuthenticationSoANulInTheQueryIsRefusedWith400ForAnAnonymousCallerAsync()
        {
            var host = await PenTestHost.GetAsync(fixture);

            var response = await host.As(PenTestUser.Anonymous).GetAsync("/api/Me?x=%00");

            response.Status.Should().Be(400);
            response.Header("X-Content-Type-Options").Should().Be("nosniff");
        }

        [Fact]
        public async Task AuthenticationRunsBeforeTheEmptyBodyGuardSoAnAnonymousEmptyPostIsUnauthorisedAsync()
        {
            var host = await PenTestHost.GetAsync(fixture);

            var response = await host.As(PenTestUser.Anonymous)
                .SendAsync("POST", "/api/EntityAnalysisModel", [], "application/json");

            response.Status.Should().Be(401);
        }
    }
}
