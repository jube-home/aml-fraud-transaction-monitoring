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
using Jube.Test.Audit.Ingestion.Support;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class SanctionRouteAuditTests(SanctionLimitFixture fixture, DatabaseFixture database)
        : IClassFixture<SanctionLimitFixture>
    {
        private const string Request = "/api/Invoke/Sanction?multiPartString=Robert&distance=1";

        [Fact]
        public async Task TheSanctionSearchIsRateLimitedPerUserAsync()
        {
            var first = await fixture.CreateIsolatedAsync();
            var second = await fixture.CreateIsolatedAsync();
            await PermissionGrant.GrantAsync(database, first, 29);
            await PermissionGrant.GrantAsync(database, second, 29);

            var statuses = new[]
            {
                (await fixture.Api.SendAsync("GET", Request, first.UserName)).Status,
                (await fixture.Api.SendAsync("GET", Request, first.UserName)).Status,
                (await fixture.Api.SendAsync("GET", Request, first.UserName)).Status
            };
            var refused = await fixture.Api.SendAsync("GET", Request, first.UserName);
            var other = await fixture.Api.SendAsync("GET", Request, second.UserName);

            statuses.Should().Equal(200, 200, 429);
            refused.BodyBytes.Should().BeEmpty();
            other.Status.Should().Be(200);
        }

        [Fact]
        public async Task ARefusedSanctionSearchIsLoggedAtWarnWithTheUserAsync()
        {
            var limited = await fixture.CreateIsolatedAsync();
            await PermissionGrant.GrantAsync(database, limited, 29);
            var log = new TestLog();
            await using var api = await ModelInvokeHost.StartAsync(fixture.Engine.Environment, log,
                fixture.Engine.Engine);

            var statuses = new[]
            {
                (await api.SendAsync("GET", Request, limited.UserName)).Status,
                (await api.SendAsync("GET", Request, limited.UserName)).Status,
                (await api.SendAsync("GET", Request, limited.UserName)).Status
            };

            statuses.Should().Equal(200, 200, 429);
            log.Entries.Should().ContainSingle(e =>
                e.Level == "WARN" && e.Message == $"Sanction Fetch: rate limited user={limited.UserName}");
        }
    }
}
