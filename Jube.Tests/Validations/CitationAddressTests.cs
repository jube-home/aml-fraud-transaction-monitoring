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
using Jube.Validations.Repository.CaseResearch;
using Xunit;

namespace Jube.Test.Validations
{
    [Trait("Category", "Unit")]
    public sealed class CitationAddressTests
    {
        [Theory]
        [InlineData("http://example.org")]
        [InlineData("https://example.org/path?query=1#fragment")]
        [InlineData("HTTPS://EXAMPLE.ORG:8443/a/b")]
        [InlineData("https://192.0.2.10/report")]
        public void AnAbsoluteWebAddressWithAHostIsAccepted(string value)
        {
            CitationAddress.IsWeb(value).Should().BeTrue();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void ANullEmptyOrBlankAddressIsRefused(string? value)
        {
            CitationAddress.IsWeb(value).Should().BeFalse();
        }

        [Theory]
        [InlineData("javascript:alert(1)")]
        [InlineData("data:text/html,<b>x</b>")]
        [InlineData("file:///etc/passwd")]
        [InlineData("ftp://example.org/file")]
        [InlineData("mailto:someone@example.org")]
        public void AnySchemeOtherThanHttpOrHttpsIsRefused(string value)
        {
            CitationAddress.IsWeb(value).Should().BeFalse();
        }

        [Theory]
        [InlineData("example.org")]
        [InlineData("/relative/path")]
        [InlineData("//example.org/path")]
        public void AnAddressThatIsNotAbsoluteIsRefused(string value)
        {
            CitationAddress.IsWeb(value).Should().BeFalse();
        }

        [Theory]
        [InlineData("https://user@example.org")]
        [InlineData("https://user:secret@example.org")]
        public void AnAddressCarryingCredentialsIsRefused(string value)
        {
            CitationAddress.IsWeb(value).Should().BeFalse();
        }

        [Theory]
        [InlineData("https://example.org/a b")]
        [InlineData("https://example.org/a\tb")]
        [InlineData("https://example.org/a\nb")]
        [InlineData("https://example.org/<script>")]
        [InlineData("https://example.org/\"quoted\"")]
        [InlineData("https://example.org/'quoted'")]
        [InlineData("https://example.org/`tick`")]
        [InlineData("https://example.org\\evil.example")]
        public void AnAddressWithWhitespaceControlOrMarkupCharactersIsRefused(string value)
        {
            CitationAddress.IsWeb(value).Should().BeFalse();
        }

        [Fact]
        public void AnAddressOfExactlyTheMaximumLengthIsAcceptedAndOneCharacterMoreIsRefused()
        {
            const string prefix = "https://example.org/";
            var atLimit = prefix + new string('a', CitationAddress.MaxLength - prefix.Length);

            atLimit.Length.Should().Be(CitationAddress.MaxLength);
            CitationAddress.IsWeb(atLimit).Should().BeTrue();
            CitationAddress.IsWeb(atLimit + "a").Should().BeFalse();
        }

        [Fact]
        public void TheLimitsAreTheDocumentedOnes()
        {
            CitationAddress.MaxLength.Should().Be(2000);
            CitationAddress.MaxTitleLength.Should().Be(300);
            CitationAddress.MaxPerResearch.Should().Be(50);
        }
    }
}
