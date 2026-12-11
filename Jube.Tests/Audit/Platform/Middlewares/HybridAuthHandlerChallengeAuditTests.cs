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
    public sealed class HybridAuthHandlerChallengeAuditTests(DatabaseFixture fixture)
    {
        [Fact]
        public async Task AnAnonymousApiRequestIsChallengedWith401AndNeverRedirectedAsync()
        {
            var host = await PenTestHost.GetAsync(fixture);
            var anonymous = host.As(PenTestUser.Anonymous);

            var me = await anonymous.GetAsync("/api/Me");
            var model = await anonymous.GetAsync("/api/EntityAnalysisModel", ("Accept", "text/html"));

            me.Status.Should().Be(401, me.Body);
            me.Location.Should().BeNull();
            model.Status.Should().Be(401);
            model.Location.Should().BeNull();
        }

        [Fact]
        public async Task AnApiRefusalOfAPermissionIsAProblemDocumentCarryingItsStatusAsync()
        {
            var host = await PenTestHost.GetAsync(fixture);

            var forbidden = await host.As(PenTestUser.WithoutPermission).GetAsync("/api/EntityAnalysisModel");

            forbidden.Status.Should().Be(403, forbidden.Body);
            forbidden.ContentType.Should().StartWith("application/problem+json");
            forbidden.Body.Should().Contain("\"status\":403");
        }

        [Fact]
        public async Task AnApiPathNoEndpointAnswersIsChallengedBeforeItIsReportedMissingAsync()
        {
            var host = await PenTestHost.GetAsync(fixture);

            var anonymous = await host.As(PenTestUser.Anonymous).GetAsync("/api/EntityAnalysisModel/1/test.css");
            var signedIn = await host.As(PenTestUser.WithPermission).GetAsync("/api/EntityAnalysisModel/1/test.css");

            anonymous.Status.Should().Be(401, anonymous.Body);
            anonymous.Location.Should().BeNull();
            signedIn.Status.Should().Be(404, signedIn.Body);
        }
    }
}
