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
using Jube.Cryptography;
using Jube.Cryptography.Exceptions;
using Xunit;

namespace Jube.Test.Audit.Platform.Preservation
{
    [Trait("Category", "Unit")]
    public sealed class JempPasswordBoundaryAuditTests
    {
        [Theory]
        [InlineData(null, false)]
        [InlineData("", false)]
        [InlineData("12345678901", false)]
        [InlineData("123456789012", true)]
        [InlineData("            ", true)]
        public void ThePasswordMustBeAtLeastTwelveCharactersOfAnyKind(string? candidate, bool acceptable)
        {
            JempAesEncryption.IsAcceptablePassword(candidate).Should().Be(acceptable);
        }

        [Fact]
        public void EncryptingWithAShortPasswordThrowsInvalidPassword()
        {
            var act = () => new JempAesEncryption("short").Encrypt([1, 2, 3]);

            act.Should().Throw<InvalidPasswordException>();
        }
    }
}
