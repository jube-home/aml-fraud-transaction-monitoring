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
using Jube.Dto.Repository.FirstResponderInstance;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.FirstResponderInstance
{
    public sealed class FirstResponderInstanceRequestDtoValidator : AbstractValidator<FirstResponderInstanceRequestDto>
    {
        public const int MinWindowMinutes = 1;
        public const int MaxWindowHours = 24;
        public const int MaxWindowAgeDays = 7;
        public const int FutureToleranceMinutes = 5;

        public FirstResponderInstanceRequestDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.WindowToDate)
                .Must((model, to) => to is not null && model.WindowFromDate is not null
                                                    && (to.Value - model.WindowFromDate.Value).TotalMinutes >=
                                                    MinWindowMinutes)
                .WithMessage(_ => localiser[FirstResponderInstanceResources.WindowToBeforeFrom])
                .WithErrorCode("WindowToDateGreaterThan");

            RuleFor(p => p.WindowToDate)
                .Must((model, to) => to is null || model.WindowFromDate is null
                                                || (to.Value - model.WindowFromDate.Value).TotalHours <= MaxWindowHours)
                .WithMessage(_ =>
                    string.Format(localiser[FirstResponderInstanceResources.WindowMaxHours], MaxWindowHours))
                .WithErrorCode("WindowMaximumHours");

            RuleFor(p => p.WindowToDate)
                .Must(to => to is null || to.Value <= DateTime.UtcNow.AddMinutes(FutureToleranceMinutes))
                .WithMessage(_ => localiser[FirstResponderInstanceResources.WindowInFuture])
                .WithErrorCode("WindowToDateNotInFuture");

            RuleFor(p => p.WindowFromDate)
                .Must(from => from is null || from.Value >= DateTime.UtcNow.AddDays(-MaxWindowAgeDays))
                .WithMessage(_ =>
                    string.Format(localiser[FirstResponderInstanceResources.WindowTooOld], MaxWindowAgeDays))
                .WithErrorCode("WindowFromDateMaximumAge");

            RuleFor(p => p.ContrastToDate)
                .Must((model, to) => to is not null && model.ContrastFromDate is not null
                                                    && (to.Value - model.ContrastFromDate.Value).TotalMinutes >=
                                                    MinWindowMinutes)
                .WithMessage(_ => localiser[FirstResponderInstanceResources.ContrastToBeforeFrom])
                .WithErrorCode("ContrastToDateGreaterThan");

            RuleFor(p => p.ContrastToDate)
                .Must((model, to) => to is null || model.ContrastFromDate is null
                                                || (to.Value - model.ContrastFromDate.Value).TotalHours <=
                                                MaxWindowHours)
                .WithMessage(_ =>
                    string.Format(localiser[FirstResponderInstanceResources.ContrastMaxHours], MaxWindowHours))
                .WithErrorCode("ContrastMaximumHours");

            RuleFor(p => p.ContrastToDate)
                .Must(to => to is null || to.Value <= DateTime.UtcNow.AddMinutes(FutureToleranceMinutes))
                .WithMessage(_ => localiser[FirstResponderInstanceResources.ContrastInFuture])
                .WithErrorCode("ContrastToDateNotInFuture");
        }
    }
}