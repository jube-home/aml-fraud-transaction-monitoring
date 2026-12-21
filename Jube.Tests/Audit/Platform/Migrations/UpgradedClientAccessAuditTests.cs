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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.Service.Invoke;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Audit.Platform.Support.UpgradedClient;
using Jube.Test.Infrastructure;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Audit.Platform.Migrations
{
    [Trait("Category", "SeedState")]
    [Collection(UpgradedClientCollection.Name)]
    public sealed class UpgradedClientAccessAuditTests(UpgradedClientFixture fixture)
    {
        private HybridAuthHandlerHost Host()
        {
            var environment = PlatformEnvironment.Create(fixture.Database.ConnectionString,
                new Dictionary<string, string>
                {
                    ["ApiHmacKey"] = fixture.ApiHmacKey, ["JWTKey"] = fixture.JwtKey
                });

            return new HybridAuthHandlerHost(environment, new TestLog(), async user =>
            {
                await using var db = fixture.Database.GetDbContext();

                return await InvokeUserStateLoader.LoadAsync(db, user, TestLog.NoOp);
            });
        }

        [Theory]
        [InlineData(UpgradedClientFixture.AdminUser)]
        [InlineData(UpgradedClientFixture.AnalystUser)]
        [InlineData(UpgradedClientFixture.AuthorUser)]
        [InlineData(UpgradedClientFixture.ServiceUser)]
        public async Task ARoleKeepsEveryPermissionItHeldAsync(string user)
        {
            await using var db = fixture.Database.GetDbContext();

            var state = await InvokeUserStateLoader.LoadAsync(db, user, TestLog.NoOp);

            state.ActiveUser.Should().BeTrue();
            state.Blocked.Should().BeFalse();
            state.Permissions.Should().Contain(fixture.PermissionsBefore[user],
                "no call a role could make on version 1 is refused on version 2");
            state.TenantRegistryIds.Should().Contain(2);
        }

        [Theory]
        [InlineData(UpgradedClientFixture.AnalystUser)]
        [InlineData(UpgradedClientFixture.AuthorUser)]
        public async Task ARoleThatIsNotAnAdministratorEquivalentIsNotWidenedAsync(string user)
        {
            await using var db = fixture.Database.GetDbContext();

            var state = await InvokeUserStateLoader.LoadAsync(db, user, TestLog.NoOp);

            state.Permissions.Order().Should().Equal(fixture.PermissionsBefore[user].Order(),
                "the upgrade grants new permissions to the administrator only, never to a client's other roles");
        }

        [Theory]
        [InlineData("zzclient.inactive")]
        [InlineData("zzclient.deleted")]
        public async Task AnInactiveOrDeletedUserHasNoAccessAsync(string user)
        {
            await using var db = fixture.Database.GetDbContext();

            var state = await InvokeUserStateLoader.LoadAsync(db, user, TestLog.NoOp);

            (state.Blocked || !state.ActiveUser).Should().BeTrue();
        }

        [Fact]
        public async Task TheServiceApiKeyOfVersionOneStillAuthenticatesAsItsUserAsync()
        {
            var hash = await fixture.Database.ScalarAsync<string>($"""
                                                                   select k."ApiKey" from "UserRegistryApiKey" k
                                                                   join "UserRegistry" u on u."Id" = k."UserRegistryId"
                                                                   where u."Name" = '{UpgradedClientFixture.ServiceUser}' and coalesce(k."Deleted", 0) = 0
                                                                   """);

            var host = Host();
            host.KnowApiKeyHash(hash!);

            var context = new DefaultHttpContext();
            context.Request.Headers["X-API-KEY"] = fixture.ServiceApiKey;

            var result = await host.AuthenticateAsync(context);

            result.Succeeded.Should().BeTrue("the key the client holds is not reissued by the upgrade");
            result.Principal!.Identity!.Name.Should().Be(UpgradedClientFixture.ServiceUser);
            result.Principal.FindFirst(ClaimTypes.AuthenticationMethod)!.Value.Should().Be("ApiHmacKey");
        }

        [Fact]
        public async Task ATokenSignedWithTheClientKeyIsAcceptedForAnActiveUserAndRefusedForAnInactiveOneAsync()
        {
            var host = Host();

            (await host.AuthenticateAsync(Bearer(UpgradedClientFixture.AnalystUser))).Succeeded
                .Should().BeTrue("a version 1 token for a live user is accepted on version 2");
            (await host.AuthenticateAsync(Bearer("zzclient.inactive"))).Succeeded
                .Should().BeFalse("an inactive user is refused, as TokenValidity intends");
        }

        private DefaultHttpContext Bearer(string user)
        {
            var context = new DefaultHttpContext();
            var now = DateTime.UtcNow;

            context.Request.Headers.Authorization = "Bearer " + Jwt.CreateToken(user, fixture.JwtKey,
                PlatformEnvironment.Issuer, PlatformEnvironment.Audience, now, now, now.AddMinutes(10));

            return context;
        }
    }
}