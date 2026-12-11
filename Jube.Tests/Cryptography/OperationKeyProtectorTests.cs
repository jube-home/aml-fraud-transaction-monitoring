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
using System.Security.Cryptography;
using FluentAssertions;
using Jube.Cryptography;
using Jube.Cryptography.Exceptions;
using Xunit;

namespace Jube.Test.Cryptography
{
    [Trait("Category", "Unit")]
    public sealed class OperationKeyProtectorTests
    {
        private const string Secret = "a-server-secret-used-only-by-this-test";

        private static readonly byte[] key = RandomNumberGenerator.GetBytes(32);

        [Fact]
        public void AProtectedKeyOpensAgainForTheSameOperationAndSecret()
        {
            var operation = Guid.NewGuid();

            var protectedKey = OperationKeyProtector.Protect(key, Secret, operation);

            OperationKeyProtector.Unprotect(protectedKey, Secret, operation).Should().Equal(key);
            protectedKey.Should().NotContain(Convert.ToBase64String(key));
        }

        [Fact]
        public void AProtectedKeyMovedToAnotherOperationDoesNotOpen()
        {
            var protectedKey = OperationKeyProtector.Protect(key, Secret, Guid.NewGuid());

            var act = () => OperationKeyProtector.Unprotect(protectedKey, Secret, Guid.NewGuid());

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Fact]
        public void AnotherServerSecretDoesNotOpenTheKey()
        {
            var operation = Guid.NewGuid();
            var protectedKey = OperationKeyProtector.Protect(key, Secret, operation);

            var act = () => OperationKeyProtector.Unprotect(protectedKey, Secret + "-rotated", operation);

            act.Should().Throw<InvalidDecryptionException>();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void AnEmptyServerSecretIsRefused(string? secret)
        {
            var act = () => OperationKeyProtector.Protect(key, secret, Guid.NewGuid());

            act.Should().Throw<InvalidOperationException>();
        }

        [Fact]
        public void ProtectingOneKeyTwiceGivesDifferentText()
        {
            var operation = Guid.NewGuid();

            OperationKeyProtector.Protect(key, Secret, operation).Should()
                .NotBe(OperationKeyProtector.Protect(key, Secret, operation));
        }
    }
}
