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
using Jube.Dto.Repository.CaseLink;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.CaseLink
{
    public sealed class CaseLinkRequestDtoValidator : AbstractValidator<CaseLinkRequestDto>
    {
        public const int MaxReasonLength = 500;

        public CaseLinkRequestDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.CaseId)
                .GreaterThan(0)
                .WithMessage(_ => localiser[CaseLinkResources.CaseIdRequired])
                .WithErrorCode("CaseIdGreaterThan");

            RuleFor(p => p.OtherCaseId)
                .GreaterThan(0)
                .WithMessage(_ => localiser[CaseLinkResources.OtherCaseIdRequired])
                .WithErrorCode("OtherCaseIdGreaterThan");

            RuleFor(p => p.OtherCaseId)
                .NotEqual(p => p.CaseId)
                .When(p => p.CaseId > 0)
                .WithMessage(_ => localiser[CaseLinkResources.OtherCaseIdSameCase])
                .WithErrorCode("OtherCaseIdSameCase");

            RuleFor(p => p.Reason)
                .Must(reason => string.IsNullOrWhiteSpace(reason) || reason.Trim().Length <= MaxReasonLength)
                .WithMessage(_ => string.Format(localiser[CaseLinkResources.ReasonMaxLength], MaxReasonLength))
                .WithErrorCode("ReasonMaximumLength");
        }
    }
}
