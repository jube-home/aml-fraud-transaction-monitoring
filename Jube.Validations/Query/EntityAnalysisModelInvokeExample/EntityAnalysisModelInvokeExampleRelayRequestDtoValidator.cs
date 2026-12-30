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

using System.Text;
using FluentValidation;
using Jube.Dto.Query.EntityAnalysisModelInvokeExample;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Query.EntityAnalysisModelInvokeExample
{
    public class EntityAnalysisModelInvokeExampleRelayRequestDtoValidator
        : AbstractValidator<EntityAnalysisModelInvokeExampleRelayRequestDto>
    {
        public const int MaximumBodyBytes = 1_048_576;
        public const int MaximumIdempotencyKeyLength = 255;

        public EntityAnalysisModelInvokeExampleRelayRequestDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.Body)
                .NotEmpty()
                .WithErrorCode("BodyRequired")
                .WithMessage(_ => localiser[EntityAnalysisModelInvokeExampleResources.BodyRequired])
                .Must(body => body is null || Encoding.UTF8.GetByteCount(body) <= MaximumBodyBytes)
                .WithErrorCode("BodyTooLarge")
                .WithMessage(_ => localiser[EntityAnalysisModelInvokeExampleResources.BodyTooLarge]);

            RuleFor(p => p.IdempotencyKey)
                .Must(IsHeaderValue)
                .WithErrorCode("IdempotencyKeyInvalid")
                .WithMessage(_ => localiser[EntityAnalysisModelInvokeExampleResources.IdempotencyKeyInvalid]);
        }

        private static bool IsHeaderValue(string? value)
        {
            return string.IsNullOrEmpty(value)
                   || (value.Length <= MaximumIdempotencyKeyLength && value.All(c => c is >= ' ' and <= '~'));
        }
    }
}