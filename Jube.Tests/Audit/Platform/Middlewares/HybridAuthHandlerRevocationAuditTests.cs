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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.Data.Security;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Audit.Platform.Middlewares
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class HybridAuthHandlerRevocationAuditTests(DatabaseFixture fixture)
    {
        private static DefaultHttpContext Bearer(string name)
        {
            var now = DateTime.UtcNow;
            var context = new DefaultHttpContext();

            context.Request.Headers.Authorization = "Bearer " + Jwt.CreateToken(name, PlatformEnvironment.JwtKey,
                PlatformEnvironment.Issuer, PlatformEnvironment.Audience, now.AddSeconds(-30), now.AddSeconds(-30),
                now.AddMinutes(15));

            return context;
        }

        private HybridAuthHandlerHost Host()
        {
            return new HybridAuthHandlerHost(PlatformEnvironment.Create(fixture.ConnectionString), new TestLog());
        }

        [Fact]
        public async Task RevokingAUsersTokensFailsTheirOlderTokenAndLeavesAnotherUsersTokenValidAsync()
        {
            var revoked = $"ZzTestRevoked{Guid.NewGuid():N}";
            var untouched = $"ZzTestUntouched{Guid.NewGuid():N}";
            await AuditUsers.InsertAsync(fixture, revoked);
            await AuditUsers.InsertAsync(fixture, untouched);
            var host = Host();

            (await host.AuthenticateAsync(Bearer(revoked))).Succeeded.Should().BeTrue();

            await using (var db = fixture.GetDbContext())
            {
                await TokenValidity.RevokeUserBeforeAsync(db, revoked, DateTimeOffset.UtcNow.AddSeconds(1));
            }

            var result = await host.AuthenticateAsync(Bearer(revoked));

            result.Succeeded.Should().BeFalse();
            result.Failure!.Message.Should().Be("Token has been revoked.");
            (await host.AuthenticateAsync(Bearer(untouched))).Succeeded.Should().BeTrue();
        }

        [Fact]
        public async Task ALockedOrInactiveOrDeletedUserFailsEvenWithAValidTokenAsync()
        {
            var host = Host();

            foreach (var (stem, active, locked, deleted) in new (string, byte, byte, byte)[]
                         { ("Locked", 1, 1, 0), ("Inactive", 0, 0, 0), ("Deleted", 1, 0, 1) })
            {
                var name = $"ZzTest{stem}{Guid.NewGuid():N}";
                await AuditUsers.InsertAsync(fixture, name, active, locked, deleted);

                var result = await host.AuthenticateAsync(Bearer(name));

                result.Succeeded.Should().BeFalse(stem);
                result.Failure!.Message.Should().Be("Token has been revoked.", stem);
            }
        }
    }
}
