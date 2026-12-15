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
using Jube.Dto.EntityAnalysisModelList;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.EntityAnalysisModelList
{
    public sealed class EntityAnalysisModelListDtoValidator : AbstractValidator<EntityAnalysisModelListDto>
    {
        private const int MaxDescriptionLength = 500;
        private const int MaxNameLength = 256;

        public EntityAnalysisModelListDtoValidator(EntityAnalysisModelListRepository repository,
            IStringLocalizer localiser,
            EntityAnalysisModelRepository entityAnalysisModelRepository)
        {
            RuleFor(p => p.Description)
                .MaximumLength(MaxDescriptionLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelListResources.DescriptionMaxLength],
                        MaxDescriptionLength))
                .WithErrorCode("DescriptionMaximumLength");

            RuleFor(p => p.EntityAnalysisModelGuid)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelListResources.EntityAnalysisModelGuidInvalid])
                .WithErrorCode("EntityAnalysisModelGuidInvalid")
                .MustAsync(async (guid, cancellation) =>
                    await entityAnalysisModelRepository.GetByGuidAsync(guid, cancellation) != null)
                .WithMessage(_ => localiser[EntityAnalysisModelListResources.EntityAnalysisModelGuidInvalid])
                .WithErrorCode("EntityAnalysisModelGuidInvalid");

            RuleFor(p => p.Name)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelListResources.NameRequired])
                .WithErrorCode("NameNotEmpty")
                .MaximumLength(MaxNameLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelListResources.NameMaxLength], MaxNameLength))
                .WithErrorCode("NameMaximumLength")
                .MustAsync(async (dto, name, cancellation) =>
                {
                    var existing = await repository
                        .GetByNameEntityAnalysisModelGuidAsync(name, dto.EntityAnalysisModelGuid, cancellation);

                    return existing == null || existing.Id == dto.Id;
                })
                .WithMessage(_ => localiser[EntityAnalysisModelListResources.NameAlreadyExists])
                .WithErrorCode("NameDuplicate");
        }
    }
}