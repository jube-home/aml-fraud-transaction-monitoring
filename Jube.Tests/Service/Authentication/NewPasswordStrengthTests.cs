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
using Jube.Service.Exceptions.Authentication;
using Xunit;
using AuthEngine = Jube.Service.Authentication.Authentication;

namespace Jube.Test.Service.Authentication;

[Trait("Category", "Unit")]
public sealed class NewPasswordStrengthTests
{
    private const string Digest = "9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08";

    private static Action Check(string newPassword, bool wirePasswordHashed)
    {
        return () => new AuthEngine(null!).EnsureNewPasswordStrength(newPassword, wirePasswordHashed);
    }

    [Theory]
    [InlineData("a", false)]
    [InlineData("a", true)]
    [InlineData("password123456", true)]
    [InlineData("9f86d081", true)]
    [InlineData(Digest + "0", true)]
    [InlineData("zf86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08", true)]
    [InlineData(Digest + "\n", true)]
    [InlineData(Digest, false)]
    public void AClearWeakValue_IsRefused(string newPassword, bool wirePasswordHashed)
    {
        Check(newPassword, wirePasswordHashed).Should().Throw<PasswordStrengthException>()
            .Which.Errors.Should().NotBeEmpty();
    }

    [Theory]
    [InlineData(Digest, true)]
    [InlineData("9F86D081884C7D659A2FEAA0C55AD015A3BF4F1B2B0B822CD15D6C15B0F00A08", true)]
    [InlineData("Brand#NewPassword12", true)]
    [InlineData("Brand#NewPassword12", false)]
    public void ADigestOnTheHashedFormat_OrAStrongValue_IsAccepted(string newPassword, bool wirePasswordHashed)
    {
        Check(newPassword, wirePasswordHashed).Should().NotThrow();
    }
}
