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
    public sealed class PaymentHoldFilterDtoValidator : AbstractValidator<PaymentHoldFilterDto>
    {
        private const int MaxEntryKeyValueLength = 1000;
        private static readonly int[] limits = [50, 100, 250];

        public PaymentHoldFilterDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.StateId)
                .Must(m => m == null || Enum.IsDefined(typeof(ResponseHoldState), m.Value))
                .WithMessage(_ => localiser[PaymentHoldResources.FilterInvalid])
                .WithErrorCode("StateIdInvalid");

            RuleFor(p => p.DueId)
                .Must(m => m == null || Enum.IsDefined(typeof(HoldDueFilter), m.Value))
                .WithMessage(_ => localiser[PaymentHoldResources.FilterInvalid])
                .WithErrorCode("DueIdInvalid");

            RuleFor(p => p.RequestFilterId)
                .Must(m => m == null || Enum.IsDefined(typeof(HoldRequestFilter), m.Value))
                .WithMessage(_ => localiser[PaymentHoldResources.FilterInvalid])
                .WithErrorCode("RequestFilterIdInvalid");

            RuleFor(p => p.RangeId)
                .Must(m => m is null or > 0)
                .WithMessage(_ => localiser[PaymentHoldResources.FilterInvalid])
                .WithErrorCode("RangeIdInvalid");

            RuleFor(p => p.Limit)
                .Must(m => m == null || limits.Contains(m.Value))
                .WithMessage(_ => localiser[PaymentHoldResources.FilterInvalid])
                .WithErrorCode("LimitInvalid");

            RuleFor(p => p.EntryKeyValue)
                .Must(m => m is not { Length: > MaxEntryKeyValueLength })
                .WithMessage(_ => localiser[PaymentHoldResources.FilterInvalid])
                .WithErrorCode("EntryKeyValueMaximumLength");
        }
    }
}
