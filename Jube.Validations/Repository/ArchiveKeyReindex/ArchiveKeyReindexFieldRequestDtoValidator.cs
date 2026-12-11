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
using Jube.Dto.Repository.ArchiveKeyReindex;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.ArchiveKeyReindex
{
    public sealed class ArchiveKeyReindexFieldRequestDtoValidator : AbstractValidator<ArchiveKeyReindexFieldRequestDto>
    {
        public ArchiveKeyReindexFieldRequestDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.SourceKindId)
                .Must(kind => Enum.IsDefined(typeof(ArchiveKeySourceKind), kind))
                .WithMessage(_ => localiser[ArchiveKeyReindexResources.SourceKindInvalid])
                .WithErrorCode("SourceKindIdDefined");

            RuleFor(p => p.SourceGuid)
                .NotEmpty()
                .WithMessage(_ => localiser[ArchiveKeyReindexResources.SourceGuidEmpty])
                .WithErrorCode("SourceGuidNotEmpty");
        }
    }
}
