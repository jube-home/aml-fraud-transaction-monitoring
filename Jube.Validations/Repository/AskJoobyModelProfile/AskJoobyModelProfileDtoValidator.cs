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
using Jube.Data.Repository;
using Jube.Dto.Repository.AskJoobyModelProfile;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.AskJoobyModelProfile
{
    public sealed class AskJoobyModelProfileDtoValidator : AbstractValidator<AskJoobyModelProfileDto>
    {
        public const int MaxNameLength = 200;
        public const int MaxDescriptionLength = 2000;
        public const int MaxEndpointLength = 500;
        public const int MaxModelLength = 200;

        public AskJoobyModelProfileDtoValidator(AskJoobyModelProfileRepository repository, IStringLocalizer localiser,
            Func<string?, string?> endpointRefusalKey)
        {
            RuleFor(p => p.Name)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.NameRequired])
                .WithErrorCode("NameNotEmpty")
                .MaximumLength(MaxNameLength)
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.NameTooLong])
                .WithErrorCode("NameMaximumLength")
                .MustAsync(async (dto, name, cancellation) =>
                    !await repository.ExistsByNameAsync(name!.Trim(), dto.Guid == Guid.Empty ? null : dto.Guid,
                        cancellation))
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.NameNotUnique])
                .WithErrorCode("NameDuplicate");

            RuleFor(p => p.Description)
                .MaximumLength(MaxDescriptionLength)
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.DescriptionTooLong])
                .WithErrorCode("DescriptionMaximumLength");

            RuleFor(p => p.Endpoint)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.EndpointRequired])
                .WithErrorCode("EndpointNotEmpty")
                .MaximumLength(MaxEndpointLength)
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.EndpointTooLong])
                .WithErrorCode("EndpointMaximumLength")
                .Must(e => endpointRefusalKey(e) is null)
                .WithMessage(p =>
                    localiser[endpointRefusalKey(p.Endpoint) ?? AskJoobyModelProfileResources.EndpointNotAbsolute])
                .WithErrorCode("EndpointInvalid");

            RuleFor(p => p.Model)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.ModelRequired])
                .WithErrorCode("ModelNotEmpty")
                .MaximumLength(MaxModelLength)
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.ModelTooLong])
                .WithErrorCode("ModelMaximumLength");

            RuleFor(p => p.ThinkingDialectId)
                .InclusiveBetween(1, 6)
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.DialectOutOfRange])
                .WithErrorCode("ThinkingDialectRange");

            RuleFor(p => p.MemoryTierId)
                .InclusiveBetween(1, 6)
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.TierOutOfRange])
                .WithErrorCode("MemoryTierRange");

            RuleFor(p => p.ThinkingEffort)
                .InclusiveBetween(0, 3)
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.EffortOutOfRange])
                .WithErrorCode("ThinkingEffortRange");

            RuleFor(p => p.Temperature)
                .InclusiveBetween(0d, 2d)
                .When(p => p.Temperature is not null)
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.TemperatureOutOfRange])
                .WithErrorCode("TemperatureRange");

            RuleFor(p => p.MaxOutputTokens)
                .InclusiveBetween(256, 200000)
                .When(p => p.MaxOutputTokens is not null)
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.MaxOutputTokensOutOfRange])
                .WithErrorCode("MaxOutputTokensRange");

            RuleFor(p => p.ContextWindowTokens)
                .InclusiveBetween(1024, 2000000)
                .When(p => p.ContextWindowTokens is not null)
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.ContextWindowOutOfRange])
                .WithErrorCode("ContextWindowRange");

            RuleFor(p => p.InputPricePerMillion)
                .GreaterThanOrEqualTo(0d)
                .When(p => p.InputPricePerMillion is not null)
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.PriceNegative])
                .WithErrorCode("InputPriceNegative");

            RuleFor(p => p.OutputPricePerMillion)
                .GreaterThanOrEqualTo(0d)
                .When(p => p.OutputPricePerMillion is not null)
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.PriceNegative])
                .WithErrorCode("OutputPriceNegative");

            RuleFor(p => p.ParameterBillions)
                .GreaterThanOrEqualTo(0d)
                .When(p => p.ParameterBillions is not null)
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.ParametersNegative])
                .WithErrorCode("ParameterBillionsNegative");

            RuleFor(p => p.Baseline)
                .MustAsync(async (dto, baseline, cancellation) =>
                    !baseline || !await repository.ExistsOtherBaselineAsync(dto.Guid == Guid.Empty ? null : dto.Guid,
                        cancellation))
                .WithMessage(_ => localiser[AskJoobyModelProfileResources.BaselineAlreadySet])
                .WithErrorCode("BaselineDuplicate");
        }
    }
}