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

namespace Jube.Test.Audit.Platform.Endpoints
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AuthenticationEndpointsAuditTests(DatabaseFixture fixture)
    {
        [Theory]
        [InlineData("/api/Authentication/ByUserNamePassword")]
        [InlineData("/api/Authentication/WirePasswordHash")]
        public async Task TheSignInRoutesAreReachableAnonymouslyAsync(string route)
        {
            var host = await PenTestHost.GetAsync(fixture);

            var response = await host.As(PenTestUser.Anonymous).PostJsonAsync(route, "{}");

            response.Status.Should().NotBe(401).And.NotBe(404);
        }

        [Fact]
        public async Task ChangePasswordRequiresASessionAsync()
        {
            var host = await PenTestHost.GetAsync(fixture);

            (await host.As(PenTestUser.Anonymous).PostJsonAsync("/api/Authentication/ChangePassword", "{}"))
                .Status.Should().Be(401);
        }

        [Fact]
        public async Task ABodyOver32KibIsRefusedWith413Async()
        {
            var host = await PenTestHost.GetAsync(fixture);
            var json = "{\"UserName\":\"" + new string('a', 32 * 1024) + "\"}";

            (await host.As(PenTestUser.Anonymous).PostJsonAsync("/api/Authentication/ByUserNamePassword", json))
                .Status.Should().Be(413);
        }
    }
}
