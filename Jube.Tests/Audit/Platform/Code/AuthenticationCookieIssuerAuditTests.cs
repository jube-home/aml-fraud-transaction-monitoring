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
using FluentAssertions;
using Jube.App.Code;
using Jube.Test.Infrastructure;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Audit.Platform.Code
{
    [Trait("Category", "Unit")]
    public sealed class AuthenticationCookieIssuerAuditTests
    {
        private static string Issue(string sessionCookie, string secure, string strict)
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["SessionCookie"] = sessionCookie, ["SecureHttpCookie"] = secure, ["StrictCookie"] = strict
            });

            var context = new DefaultHttpContext();

            AuthenticationCookieIssuer.AppendCookies(context.Response, environment, "token-value",
                DateTime.UtcNow.AddMinutes(15));

            return context.Response.Headers.SetCookie.ToString().ToLowerInvariant();
        }

        [Fact]
        public void TheDefaultSettingsIssueAnHttpOnlyLaxSessionCookieWithNoSecureFlag()
        {
            var cookie = Issue("True", "False", "True");

            cookie.Should().StartWith("authentication-jwt=token-value");
            cookie.Should().Contain("httponly").And.Contain("path=/").And.Contain("samesite=lax");
            cookie.Should().NotContain("secure;").And.NotMatchRegex("secure$").And.NotContain("expires");
        }

        [Fact]
        public void SecureHttpCookieAddsTheSecureFlagAndStrictSameSite()
        {
            var cookie = Issue("True", "True", "True");

            cookie.Should().Contain("secure").And.Contain("samesite=strict").And.Contain("httponly");
        }

        [Fact]
        public void StrictCookieSetToFalseDowngradesASecureCookieToLax()
        {
            var cookie = Issue("True", "True", "False");

            cookie.Should().Contain("secure").And.Contain("samesite=lax");
        }

        [Fact]
        public void ASessionCookieCarriesNoExpiryAndAPersistentCookieDoes()
        {
            Issue("True", "False", "True").Should().NotContain("expires");
            Issue("False", "False", "True").Should().Contain("expires=");
        }

        [Fact]
        public void IssuingTheCookiePublishesTheSessionExpiryHeaderInRoundTripFormat()
        {
            var environment = TestDynamicEnvironment.Create();
            var context = new DefaultHttpContext();
            var expiration = new DateTime(2026, 1, 1, 0, 15, 0, DateTimeKind.Utc);

            AuthenticationCookieIssuer.AppendCookies(context.Response, environment, "t", expiration);

            context.Response.Headers["X-Session-Expiry"].ToString().Should().Be("2026-01-01T00:15:00.0000000Z");
        }

        [Fact]
        public void DeletingTheCookieExpiresItInThePastWithTheSameAttributesAndRemovesTheExpiryHeader()
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["SecureHttpCookie"] = "True", ["StrictCookie"] = "True"
            });

            var context = new DefaultHttpContext();
            context.Response.Headers["X-Session-Expiry"] = "x";

            AuthenticationCookieIssuer.DeleteCookies(context.Response, environment);

            var cookie = context.Response.Headers.SetCookie.ToString().ToLowerInvariant();

            cookie.Should().StartWith("authentication-jwt=;");
            cookie.Should().Contain("expires=thu, 01 jan 1970").And.Contain("path=/").And.Contain("httponly")
                .And.Contain("samesite=strict").And.Contain("secure");
            context.Response.Headers.ContainsKey("X-Session-Expiry").Should().BeFalse();
        }
    }
}
