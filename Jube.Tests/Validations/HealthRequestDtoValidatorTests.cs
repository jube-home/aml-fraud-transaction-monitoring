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

using System.Collections.Generic;
using FluentAssertions;
using Jube.Dto.Query.Health;
using Jube.Resources;
using Jube.Validations.Query.Health;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Validations
{
    [Trait("Category", "Unit")]
    public sealed class HealthRequestDtoValidatorTests
    {
        private static readonly HealthRequestDtoValidator validator = new(
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(HealthResources)));

        [Theory]
        [InlineData(null)]
        [InlineData(1)]
        [InlineData(60)]
        public void AWindowFromOneToSixtyMinutesOrNoneIsAccepted(int? minutes)
        {
            validator.Validate(new HealthRequestDto { WindowMinutes = minutes }).IsValid.Should().BeTrue();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(61)]
        [InlineData(int.MaxValue)]
        public void AWindowOutsideOneToSixtyMinutesIsRefused(int minutes)
        {
            var result = validator.Validate(new HealthRequestDto { WindowMinutes = minutes });

            result.Errors.Should().ContainSingle(e => e.ErrorCode == "WindowMinutesRange")
                .Which.ErrorMessage.Should().Contain("60");
        }

        [Fact]
        public void KnownFamiliesAreAcceptedAndUnknownOrRepeatedOnesAreRefused()
        {
            validator.Validate(new HealthRequestDto { Family = [1, 7, 16] }).IsValid.Should().BeTrue();
            validator.Validate(new HealthRequestDto { Family = [] }).IsValid.Should().BeTrue();

            validator.Validate(new HealthRequestDto { Family = [0] }).Errors.Should()
                .ContainSingle(e => e.ErrorCode == "FamilyNotKnown");

            validator.Validate(new HealthRequestDto { Family = [99] }).Errors.Should()
                .ContainSingle(e => e.ErrorCode == "FamilyNotKnown");

            validator.Validate(new HealthRequestDto { Family = new List<int> { 4, 4 } }).Errors.Should()
                .ContainSingle(e => e.ErrorCode == "FamilyRepeated");
        }
    }
}
