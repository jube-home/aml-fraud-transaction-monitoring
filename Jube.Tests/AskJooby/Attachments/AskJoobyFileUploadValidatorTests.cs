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
using Jube.Dto.AskJoobyConversation;
using Jube.Resources;
using Jube.Service.Repository.CaseFile;
using Jube.Validations.AskJoobyConversation;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.AskJooby.Attachments
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyFileUploadValidatorTests
    {
        private static readonly AskJoobyFileUploadValidator validator = new(
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(AskJoobyConversationResources)));

        private static AskJoobyFileUploadRequestDto Request(string? name, byte[]? content)
        {
            return new AskJoobyFileUploadRequestDto { FileName = name, Content = content };
        }

        [Fact]
        public void ANamedFileWithContentIsValid()
        {
            validator.Validate(Request("a.txt", [1])).IsValid.Should().BeTrue();
        }

        [Theory]
        [InlineData(null, "FileNameRequired")]
        [InlineData("", "FileNameRequired")]
        public void ANameIsRequired(string? name, string code)
        {
            validator.Validate(Request(name, [1])).Errors.Should().Contain(e => e.ErrorCode == code);
        }

        [Fact]
        public void ANameOverTheColumnLengthIsRefused()
        {
            validator.Validate(Request(new string('a', 256), [1])).Errors
                .Should().ContainSingle(e => e.ErrorCode == "FileNameMaximumLength");
        }

        [Fact]
        public void MissingOrEmptyContentIsRefused()
        {
            validator.Validate(Request("a.txt", null)).Errors.Should().Contain(e => e.ErrorCode == "FileEmpty");
            validator.Validate(Request("a.txt", [])).Errors.Should().Contain(e => e.ErrorCode == "FileEmpty");
        }

        [Theory]
        [InlineData("../../etc/passwd.txt", "passwd.txt")]
        [InlineData("c:\\temp\\a.txt", "a.txt")]
        [InlineData("a\r\n<b>|.txt", "ab.txt")]
        [InlineData("a\u202Egnp.txt", "agnp.txt")]
        [InlineData("../..", "")]
        public void TheNameIsStrippedOfPathAndControlCharacters(string name, string expected)
        {
            CaseFileName.Clean(name).Should().Be(expected);
        }
    }
}
