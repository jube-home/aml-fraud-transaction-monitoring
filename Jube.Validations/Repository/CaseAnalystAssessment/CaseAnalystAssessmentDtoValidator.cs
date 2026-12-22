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
using Jube.Dto.Repository.CaseAnalystAssessment;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.CaseAnalystAssessment
{
    public sealed class CaseAnalystAssessmentDtoValidator : AbstractValidator<CaseAnalystAssessmentDto>
    {
        public const int MaxReasonLength = 1000;

        public CaseAnalystAssessmentDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.CaseId)
                .GreaterThan(0)
                .WithMessage(_ => localiser[CaseAnalystAssessmentResources.CaseIdRequired])
                .WithErrorCode("CaseIdGreaterThan");

            RuleFor(p => p.LikelihoodId)
                .Must(likelihood => Enum.IsDefined((CaseAnalystLikelihood)likelihood))
                .WithMessage(_ => localiser[CaseAnalystAssessmentResources.LikelihoodIdInvalid])
                .WithErrorCode("LikelihoodIdInvalid");

            RuleFor(p => p.Reason)
                .NotEmpty()
                .WithMessage(_ => localiser[CaseAnalystAssessmentResources.ReasonRequired])
                .WithErrorCode("ReasonNotEmpty");

            RuleFor(p => p.Reason)
                .MaximumLength(MaxReasonLength)
                .WithMessage(_ =>
                    string.Format(localiser[CaseAnalystAssessmentResources.ReasonMaxLength], MaxReasonLength))
                .WithErrorCode("ReasonMaximumLength");
        }
    }
}