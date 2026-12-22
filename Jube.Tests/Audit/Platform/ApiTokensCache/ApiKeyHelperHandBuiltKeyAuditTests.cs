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

using FluentAssertions;
using Jube.Service.ApiTokensCache;
using Jube.Test.Audit.Platform.Support;
using Xunit;

namespace Jube.Test.Audit.Platform.ApiTokensCache
{
    [Trait("Category", "Unit")]
    public sealed class ApiKeyHelperHandBuiltKeyAuditTests
    {
        private const string Secret = "ZzTestHmacSecret0123456789";

        private static string WithChecksum(string version)
        {
            var body = $"s:{version}:user";

            return $"{body}:{ApiKeyBodies.Checksum(body, Secret)}";
        }

        [Fact]
        public void AHandBuiltKeyWithVersionOneAndACorrectChecksumParses()
        {
            var key = ApiKeyBodies.Encode(WithChecksum("1"));

            ApiKeyHelper.TryParse(key, Secret, out var components).Should().BeTrue();

            components!.UserName.Should().Be("user");
        }

        [Fact]
        public void AKeyWithThreeSegmentsIsRejected()
        {
            ApiKeyHelper.TryParse(ApiKeyBodies.Encode("s:1:user"), Secret, out var components).Should().BeFalse();

            components.Should().BeNull();
        }

        [Fact]
        public void AKeyWithFiveSegmentsIsRejected()
        {
            const string body = "s:1:user:x";
            var key = ApiKeyBodies.Encode($"{body}:{ApiKeyBodies.Checksum(body, Secret)}");

            ApiKeyHelper.TryParse(key, Secret, out var components).Should().BeFalse();

            components.Should().BeNull();
        }

        [Fact]
        public void AKeyWithVersionTwoIsRejectedEvenWithAValidChecksum()
        {
            ApiKeyHelper.TryParse(ApiKeyBodies.Encode(WithChecksum("2")), Secret, out var components)
                .Should().BeFalse();

            components.Should().BeNull();
        }

        [Fact]
        public void AKeyWhoseLastChecksumCharacterIsChangedIsRejected()
        {
            var plaintext = WithChecksum("1");
            var last = plaintext[^1];
            var changed = plaintext[..^1] + (last == 'a' ? 'b' : 'a');

            ApiKeyHelper.TryParse(ApiKeyBodies.Encode(changed), Secret, out var components).Should().BeFalse();

            components.Should().BeNull();
        }
    }
}