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

using System.Globalization;
using FluentValidation;
using Jube.Dto.Repository.FirstResponderThreshold;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.FirstResponderThreshold
{
    public sealed class FirstResponderThresholdChangeDtoValidator : AbstractValidator<FirstResponderThresholdChangeDto>
    {
        public const double Minimum = 0;
        public const double PercentMaximum = 100;
        public const double Maximum = 1e12;
        public const int MaximumNoteCharacters = 500;

        public FirstResponderThresholdChangeDtoValidator(IStringLocalizer localiser, double maximum, bool valueEditable)
        {
            RuleFor(p => p.OverrideValue)
                .Must(value => value is null || double.IsFinite(value.Value))
                .WithMessage(_ => localiser[FirstResponderThresholdResources.ValueNotFinite])
                .WithErrorCode("ValueNotFinite");

            RuleFor(p => p.OverrideValue)
                .Must(value => value is null || !double.IsFinite(value.Value) || value.Value >= Minimum)
                .WithMessage(_ => string.Format(CultureInfo.CurrentCulture,
                    localiser[FirstResponderThresholdResources.ValueBelowMinimum], Minimum))
                .WithErrorCode("ValueBelowMinimum");

            RuleFor(p => p.OverrideValue)
                .Must(value => value is null || !double.IsFinite(value.Value) || value.Value <= maximum)
                .WithMessage(_ => string.Format(CultureInfo.CurrentCulture,
                    localiser[FirstResponderThresholdResources.ValueAboveMaximum], maximum))
                .WithErrorCode("ValueAboveMaximum");

            RuleFor(p => p.OverrideValue)
                .Must(value => valueEditable || value is null)
                .WithMessage(_ => localiser[FirstResponderThresholdResources.ValueNotEditable])
                .WithErrorCode("ValueNotEditable");

            RuleFor(p => p.OverrideValue)
                .Must((model, value) => value is not null || !model.Active)
                .WithMessage(_ => localiser[FirstResponderThresholdResources.NothingToChange])
                .WithErrorCode("NothingToChange");

            RuleFor(p => p.ChangeNote)
                .Must(note => note is null || note.Trim().Length <= MaximumNoteCharacters)
                .WithMessage(_ => string.Format(CultureInfo.CurrentCulture,
                    localiser[FirstResponderThresholdResources.ChangeNoteMaxLength],
                    MaximumNoteCharacters))
                .WithErrorCode("ChangeNoteMaximumLength");
        }
    }
}