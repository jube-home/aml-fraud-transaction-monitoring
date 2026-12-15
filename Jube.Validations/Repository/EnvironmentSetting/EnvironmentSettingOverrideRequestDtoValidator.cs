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

using FluentValidation;
using Jube.Dto.Repository.EnvironmentSetting;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.EnvironmentSetting
{
    public sealed class
        EnvironmentSettingOverrideRequestDtoValidator : AbstractValidator<EnvironmentSettingOverrideRequestDto>
    {
        public const int MaxInstanceLength = 255;
        public const int MaxOverrideLength = 4000;

        public EnvironmentSettingOverrideRequestDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.Instance)
                .NotEmpty()
                .WithMessage(_ => localiser[EnvironmentSettingResources.InstanceRequired])
                .WithErrorCode("InstanceRequired");

            RuleFor(p => p.Instance)
                .MaximumLength(MaxInstanceLength)
                .WithMessage(_ => string.Format(localiser[EnvironmentSettingResources.InstanceTooLong],
                    MaxInstanceLength))
                .WithErrorCode("InstanceMaximumLength");

            RuleFor(p => p.Key)
                .NotEmpty()
                .WithMessage(_ => localiser[EnvironmentSettingResources.KeyRequired])
                .WithErrorCode("KeyRequired");

            RuleFor(p => p.Key)
                .Must(key => string.IsNullOrEmpty(key) || DynamicEnvironment.DynamicEnvironment.IsRegistered(key))
                .WithMessage(_ => localiser[EnvironmentSettingResources.KeyNotRegistered])
                .WithErrorCode("KeyRegistered");

            RuleFor(p => p.OverrideValue)
                .MaximumLength(MaxOverrideLength)
                .WithMessage(_ => string.Format(localiser[EnvironmentSettingResources.OverrideTooLong],
                    MaxOverrideLength))
                .WithErrorCode("OverrideMaximumLength");
        }
    }
}