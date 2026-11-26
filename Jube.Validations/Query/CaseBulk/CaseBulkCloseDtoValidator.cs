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
using Jube.Dto.Query.CaseBulk;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Query.CaseBulk
{
    public sealed class CaseBulkCloseDtoValidator : AbstractValidator<CaseBulkCloseDto>
    {
        public CaseBulkCloseDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.CaseIds)
                .Must(ids => ids is { Count: > 0 })
                .WithMessage(_ => localiser[CaseBulkResources.CaseIdsRequired])
                .WithErrorCode("CaseIdsNotEmpty");

            RuleFor(p => p.CaseIds)
                .Must(ids => ids.Where(i => i > 0).Distinct().Count() is > 0 and <= CaseBulkLimits.MaximumCases)
                .When(p => p.CaseIds is { Count: > 0 })
                .WithMessage(_ => string.Format(localiser[CaseBulkResources.CaseIdsMaximumCount],
                    CaseBulkLimits.MaximumCases))
                .WithErrorCode("CaseIdsMaximumCount");

            RuleFor(p => p.ClosedReasonId)
                .Must(id => id <= CaseBulkLimits.MaximumClosedReasonId)
                .WithMessage(_ => localiser[CaseBulkResources.ClosedReasonIdInvalid])
                .WithErrorCode("ClosedReasonIdInvalid");

            RuleFor(p => p.ClosedReasonNote)
                .Must(note => note is null || note.Length <= CaseBulkLimits.MaxClosedReasonNoteLength)
                .WithMessage(_ => string.Format(localiser[CaseBulkResources.ClosedReasonNoteMaxLength],
                    CaseBulkLimits.MaxClosedReasonNoteLength))
                .WithErrorCode("ClosedReasonNoteMaximumLength");
        }
    }
}
