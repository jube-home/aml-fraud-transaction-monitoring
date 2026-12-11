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
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FluentAssertions;
using Jube.App.Code;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Audit.Platform.Code
{
    [Trait("Category", "Unit")]
    public sealed class SessionExpiryAuditTests
    {
        private static readonly DateTime published = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        private static DefaultHttpContext WithExp(long seconds)
        {
            var context = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(JwtRegisteredClaimNames.Exp, seconds.ToString(CultureInfo.InvariantCulture))]))
            };

            return context;
        }

        [Fact]
        public void PublishWritesTheRoundTripHeaderInUtc()
        {
            var context = new DefaultHttpContext();

            SessionExpiry.Publish(context, published.AddTicks(1234567 - 0));

            context.Response.Headers[SessionExpiry.HeaderName].ToString().Should()
                .Be(published.AddTicks(1234567).ToString("O", CultureInfo.InvariantCulture)).And.EndWith("Z");
        }

        [Fact]
        public void ResolveReadsTheExpClaimWhenNothingWasPublished()
        {
            SessionExpiry.Resolve(WithExp(1767323045)).Should().Be(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc));
        }

        [Fact]
        public void RevokeClearsThePublishedValueAndTheHeader()
        {
            var context = new DefaultHttpContext();
            SessionExpiry.Publish(context, published);

            SessionExpiry.Revoke(context);

            SessionExpiry.Resolve(context).Should().BeNull();
            context.Response.Headers.ContainsKey(SessionExpiry.HeaderName).Should().BeFalse();
        }

        [Fact]
        public void ThePublishedValueWinsOverTheExpClaim()
        {
            var context = WithExp(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds());
            SessionExpiry.Publish(context, published);

            SessionExpiry.Resolve(context).Should().Be(published);
        }

        [Fact]
        public void AContextWithNeitherResolvesToNull()
        {
            SessionExpiry.Resolve(new DefaultHttpContext()).Should().BeNull();
        }
    }
}
