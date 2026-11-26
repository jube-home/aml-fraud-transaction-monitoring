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
using Jube.Dto.Query.ModelGovernance;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Query.ModelGovernance
{
    public sealed class ModelGovernanceRecordDtoValidator : AbstractValidator<ModelGovernanceRecordDto>
    {
        public const int OwnerUserMaxLength = 200;
        public const int TextMaxLength = 2000;

        public ModelGovernanceRecordDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.KindId)
                .Must(kindId => Enum.IsDefined((ModelGovernanceKind)kindId))
                .WithMessage(_ => localiser[ModelGovernanceResources.KindIdInvalid])
                .WithErrorCode("KindIdInvalid");

            RuleFor(p => p.OwnerUser)
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .WithMessage(_ => localiser[ModelGovernanceResources.OwnerUserRequired])
                .WithErrorCode("OwnerUserNotEmpty")
                .MaximumLength(OwnerUserMaxLength)
                .WithMessage(_ => localiser[ModelGovernanceResources.OwnerUserMaxLength, OwnerUserMaxLength])
                .WithErrorCode("OwnerUserMaximumLength");

            RuleFor(p => p.IntendedPurpose)
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .WithMessage(_ => localiser[ModelGovernanceResources.IntendedPurposeRequired])
                .WithErrorCode("IntendedPurposeNotEmpty")
                .MaximumLength(TextMaxLength)
                .WithMessage(_ => localiser[ModelGovernanceResources.IntendedPurposeMaxLength, TextMaxLength])
                .WithErrorCode("IntendedPurposeMaximumLength");

            RuleFor(p => p.HumanOversight)
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .WithMessage(_ => localiser[ModelGovernanceResources.HumanOversightRequired])
                .WithErrorCode("HumanOversightNotEmpty")
                .MaximumLength(TextMaxLength)
                .WithMessage(_ => localiser[ModelGovernanceResources.HumanOversightMaxLength, TextMaxLength])
                .WithErrorCode("HumanOversightMaximumLength");

            RuleFor(p => p.RiskTierId)
                .Must(riskTierId => Enum.IsDefined((ModelRiskTier)riskTierId))
                .WithMessage(_ => localiser[ModelGovernanceResources.RiskTierIdInvalid])
                .WithErrorCode("RiskTierIdInvalid");
        }
    }
}
