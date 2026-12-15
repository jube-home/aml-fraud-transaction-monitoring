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
using Jube.Data.Naming;
using Jube.Data.Repository;
using Jube.Dto.EntityAnalysisModelInlineScript;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.EntityAnalysisModelInlineScript
{
    public sealed class
        EntityAnalysisModelInlineScriptDtoValidator : AbstractValidator<EntityAnalysisModelInlineScriptDto>
    {
        private const int MaxDescriptionLength = 500;
        private const int MaxNameLength = 256;

        public EntityAnalysisModelInlineScriptDtoValidator(
            EntityAnalysisModelInlineScriptRepository repository,
            EntityAnalysisInlineScriptRepository entityAnalysisInlineScriptRepository, IStringLocalizer localiser,
            EntityAnalysisModelRepository entityAnalysisModelRepository)
        {
            RuleFor(p => p.Description)
                .MaximumLength(MaxDescriptionLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelInlineScriptResources.DescriptionMaxLength],
                        MaxDescriptionLength))
                .WithErrorCode("DescriptionMaximumLength");

            RuleFor(p => p.EntityAnalysisModelId)
                .Cascade(CascadeMode.Stop)
                .GreaterThan(0)
                .WithMessage(_ => localiser[EntityAnalysisModelInlineScriptResources.EntityAnalysisModelIdInvalid])
                .WithErrorCode("EntityAnalysisModelIdInvalid")
                .MustAsync(async (id, cancellation) =>
                    await entityAnalysisModelRepository.GetByIdAsync(id, cancellation) != null)
                .WithMessage(_ => localiser[EntityAnalysisModelInlineScriptResources.EntityAnalysisModelIdInvalid])
                .WithErrorCode("EntityAnalysisModelIdInvalid");

            RuleFor(p => p.Name)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelInlineScriptResources.NameRequired])
                .WithErrorCode("NameNotEmpty")
                .MaximumLength(MaxNameLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelInlineScriptResources.NameMaxLength], MaxNameLength))
                .WithErrorCode("NameMaximumLength")
                .MustAsync(async (dto, name, cancellation) =>
                {
                    var existing = await repository
                        .GetByNameEntityAnalysisModelIdAsync(name, dto.EntityAnalysisModelId, cancellation);

                    return existing == null || existing.Id == dto.Id;
                })
                .WithMessage(_ => localiser[EntityAnalysisModelInlineScriptResources.NameAlreadyExists])
                .WithErrorCode("NameDuplicate");

            RuleFor(p => p.EntityAnalysisInlineScriptId)
                .Cascade(CascadeMode.Stop)
                .GreaterThan(0)
                .WithMessage(_ =>
                    localiser[EntityAnalysisModelInlineScriptResources.EntityAnalysisInlineScriptIdRequired])
                .WithErrorCode("EntityAnalysisInlineScriptIdNotEmpty")
                .MustAsync(async (id, cancellation) =>
                {
                    var existing = await entityAnalysisInlineScriptRepository.GetByIdAsync(id, cancellation);

                    return existing != null;
                })
                .WithMessage(_ =>
                    localiser[EntityAnalysisModelInlineScriptResources.EntityAnalysisInlineScriptIdInvalid])
                .WithErrorCode("EntityAnalysisInlineScriptIdInvalid")
                .MustAsync(async (dto, id, context, cancellation) =>
                {
                    if (dto.Id > 0
                        && (await repository.GetByIdAsync(dto.Id, cancellation))?.EntityAnalysisInlineScriptId == id)
                    {
                        return true;
                    }

                    var script = await entityAnalysisInlineScriptRepository.GetByIdAsync(id, cancellation);

                    var names = InlineScriptPropertyNames.ThatAreNotTokens(script.Code, script.LanguageId == 2);

                    context.MessageFormatter.AppendArgument("Names", string.Join(", ", names));

                    return names.Count == 0;
                })
                .WithMessage(_ => localiser[EntityAnalysisModelInlineScriptResources.InlineScriptPropertyNameNotToken])
                .WithErrorCode("InlineScriptPropertyNameNotToken");
        }
    }
}