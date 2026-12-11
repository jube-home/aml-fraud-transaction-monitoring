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
using Jube.Dto.Repository.CaseWorkflowXPath;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.CaseWorkflowXPath
{
    public class CaseWorkflowXPathPreviewRequestDtoValidator : AbstractValidator<CaseWorkflowXPathPreviewRequestDto>
    {
        private const int MaxRows = 50;

        public CaseWorkflowXPathPreviewRequestDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.CaseWorkflowId)
                .GreaterThan(0)
                .WithMessage(_ => localiser[CaseWorkflowXPathResources.CaseWorkflowIdInvalid])
                .WithErrorCode("CaseWorkflowIdGreaterThan");

            RuleFor(p => p.SourceGuid)
                .NotEmpty()
                .WithMessage(_ => localiser[CaseWorkflowXPathResources.SourceRequired])
                .WithErrorCode("SourceNotEmpty")
                .When(w => w.CompositionKindId == 0);

            RuleFor(p => p.CompositionKindId)
                .Must(kind => Enum.IsDefined((CompositionKind)kind))
                .WithMessage(_ => localiser[CaseWorkflowXPathResources.CompositionKindInvalid])
                .WithErrorCode("CompositionKindInvalid");

            RuleFor(p => p.Limit)
                .InclusiveBetween(1, MaxRows)
                .WithMessage(_ => string.Format(localiser[CaseWorkflowXPathResources.PreviewLimitInvalid], MaxRows))
                .WithErrorCode("LimitInclusiveBetween");
        }
    }
}
