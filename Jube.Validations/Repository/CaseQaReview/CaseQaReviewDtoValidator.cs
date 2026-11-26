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
using Jube.Dto.Repository.CaseQaReview;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.CaseQaReview
{
    public sealed class CaseQaReviewDtoValidator : AbstractValidator<CaseQaReviewDto>
    {
        public const int MaxCommentLength = 1000;

        public CaseQaReviewDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.CaseId)
                .GreaterThan(0)
                .WithMessage(_ => localiser[CaseQaReviewResources.CaseIdRequired])
                .WithErrorCode("CaseIdGreaterThan");

            RuleFor(p => p.AnalystVerdictId)
                .Must(verdict => Enum.IsDefined((CaseQaVerdict)verdict))
                .WithMessage(_ => localiser[CaseQaReviewResources.AnalystVerdictIdInvalid])
                .WithErrorCode("AnalystVerdictIdInvalid");

            RuleFor(p => p.AgentVerdictId)
                .Must(verdict => verdict is null || Enum.IsDefined((CaseQaVerdict)verdict.Value))
                .WithMessage(_ => localiser[CaseQaReviewResources.AgentVerdictIdInvalid])
                .WithErrorCode("AgentVerdictIdInvalid");

            RuleFor(p => p.Comment)
                .MaximumLength(MaxCommentLength)
                .WithMessage(_ => string.Format(localiser[CaseQaReviewResources.CommentMaxLength], MaxCommentLength))
                .WithErrorCode("CommentMaximumLength");
        }
    }
}
