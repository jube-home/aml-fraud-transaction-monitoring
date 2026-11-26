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


using System.Linq;
using System.Security.Claims;
using FluentAssertions;
using Jube.App.Code;
using Xunit;

namespace Jube.Test.Service.Authentication
{
    [Trait("Category", "Unit")]
    public sealed class OAuthUserNameResolverTests
    {
        private static ClaimsPrincipal Principal(params (string Type, string Value)[] claims)
        {
            return new ClaimsPrincipal(new ClaimsIdentity(
                claims.Select(s => new Claim(s.Type, s.Value)), "test", "name", ClaimTypes.Role));
        }

        [Fact]
        public void ADisplayNameTheUserCanEditIsNeverTakenAsTheUserName()
        {
            var principal = Principal(("name", "Administrator"), (ClaimTypes.Name, "Administrator"),
                ("preferred_username", "jsmith"));

            OAuthUserNameResolver.Resolve(principal).Should().Be("jsmith");
        }

        [Fact]
        public void AProviderThatSendsOnlyADisplayNameYieldsNoUserName()
        {
            var principal = Principal(("name", "Administrator"), (ClaimTypes.Name, "Administrator"));

            principal.Identity!.Name.Should().Be("Administrator");
            OAuthUserNameResolver.Resolve(principal).Should().BeNull();
        }

        [Theory]
        [InlineData("preferred_username", "jsmith")]
        [InlineData("upn", "jsmith@example.com")]
        [InlineData("email", "j.smith@example.com")]
        [InlineData("sub", "00u1abcd")]
        public void TheStableClaimsAreTriedInOrderOfHowLikelyTheyAreToNameTheUser(string type, string value)
        {
            OAuthUserNameResolver.Resolve(Principal((type, value), ("name", "Administrator"))).Should().Be(value);
        }

        [Fact]
        public void APreferredUserNameWinsOverEveryOtherStableClaim()
        {
            var principal = Principal(("sub", "00u1abcd"), ("email", "j.smith@example.com"),
                ("preferred_username", "jsmith"));

            OAuthUserNameResolver.Resolve(principal).Should().Be("jsmith");
        }

        [Fact]
        public void ANullPrincipalYieldsNoUserName()
        {
            OAuthUserNameResolver.Resolve(null).Should().BeNull();
        }
    }
}
