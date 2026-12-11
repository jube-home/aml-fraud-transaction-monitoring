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
using Jube.Dto.Options;
using Jube.Dto.Repository.ArchiveKeyReindex;
using Jube.Resources;
using Jube.Validations.Repository.ArchiveKeyReindex;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Validations
{
    [Trait("Category", "Unit")]
    public sealed class ArchiveKeyReindexFieldRequestDtoValidatorTests
    {
        private static readonly ArchiveKeyReindexFieldRequestDtoValidator validator = new(
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(ArchiveKeyReindexResources)));

        [Theory]
        [InlineData(ArchiveKeySourceKind.EntryKey)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelInlineScript)]
        [InlineData(ArchiveKeySourceKind.EntityAnalysisModelTtlCounter)]
        public void AKnownKindWithAGuidIsValid(ArchiveKeySourceKind kind)
        {
            var result = validator.Validate(new ArchiveKeyReindexFieldRequestDto
            {
                SourceKindId = (int)kind, SourceGuid = Guid.NewGuid()
            });

            result.IsValid.Should().BeTrue();
        }

        [Fact]
        public void AnUnknownKindIsRefusedWithItsErrorCode()
        {
            var result = validator.Validate(new ArchiveKeyReindexFieldRequestDto
            {
                SourceKindId = 9999, SourceGuid = Guid.NewGuid()
            });

            result.Errors.Should().ContainSingle(c => c.ErrorCode == "SourceKindIdDefined");
        }

        [Fact]
        public void AnEmptyGuidIsRefusedWithItsErrorCode()
        {
            var result = validator.Validate(new ArchiveKeyReindexFieldRequestDto
            {
                SourceKindId = (int)ArchiveKeySourceKind.EntryKey, SourceGuid = Guid.Empty
            });

            result.Errors.Should().ContainSingle(c => c.ErrorCode == "SourceGuidNotEmpty");
        }
    }
}
