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

using System.Linq;
using FluentAssertions;
using Jube.Dto.Repository.FirstResponderThreshold;
using Jube.Resources;
using Jube.Validations.Repository.FirstResponderThreshold;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Validations
{
    [Trait("Category", "Unit")]
    public sealed class FirstResponderThresholdChangeDtoValidatorTests
    {
        private static readonly IStringLocalizer strings =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(FirstResponderThresholdResources));

        private static string[] Codes(FirstResponderThresholdChangeDto change, double maximum = 100,
            bool valueEditable = true)
        {
            return
            [
                .. new FirstResponderThresholdChangeDtoValidator(strings, maximum, valueEditable).Validate(change)
                    .Errors.Select(s => s.ErrorCode)
            ];
        }

        [Theory]
        [InlineData(0)]
        [InlineData(42.5)]
        [InlineData(100)]
        public void AThresholdWithinItsLimitsIsAccepted(double value)
        {
            Codes(new FirstResponderThresholdChangeDto { OverrideValue = value, Active = true }).Should().BeEmpty();
        }

        [Theory]
        [InlineData(-0.1, "ValueBelowMinimum")]
        [InlineData(100.1, "ValueAboveMaximum")]
        [InlineData(double.NaN, "ValueNotFinite")]
        [InlineData(double.NegativeInfinity, "ValueNotFinite")]
        public void AThresholdOutsideItsLimitsIsRefusedWithOneReason(double value, string code)
        {
            Codes(new FirstResponderThresholdChangeDto { OverrideValue = value, Active = true }).Should()
                .Equal(code);
        }

        [Fact]
        public void TheMaximumIsTheOneGivenForTheUnit()
        {
            Codes(new FirstResponderThresholdChangeDto { OverrideValue = 5000, Active = true }, 1e12).Should()
                .BeEmpty();
        }

        [Fact]
        public void SwitchingACheckOffNeedsNoThreshold()
        {
            Codes(new FirstResponderThresholdChangeDto { Active = false }).Should().BeEmpty();
        }

        [Fact]
        public void AChangeThatLeavesTheDefaultIsRefused()
        {
            Codes(new FirstResponderThresholdChangeDto { Active = true }).Should().Equal("NothingToChange");
        }

        [Fact]
        public void AFixedThresholdCannotBeGivenAValue()
        {
            Codes(new FirstResponderThresholdChangeDto { OverrideValue = 2, Active = true }, valueEditable: false)
                .Should().Equal("ValueNotEditable");

            Codes(new FirstResponderThresholdChangeDto { Active = false }, valueEditable: false).Should().BeEmpty();
        }

        [Fact]
        public void ANoteLongerThanFiveHundredCharactersIsRefused()
        {
            Codes(new FirstResponderThresholdChangeDto { Active = false, ChangeNote = new string('x', 501) })
                .Should().Equal("ChangeNoteMaximumLength");

            Codes(new FirstResponderThresholdChangeDto { Active = false, ChangeNote = new string('x', 500) })
                .Should().BeEmpty();
        }
    }
}