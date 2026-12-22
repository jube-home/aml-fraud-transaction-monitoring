/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using FluentAssertions;
using Jube.Dto.Options;
using Jube.Dto.Repository.DefaultProvision;
using Jube.Resources;
using Jube.Validations.Repository.DefaultProvision;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Validations
{
    [Trait("Category", "Unit")]
    public sealed class DefaultProvisionAreaValidatorTests
    {
        private static readonly IStringLocalizer localiser = new ResourceManagerStringLocalizerFactory(
                Options.Create(new LocalizationOptions()), NullLoggerFactory.Instance)
            .Create(typeof(DefaultProvisionResources));

        private static readonly DefaultProvisionAreaValidator validator =
            new(localiser, [DefaultArea.Visualisation]);

        [Fact]
        public void ARegisteredAreaIsValid()
        {
            validator.Validate(new DefaultProvisionAreaRequestDto { AreaId = 1 }).IsValid.Should().BeTrue();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(-1)]
        [InlineData(int.MaxValue)]
        [InlineData(int.MinValue)]
        public void AnAreaThatIsNotRegisteredIsRefusedWithTheLocalisedMessage(int areaId)
        {
            var result = validator.Validate(new DefaultProvisionAreaRequestDto { AreaId = areaId });

            result.IsValid.Should().BeFalse();
            result.Errors.Should().ContainSingle().Which.ErrorMessage.Should()
                .Be(localiser[DefaultProvisionResources.AreaInvalid].Value);
            result.Errors[0].ErrorCode.Should().Be("AreaIdRegistered");
        }

        [Fact]
        public void AnAreaBecomesValidWhenItsDefinitionIsRegistered()
        {
            var wider = new DefaultProvisionAreaValidator(localiser, [DefaultArea.Visualisation, DefaultArea.Process]);

            wider.Validate(new DefaultProvisionAreaRequestDto { AreaId = 2 }).IsValid.Should().BeTrue();
            wider.Validate(new DefaultProvisionAreaRequestDto { AreaId = 3 }).IsValid.Should().BeFalse();
        }
    }
}