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
using Jube.Dto.Query.CaseSupervision;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Query.CaseSupervision
{
    public sealed class CaseLegalHoldDtoValidator : AbstractValidator<CaseSupervisionLegalHoldDto>
    {
        public const int MaxReasonLength = 500;

        public CaseLegalHoldDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.CaseId)
                .GreaterThan(0)
                .WithMessage(_ => localiser[CaseSupervisionResources.CaseIdInvalid])
                .WithErrorCode("CaseIdInvalid");

            RuleFor(p => p.Reason)
                .NotEmpty()
                .When(p => p.Hold)
                .WithMessage(_ => localiser[CaseSupervisionResources.LegalHoldReasonRequired])
                .WithErrorCode("ReasonNotEmpty");

            RuleFor(p => p.Reason)
                .MaximumLength(MaxReasonLength)
                .WithMessage(_ => localiser[CaseSupervisionResources.ReasonMaxLength])
                .WithErrorCode("ReasonMaximumLength");
        }
    }
}