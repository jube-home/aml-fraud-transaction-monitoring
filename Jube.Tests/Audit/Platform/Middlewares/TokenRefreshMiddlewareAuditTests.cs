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
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.App.Middlewares;
using Jube.Test.Audit.Platform.Support;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Audit.Platform.Middlewares
{
    [Trait("Category", "Unit")]
    public sealed class TokenRefreshMiddlewareAuditTests
    {
        private static string Token(DateTime sessionStart)
        {
            return Jwt.CreateToken("ZzTestUser", PlatformEnvironment.JwtKey, PlatformEnvironment.Issuer,
                PlatformEnvironment.Audience, DateTime.UtcNow, sessionStart);
        }

        private static DefaultHttpContext Authenticated(string path, string? method, string? cookie,
            DateTime? sessionStart = null)
        {
            var context = new DefaultHttpContext { Request = { Path = path } };

            if (cookie != null)
            {
                context.Request.Headers.Cookie = "authentication-jwt=" + cookie;
            }

            var claims = new List<Claim> { new(ClaimTypes.Name, "ZzTestUser") };

            if (method != null)
            {
                claims.Add(new Claim(ClaimTypes.AuthenticationMethod, method));
            }

            if (sessionStart.HasValue)
            {
                claims.Add(new Claim("jube_iat_ms",
                    new DateTimeOffset(sessionStart.Value).ToUnixTimeMilliseconds().ToString()));
            }

            context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Hybrid"));

            return context;
        }

        private static async Task<bool> RunAsync(HttpContext context)
        {
            var called = false;

            var middleware = new TokenRefreshMiddleware(_ =>
            {
                called = true;

                return Task.CompletedTask;
            }, PlatformEnvironment.Create());

            await middleware.InvokeAsync(context);

            return called;
        }

        [Fact]
        public async Task LogoutPathsAnonymousRequestsApiKeySessionsAndBearerOnlyRequestsAreNeverRefreshedAsync()
        {
            var token = Token(DateTime.UtcNow);

            var contexts = new[]
            {
                Authenticated("/Account/Logout", null, token),
                Authenticated("/api/Authentication/Logout", null, token),
                new DefaultHttpContext(),
                Authenticated("/api/Me", "ApiHmacKey", token),
                Authenticated("/api/Me", null, null)
            };

            foreach (var context in contexts)
            {
                (await RunAsync(context)).Should().BeTrue();
                context.Response.Headers.ContainsKey("Set-Cookie").Should().BeFalse();
            }
        }

        [Fact]
        public async Task ACookieSessionIsRefreshedKeepingTheOriginalSessionStartAndAFifteenMinuteExpiryAsync()
        {
            var sessionStart = DateTime.UtcNow.AddHours(-1);
            var context = Authenticated("/api/Me", null, Token(sessionStart), sessionStart);
            var before = DateTime.UtcNow;

            (await RunAsync(context)).Should().BeTrue();

            var setCookie = context.Response.Headers.SetCookie.ToString();
            setCookie.Should().StartWith("authentication-jwt=");

            var token = new JwtSecurityTokenHandler().ReadJwtToken(
                setCookie.Split(';')[0]["authentication-jwt=".Length..]);

            token.Claims.First(c => c.Type == "jube_iat_ms").Value.Should()
                .Be(new DateTimeOffset(sessionStart).ToUnixTimeMilliseconds().ToString());
            token.ValidTo.Should().BeAfter(before.AddMinutes(14)).And.BeBefore(before.AddMinutes(16));

            DateTime.Parse(context.Response.Headers["X-Session-Expiry"].ToString(),
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.RoundtripKind).Should().BeCloseTo(token.ValidTo,
                TimeSpan.FromSeconds(2));
        }

        [Fact]
        public async Task ASessionPastItsAbsoluteLifetimeIsNotRefreshedAsync()
        {
            var sessionStart = DateTime.UtcNow.AddHours(-13);
            var context = Authenticated("/api/Me", null, Token(sessionStart), sessionStart);

            (await RunAsync(context)).Should().BeTrue();

            context.Response.Headers.ContainsKey("Set-Cookie").Should().BeFalse();
        }

        [Fact]
        public async Task TheRefreshedExpiryIsCappedAtTheSessionStartPlusTheAbsoluteLifetimeAsync()
        {
            var sessionStart = DateTime.UtcNow.AddMinutes(-720).AddMinutes(5);
            var context = Authenticated("/api/Me", null, Token(sessionStart), sessionStart);

            await RunAsync(context);

            var setCookie = context.Response.Headers.SetCookie.ToString();
            var token = new JwtSecurityTokenHandler().ReadJwtToken(
                setCookie.Split(';')[0]["authentication-jwt=".Length..]);

            token.ValidTo.Should().BeCloseTo(sessionStart.AddMinutes(720), TimeSpan.FromSeconds(2));
        }
    }
}