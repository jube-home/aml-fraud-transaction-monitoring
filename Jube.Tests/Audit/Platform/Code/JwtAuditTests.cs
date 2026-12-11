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
using System.Security.Claims;
using FluentAssertions;
using Jube.App.Code;
using Xunit;

namespace Jube.Test.Audit.Platform.Code
{
    [Trait("Category", "Unit")]
    public sealed class JwtAuditTests
    {
        private const string Key = "ZzTestKey-0123456789-0123456789-01";

        [Fact]
        public void ATokenCarriesTheUserSessionStartIssuerAudienceAndAFifteenMinuteExpiry()
        {
            var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var sessionStart = new DateTime(2025, 12, 31, 23, 0, 0, DateTimeKind.Utc);

            var token = Jwt.CreateToken("ZzTestUser", Key, "issuer", "audience", now, sessionStart);

            var read = new JwtSecurityTokenHandler().ReadJwtToken(token);

            read.Header.Alg.Should().Be("HS256");
            read.Claims.First(c => c.Type == ClaimTypes.Name).Value.Should().Be("ZzTestUser");
            read.Claims.First(c => c.Type == "jube_iat_ms").Value.Should().Be("1767222000000");
            read.Claims.First(c => c.Type == "exp").Value.Should()
                .Be(new DateTimeOffset(now.AddMinutes(15)).ToUnixTimeSeconds().ToString());
            read.Issuer.Should().Be("issuer");
            read.Audiences.Should().ContainSingle().Which.Should().Be("audience");
        }

        [Fact]
        public void AnExplicitExpiryReplacesTheFifteenMinuteDefault()
        {
            var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            var token = Jwt.CreateToken("ZzTestUser", Key, "issuer", "audience", now, now, now.AddMinutes(3));

            new JwtSecurityTokenHandler().ReadJwtToken(token).ValidTo.Should().Be(now.AddMinutes(3));
        }

        [Fact]
        public void TheSessionStartDefaultsToTheIssueTimeWhenNoneIsGiven()
        {
            var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            var token = Jwt.CreateToken("ZzTestUser", Key, "issuer", "audience", now);

            new JwtSecurityTokenHandler().ReadJwtToken(token).Claims.First(c => c.Type == "jube_iat_ms").Value
                .Should().Be(new DateTimeOffset(now).ToUnixTimeMilliseconds().ToString());
        }
    }
}
