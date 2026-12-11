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
    public sealed class ClientShellFallbackAuditTests(DatabaseFixture fixture)
    {
        [Fact]
        public async Task AnAnonymousClientRouteNeverReturnsProtectedDataAsync()
        {
            var host = await PenTestHost.GetAsync(fixture);

            var response = await host.As(PenTestUser.Anonymous).GetAsync("/cases?x=1");

            response.Status.Should().BeOneOf(200, 302, 404);
            response.Body.TrimStart().Should().NotStartWith("{").And.NotStartWith("[");
        }

        [Fact]
        public async Task AnUnknownApiPathIsNeverAnsweredWithTheClientShellAsync()
        {
            var host = await PenTestHost.GetAsync(fixture);

            var response = await host.As(PenTestUser.Anonymous).GetAsync("/api/DoesNotExist");

            response.Status.Should().BeOneOf(401, 404);
            response.Body.ToLowerInvariant().Should().NotContain("<html");
        }

        [Theory]
        [InlineData("/%20/api/ApplicationLogEntry%20/")]
        [InlineData("//api/ApplicationLogEntry")]
        [InlineData("/;/api/ApplicationLogEntry")]
        [InlineData("/%09/api/ApplicationLogEntry")]
        [InlineData("/x/..;/api/ApplicationLogEntry")]
        public async Task ADisguisedApiPathIsAnsweredNotFoundAndNeverTheClientShellAsync(string path)
        {
            var host = await PenTestHost.GetAsync(fixture);

            foreach (var user in new[] { PenTestUser.Anonymous, PenTestUser.WithPermission })
            {
                var response = await host.As(user).GetAsync(path);

                response.Status.Should().Be(404);
                response.Body.ToLowerInvariant().Should().NotContain("<html");
            }
        }

        [Theory]
        [InlineData("/anything")]
        [InlineData("/cases/not-a-number")]
        public async Task APathThatIsNotAClientRouteIsAnsweredNotFoundWhateverTheRefererAsync(string path)
        {
            var host = await PenTestHost.GetAsync(fixture);

            foreach (var user in new[] { PenTestUser.Anonymous, PenTestUser.WithPermission })
            {
                var response = await host.As(user).GetAsync(path, ("Referer", "/api/ApplicationLogEntry"));

                response.Status.Should().Be(404);
                response.Body.ToLowerInvariant().Should().NotContain("<html");
            }
        }

        [Theory]
        [InlineData("/")]
        [InlineData("/cases/42")]
        [InlineData("/ask-jooby")]
        public async Task ADeepLinkToAClientRouteIsAnsweredTheClientShellAsync(string path)
        {
            var host = await PenTestHost.GetAsync(fixture);

            var response = await host.As(PenTestUser.Anonymous).GetAsync(path, ("Referer", "/api/ApplicationLogEntry"));

            response.Status.Should().Be(200);
            response.Body.ToLowerInvariant().Should().Contain("<html");
        }

        [Fact]
        public async Task APathWithAFileExtensionIsNotServedTheClientShellAsync()
        {
            var host = await PenTestHost.GetAsync(fixture);

            var response = await host.As(PenTestUser.Anonymous).GetAsync("/missing.js");

            response.Status.Should().Be(404);
            response.Body.ToLowerInvariant().Should().NotContain("<html");
        }
    }
}
