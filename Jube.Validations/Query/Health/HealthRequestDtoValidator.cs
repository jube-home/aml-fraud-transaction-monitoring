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
using Jube.Dto.Options;
using Jube.Dto.Query.Health;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Query.Health
{
    public sealed class HealthRequestDtoValidator : AbstractValidator<HealthRequestDto>
    {
        public const int MinimumWindowMinutes = 1;
        public const int MaximumWindowMinutes = 60;

        public HealthRequestDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.WindowMinutes)
                .Must(minutes => minutes is null or >= MinimumWindowMinutes and <= MaximumWindowMinutes)
                .WithMessage(_ => string.Format(localiser[HealthResources.WindowMinutesOutOfRange],
                    MinimumWindowMinutes, MaximumWindowMinutes))
                .WithErrorCode("WindowMinutesRange");

            RuleFor(p => p.Family)
                .Must(families => families is null || families.All(Known))
                .WithMessage(_ => localiser[HealthResources.FamilyNotKnown])
                .WithErrorCode("FamilyNotKnown");

            RuleFor(p => p.Family)
                .Must(families => families is null || families.Distinct().Count() == families.Count)
                .WithMessage(_ => localiser[HealthResources.FamilyRepeated])
                .WithErrorCode("FamilyRepeated");
        }

        private static bool Known(int family)
        {
            return Enum.IsDefined(typeof(FirstResponderFamily), family);
        }
    }
}
