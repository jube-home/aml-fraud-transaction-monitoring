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
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using FluentAssertions;
using Jube.App.Code;
using Jube.Data.Security;
using Jube.Test.Audit.Platform.Support;
using Xunit;

namespace Jube.Test.Audit.Platform.Code
{
    [Trait("Category", "Unit")]
    public sealed class JwtDefaultsAuditTests
    {
        private static JwtSecurityToken Read(string token)
        {
            return new JwtSecurityTokenHandler().ReadJwtToken(token);
        }

        [Fact]
        public void WithNoTimesGivenTheTokenLivesFifteenMinutesFromNowAndRecordsTheSessionStart()
        {
            var before = DateTimeOffset.UtcNow;

            var token = Read(Jwt.CreateToken("ZzTestUser", PlatformEnvironment.JwtKey, PlatformEnvironment.Issuer,
                PlatformEnvironment.Audience));

            var issued = token.Claims.Single(c => c.Type == TokenValidity.IssuedMillisecondsClaim).Value;
            DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(issued)).Should()
                .BeCloseTo(before, TimeSpan.FromSeconds(2));
            new DateTimeOffset(token.ValidTo).Should().BeCloseTo(before.AddMinutes(15), TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void AnExplicitExpiryIsHonouredAndNotReplacedByTheFifteenMinuteDefault()
        {
            var expires = DateTime.UtcNow.AddMinutes(2);

            var token = Read(Jwt.CreateToken("ZzTestUser", PlatformEnvironment.JwtKey, PlatformEnvironment.Issuer,
                PlatformEnvironment.Audience, expiresUtc: expires));

            new DateTimeOffset(token.ValidTo).Should().BeCloseTo(new DateTimeOffset(expires), TimeSpan.FromSeconds(1));
        }

        [Fact]
        public void TheIssuedMillisecondsClaimIsNamedAsMasterTokensExpect()
        {
            TokenValidity.IssuedMillisecondsClaim.Should().Be("jube_iat_ms");
        }
    }
}