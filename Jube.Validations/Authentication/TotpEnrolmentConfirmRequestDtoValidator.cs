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

namespace Jube.Validations.Authentication
{
    using FluentValidation;
    using Jube.Dto.Authentication;
    using Jube.Mfa.Totp;
    using Jube.Resources;
    using Microsoft.Extensions.Localization;

    public class TotpEnrolmentConfirmRequestDtoValidator : AbstractValidator<TotpEnrolmentConfirmRequestDto>
    {
        public TotpEnrolmentConfirmRequestDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.UserName)
                .NotEmpty()
                .WithMessage(_ => localiser[AuthenticationResources.UserNameRequired]);

            RuleFor(p => p.Password)
                .NotEmpty()
                .WithMessage(_ => localiser[AuthenticationResources.PasswordRequired]);

            RuleFor(p => p.Mfa)
                .NotEmpty()
                .WithMessage(_ => localiser[AuthenticationResources.MfaRequired])
                .Must(code => code != null && code.Length == TotpAuthenticator.Digits && code.All(char.IsAsciiDigit))
                .When(p => !string.IsNullOrEmpty(p.Mfa), ApplyConditionTo.CurrentValidator)
                .WithMessage(_ => localiser[AuthenticationResources.TotpCodeFormat]);
        }
    }
}
