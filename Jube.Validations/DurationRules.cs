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
using Jube.Data.Helpers;
using Jube.Validations.Models;

namespace Jube.Validations
{
    internal static class DurationRules
    {
        public static void RuleForDuration<T>(this AbstractValidator<T> validator, DurationRule<T> rule)
        {
            var interval = rule.Interval.Compile();
            var value = rule.Value.Compile();

            validator.RuleFor(rule.Interval)
                .Must(letter => IntervalDuration.Allowed(letter, rule.Letters))
                .When(dto => value(dto) is not null)
                .WithMessage(_ => rule.IntervalMessage())
                .WithErrorCode($"{rule.Name}IntervalInvalid");

            validator.RuleFor(rule.Value)
                .Cascade(CascadeMode.Stop)
                .Must((dto, amount) => amount >= rule.Minimum && amount <= IntervalLimits.Max(interval(dto)))
                .WithMessage(dto => rule.ValueMessage(rule.Minimum, IntervalLimits.Max(interval(dto))))
                .WithErrorCode($"{rule.Name}ValueOutOfRange")
                .Must((dto, _) => rule.WithinBounds(dto))
                .WithMessage(_ => rule.BoundsMessage())
                .WithErrorCode(rule.BoundsCode)
                .When(dto => value(dto) is not null && IntervalDuration.Allowed(interval(dto), rule.Letters));
        }
    }
}
