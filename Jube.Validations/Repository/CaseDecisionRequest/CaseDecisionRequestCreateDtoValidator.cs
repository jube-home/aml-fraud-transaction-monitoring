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
using Jube.Dto.Repository.CaseDecisionRequest;
using Jube.Resources;
using Microsoft.Extensions.Localization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Validations.Repository.CaseDecisionRequest
{
    public sealed class CaseDecisionRequestCreateDtoValidator : AbstractValidator<CaseDecisionRequestCreateDto>
    {
        public const int MaxPayloadJsonLength = 65_536;

        public CaseDecisionRequestCreateDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.Kind)
                .Must(kind => Enum.IsDefined(typeof(CaseDecisionKind), kind))
                .WithMessage(_ => localiser[CaseDecisionRequestResources.KindInvalid])
                .WithErrorCode("KindInvalid");

            RuleFor(p => p.PayloadJson)
                .Must(payload => (payload?.Trim().Length ?? 0) is > 0 and <= MaxPayloadJsonLength)
                .WithMessage(_ => string.Format(localiser[CaseDecisionRequestResources.PayloadJsonLength],
                    MaxPayloadJsonLength))
                .WithErrorCode("PayloadJsonLength");

            RuleFor(p => p.PayloadJson)
                .Must(IsJson)
                .When(p => (p.PayloadJson?.Trim().Length ?? 0) is > 0 and <= MaxPayloadJsonLength)
                .WithMessage(_ => localiser[CaseDecisionRequestResources.PayloadJsonInvalid])
                .WithErrorCode("PayloadJsonInvalid");

            RuleFor(p => p.PayloadJson)
                .Must(IsJsonObject)
                .When(p => (p.PayloadJson?.Trim().Length ?? 0) is > 0 and <= MaxPayloadJsonLength
                           && IsJson(p.PayloadJson))
                .WithMessage(_ => localiser[CaseDecisionRequestResources.PayloadJsonNotObject])
                .WithErrorCode("PayloadJsonNotObject");
        }

        private static bool IsJson(string? payload)
        {
            try
            {
                JToken.Parse(payload ?? string.Empty);

                return true;
            }
            catch (JsonReaderException)
            {
                return false;
            }
        }

        private static bool IsJsonObject(string? payload)
        {
            return JToken.Parse(payload ?? string.Empty) is JObject;
        }
    }
}
