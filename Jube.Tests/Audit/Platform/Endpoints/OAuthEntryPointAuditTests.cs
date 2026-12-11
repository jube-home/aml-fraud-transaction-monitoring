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
    public sealed class OAuthEntryPointAuditTests(DatabaseFixture fixture)
    {
        [Theory]
        [InlineData("/api/Authentication/OAuth?redirectUrl=//evil.test")]
        [InlineData("/api/Authentication/OAuth?redirectUrl=/cases")]
        public async Task WithOAuthOffTheEntryPointIsNotFoundAndNeverRedirectsAsync(string target)
        {
            var host = await PenTestHost.GetAsync(fixture);

            var response = await host.As(PenTestUser.Anonymous).GetAsync(target);

            response.Status.Should().Be(404);
            response.Location.Should().BeNull();
        }
    }
}
