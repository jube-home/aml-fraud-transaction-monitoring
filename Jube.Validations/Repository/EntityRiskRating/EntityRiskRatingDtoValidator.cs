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
using Jube.Dto.Repository.EntityRiskRating;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.EntityRiskRating
{
    public sealed class EntityRiskRatingDtoValidator : AbstractValidator<EntityRiskRatingDto>
    {
        public const int MaxKeyNameLength = 128;
        public const int MaxKeyValueLength = 256;
        public const int MaxReasonLength = 500;

        public EntityRiskRatingDtoValidator(IStringLocalizer localiser, bool requireReason)
        {
            RuleFor(p => p.KeyName)
                .Must(name => !string.IsNullOrWhiteSpace(name))
                .WithMessage(_ => localiser[EntityRiskRatingResources.KeyNameRequired])
                .WithErrorCode("KeyNameNotEmpty");

            RuleFor(p => p.KeyName)
                .MaximumLength(MaxKeyNameLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityRiskRatingResources.KeyNameMaxLength], MaxKeyNameLength))
                .WithErrorCode("KeyNameMaximumLength");

            RuleFor(p => p.KeyValue)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityRiskRatingResources.KeyValueRequired])
                .WithErrorCode("KeyValueNotEmpty");

            RuleFor(p => p.KeyValue)
                .MaximumLength(MaxKeyValueLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityRiskRatingResources.KeyValueMaxLength], MaxKeyValueLength))
                .WithErrorCode("KeyValueMaximumLength");

            RuleFor(p => p.TierId)
                .Must(tier => Enum.IsDefined((EntityRiskTier)tier))
                .WithMessage(_ => localiser[EntityRiskRatingResources.TierIdInvalid])
                .WithErrorCode("TierIdInvalid");

            RuleFor(p => p.Score)
                .Must(score => score is null || double.IsFinite(score.Value))
                .WithMessage(_ => localiser[EntityRiskRatingResources.ScoreInvalid])
                .WithErrorCode("ScoreInvalid");

            RuleFor(p => p.Reason)
                .MaximumLength(MaxReasonLength)
                .WithMessage(_ => string.Format(localiser[EntityRiskRatingResources.ReasonMaxLength], MaxReasonLength))
                .WithErrorCode("ReasonMaximumLength");

            if (requireReason)
            {
                RuleFor(p => p.Reason)
                    .Must(reason => !string.IsNullOrWhiteSpace(reason))
                    .WithMessage(_ => localiser[EntityRiskRatingResources.ReasonRequired])
                    .WithErrorCode("ReasonNotEmpty");
            }
        }
    }
}