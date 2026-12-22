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
using Jube.Dto.Repository.SanctionExemption;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.SanctionExemption
{
    public sealed class SanctionExemptionRequestDtoValidator : AbstractValidator<SanctionExemptionRequestDto>
    {
        public const int MaxNameLength = 500;
        public const int MaxReasonLength = 1000;

        public SanctionExemptionRequestDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.ScreenedName)
                .Must(name => !string.IsNullOrWhiteSpace(name))
                .WithMessage(_ => localiser[SanctionExemptionResources.ScreenedNameRequired])
                .WithErrorCode("ScreenedNameNotEmpty");

            RuleFor(p => p.ScreenedName)
                .Must(name => name is null || name.Trim().Length <= MaxNameLength)
                .WithMessage(_ =>
                    string.Format(localiser[SanctionExemptionResources.ScreenedNameMaxLength], MaxNameLength))
                .WithErrorCode("ScreenedNameMaximumLength");

            RuleFor(p => p.SanctionEntryReference)
                .Must(reference => !string.IsNullOrWhiteSpace(reference))
                .WithMessage(_ => localiser[SanctionExemptionResources.SanctionEntryReferenceRequired])
                .WithErrorCode("SanctionEntryReferenceNotEmpty");

            RuleFor(p => p.SanctionEntryReference)
                .Must(reference => reference is null || reference.Trim().Length <= MaxNameLength)
                .WithMessage(_ => string.Format(localiser[SanctionExemptionResources.SanctionEntryReferenceMaxLength],
                    MaxNameLength))
                .WithErrorCode("SanctionEntryReferenceMaximumLength");

            RuleFor(p => p.Reason)
                .Must(reason => !string.IsNullOrWhiteSpace(reason))
                .WithMessage(_ => localiser[SanctionExemptionResources.ReasonRequired])
                .WithErrorCode("ReasonNotEmpty");

            RuleFor(p => p.Reason)
                .Must(reason => reason is null || reason.Trim().Length <= MaxReasonLength)
                .WithMessage(_ => string.Format(localiser[SanctionExemptionResources.ReasonMaxLength], MaxReasonLength))
                .WithErrorCode("ReasonMaximumLength");

            RuleFor(p => p.ExpiryDate)
                .Must(expiry => !expiry.HasValue || expiry.Value.UtcDateTime > DateTime.UtcNow)
                .WithMessage(_ => localiser[SanctionExemptionResources.ExpiryDateNotInFuture])
                .WithErrorCode("ExpiryDateNotInFuture");
        }
    }
}