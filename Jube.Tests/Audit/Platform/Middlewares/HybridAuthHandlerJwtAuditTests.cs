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
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Audit.Platform.Middlewares
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class HybridAuthHandlerJwtAuditTests(DatabaseFixture fixture)
    {
        private HybridAuthHandlerHost Host()
        {
            return new HybridAuthHandlerHost(PlatformEnvironment.Create(fixture.ConnectionString), new TestLog());
        }

        private static DefaultHttpContext Bearer(string token)
        {
            var context = new DefaultHttpContext();
            context.Request.Headers.Authorization = "Bearer " + token;

            return context;
        }

        private static string Token(DateTime now, DateTime expires, string? key = null, string? issuer = null,
            string? audience = null)
        {
            return Jwt.CreateToken("ZzTestAuditNobody", key ?? PlatformEnvironment.JwtKey,
                issuer ?? PlatformEnvironment.Issuer, audience ?? PlatformEnvironment.Audience, now, now, expires);
        }

        [Fact]
        public async Task ATokenExpiredFiveMinutesAgoFailsAsExpiredAsync()
        {
            var now = DateTime.UtcNow.AddMinutes(-20);

            var result = await Host().AuthenticateAsync(Bearer(Token(now, DateTime.UtcNow.AddMinutes(-5))));

            result.Failure!.Message.Should().Be("Token has expired.");
        }

        [Fact]
        public async Task ATokenExpiredTenSecondsAgoStillAuthenticatesWithinTheThirtySecondClockSkewAsync()
        {
            var now = DateTime.UtcNow.AddMinutes(-20);

            var result = await Host().AuthenticateAsync(Bearer(Token(now, DateTime.UtcNow.AddSeconds(-10))));

            result.Succeeded.Should().BeTrue();
            result.Principal!.Identity!.Name.Should().Be("ZzTestAuditNobody");
        }

        [Fact]
        public async Task ATokenSignedWithAnotherKeyFailsAsInvalidAsync()
        {
            var now = DateTime.UtcNow;

            var result = await Host().AuthenticateAsync(Bearer(Token(now, now.AddMinutes(15),
                "ZzTestOtherKey-0123456789-0123456789-0")));

            result.Failure!.Message.Should().Be("Invalid token.");
        }

        [Fact]
        public async Task ATokenWithAWrongIssuerFailsAsInvalidWithNoPrincipalAsync()
        {
            var now = DateTime.UtcNow;

            var result = await Host().AuthenticateAsync(Bearer(Token(now, now.AddMinutes(15), issuer: "other")));

            result.Failure!.Message.Should().Be("Invalid token.");
            result.Principal.Should().BeNull();
        }

        [Fact]
        public async Task ATokenWithAWrongAudienceFailsAsInvalidWithNoPrincipalAsync()
        {
            var now = DateTime.UtcNow;

            var result = await Host().AuthenticateAsync(Bearer(Token(now, now.AddMinutes(15), audience: "other")));

            result.Failure!.Message.Should().Be("Invalid token.");
            result.Principal.Should().BeNull();
        }

        [Fact]
        public async Task AnUnsignedTokenWithAlgorithmNoneFailsAsInvalidAsync()
        {
            var token = UnsignedJwt.Create("ZzTestAuditNobody", PlatformEnvironment.Issuer,
                PlatformEnvironment.Audience, DateTime.UtcNow.AddMinutes(15));

            var result = await Host().AuthenticateAsync(Bearer(token));

            result.Failure!.Message.Should().Be("Invalid token.");
            result.Principal.Should().BeNull();
        }

        [Fact]
        public async Task ASessionSurvivesARestartBecauseNothingIsHeldInMemoryAsync()
        {
            var now = DateTime.UtcNow;
            var token = Jwt.CreateToken("ZzTestAuditNobody", PlatformEnvironment.JwtKey, PlatformEnvironment.Issuer,
                PlatformEnvironment.Audience, now, now.AddMinutes(-30), now.AddMinutes(15));

            var first = await Host().AuthenticateAsync(Bearer(token));
            var second = await Host().AuthenticateAsync(Bearer(token));

            second.Succeeded.Should().BeTrue();
            second.Principal!.Identity!.Name.Should().Be(first.Principal!.Identity!.Name);
            second.Principal.FindFirst("jube_iat_ms")!.Value.Should()
                .Be(first.Principal.FindFirst("jube_iat_ms")!.Value);
        }

        [Fact]
        public async Task AHandlerWithAKeyDifferingInTheLastCharacterRejectsTheSameTokenAsync()
        {
            var now = DateTime.UtcNow;
            var token = Token(now, now.AddMinutes(15));

            var other = new HybridAuthHandlerHost(PlatformEnvironment.Create(fixture.ConnectionString,
                new System.Collections.Generic.Dictionary<string, string>
                    { ["JWTKey"] = PlatformEnvironment.JwtKey[..^1] + "2" }), new TestLog());

            var result = await other.AuthenticateAsync(Bearer(token));

            result.Failure!.Message.Should().Be("Invalid token.");
        }

        [Fact]
        public async Task ATokenOlderThanTheAbsoluteSessionLifetimeFailsAsExpiredSessionAsync()
        {
            var now = DateTime.UtcNow;
            var token = Jwt.CreateToken("ZzTestAuditNobody", PlatformEnvironment.JwtKey, PlatformEnvironment.Issuer,
                PlatformEnvironment.Audience, now, now.AddHours(-13), now.AddMinutes(15));

            var result = await Host().AuthenticateAsync(Bearer(token));

            result.Failure!.Message.Should().Be("Session has expired.");
        }
    }
}