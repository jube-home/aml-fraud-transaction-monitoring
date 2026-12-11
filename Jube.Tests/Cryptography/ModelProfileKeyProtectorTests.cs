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
using FluentAssertions;
using Jube.Cryptography;
using Jube.Cryptography.Exceptions;
using Xunit;

namespace Jube.Test.Cryptography
{
    [Trait("Category", "Unit")]
    public sealed class ModelProfileKeyProtectorTests
    {
        private const string Secret = "a-server-secret-used-only-by-this-test";
        private const string ApiKey = "an-endpoint-key-of-no-value";

        [Fact]
        public void AProtectedKeyOpensAgainForTheSameProfileAndSecret()
        {
            var profile = Guid.NewGuid();

            var protectedKey = ModelProfileKeyProtector.Protect(ApiKey, Secret, profile);

            ModelProfileKeyProtector.Unprotect(protectedKey, Secret, profile).Should().Be(ApiKey);
            protectedKey.Should().NotContain(ApiKey);
        }

        [Fact]
        public void ProtectingTheSameKeyTwiceGivesDifferentText()
        {
            var profile = Guid.NewGuid();

            ModelProfileKeyProtector.Protect(ApiKey, Secret, profile)
                .Should().NotBe(ModelProfileKeyProtector.Protect(ApiKey, Secret, profile));
        }

        [Fact]
        public void AKeyDoesNotOpenForAnotherProfile()
        {
            var protectedKey = ModelProfileKeyProtector.Protect(ApiKey, Secret, Guid.NewGuid());

            var act = () => ModelProfileKeyProtector.Unprotect(protectedKey, Secret, Guid.NewGuid());

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void AKeyDoesNotOpenUnderAnotherSecret()
        {
            var profile = Guid.NewGuid();
            var protectedKey = ModelProfileKeyProtector.Protect(ApiKey, Secret, profile);

            var act = () => ModelProfileKeyProtector.Unprotect(protectedKey, "another-secret", profile);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Theory]
        [InlineData("")]
        [InlineData("not base64 at all!")]
        [InlineData("AAAA")]
        public void MalformedProtectedTextIsRefusedAsUnreadable(string text)
        {
            var act = () => ModelProfileKeyProtector.Unprotect(text, Secret, Guid.NewGuid());

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void ATamperedKeyIsRefused()
        {
            var profile = Guid.NewGuid();
            var bytes = Convert.FromBase64String(ModelProfileKeyProtector.Protect(ApiKey, Secret, profile));
            bytes[^1] ^= 1;

            var act = () => ModelProfileKeyProtector.Unprotect(Convert.ToBase64String(bytes), Secret, profile);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void ProtectingWithoutAServerSecretIsRefused(string? secret)
        {
            var act = () => ModelProfileKeyProtector.Protect(ApiKey, secret, Guid.NewGuid());

            act.Should().Throw<InvalidOperationException>();
        }

        [Fact]
        public void TheKeyStoreProtectsAndUnprotectsThroughTheSecretProvider()
        {
            var store = new ModelProfileKeyStore(() => Secret);
            var profile = Guid.NewGuid();

            store.Unprotect(store.Protect(ApiKey, profile), profile).Should().Be(ApiKey);
        }
    }
}
