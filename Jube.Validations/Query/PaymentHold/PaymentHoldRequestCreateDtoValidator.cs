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
using Jube.Dto.Query.PaymentHold;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Query.PaymentHold
{
    public sealed class PaymentHoldRequestCreateDtoValidator : AbstractValidator<PaymentHoldRequestCreateDto>
    {
        private const int MaxReasonLength = 1000;

        public PaymentHoldRequestCreateDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.EntityAnalysisModelId)
                .GreaterThan(0)
                .WithMessage(_ => localiser[PaymentHoldResources.ModelRequired])
                .WithErrorCode("EntityAnalysisModelIdInvalid");

            RuleFor(p => p.EntityAnalysisModelInstanceEntryGuid)
                .NotEmpty()
                .WithMessage(_ => localiser[PaymentHoldResources.EntryRequired])
                .WithErrorCode("EntityAnalysisModelInstanceEntryGuidNotEmpty");

            RuleFor(p => p.ActionId)
                .Must(m => Enum.IsDefined(typeof(HoldDecisionAction), m))
                .WithMessage(_ => localiser[PaymentHoldResources.ActionInvalid])
                .WithErrorCode("ActionIdInvalid");

            RuleFor(p => p.Reason)
                .Cascade(CascadeMode.Stop)
                .Must(m => !string.IsNullOrWhiteSpace(m))
                .WithMessage(_ => localiser[PaymentHoldResources.ReasonRequired])
                .WithErrorCode("ReasonNotEmpty")
                .MaximumLength(MaxReasonLength)
                .WithMessage(_ => localiser[PaymentHoldResources.ReasonTooLong])
                .WithErrorCode("ReasonMaximumLength");
        }
    }
}
