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
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using Jube.Service.ApiTokensCache;
using Xunit;

namespace Jube.Test.Audit.Platform.ApiTokensCache
{
    [Trait("Category", "Unit")]
    public sealed class ApiKeyHelperAuditTests
    {
        private const string Secret = "ZzTestHmacSecret0123456789";
        private const string User = "ZzTestApiUser";

        [Fact]
        public void AGeneratedKeyParsesBackToTheSameUserKeyAndHash()
        {
            var issued = ApiKeyHelper.Generate(User, Secret);

            var parsed = ApiKeyHelper.TryParse(issued.ApiKey, Secret, out var components);

            parsed.Should().BeTrue();
            components.Should().NotBeNull();
            components!.UserName.Should().Be(User);
            components.ApiKey.Should().Be(issued.ApiKey);
            components.ApiKeyHash.Should().Be(issued.ApiKeyHash);
        }

        [Fact]
        public void AGeneratedKeyCarriesALowerCaseSha256HashDisplayPrefixAndBase62Alphabet()
        {
            var issued = ApiKeyHelper.Generate(User, Secret);

            var expectedHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(issued.ApiKey)))
                .ToLowerInvariant();

            issued.ApiKeyHash.Should().HaveLength(64).And.Be(expectedHash);
            issued.ApiKeyDisplay.Should().Be(issued.ApiKey[..8]);
            issued.ApiKey.All(char.IsAsciiLetterOrDigit).Should().BeTrue();
        }

        [Theory]
        [InlineData("a:b")]
        [InlineData("50%")]
        [InlineData("a%3Ab")]
        [InlineData("%25:")]
        public void UserNamesWithEscapedCharactersSurviveTheRoundTripExactly(string userName)
        {
            var issued = ApiKeyHelper.Generate(userName, Secret);

            ApiKeyHelper.TryParse(issued.ApiKey, Secret, out var components).Should().BeTrue();

            components!.UserName.Should().Be(userName);
        }

        [Fact]
        public void AKeyParsedWithADifferentSecretIsRejectedWithNoComponents()
        {
            var issued = ApiKeyHelper.Generate(User, Secret);

            var parsed = ApiKeyHelper.TryParse(issued.ApiKey, "ZzTestHmacSecret0123456780", out var components);

            parsed.Should().BeFalse();
            components.Should().BeNull();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("abc-def")]
        [InlineData("abc def")]
        [InlineData("key!")]
        public void MalformedKeysAreRejectedWithoutThrowing(string? rawKey)
        {
            var parsed = ApiKeyHelper.TryParse(rawKey!, Secret, out var components);

            parsed.Should().BeFalse();
            components.Should().BeNull();
        }
    }
}