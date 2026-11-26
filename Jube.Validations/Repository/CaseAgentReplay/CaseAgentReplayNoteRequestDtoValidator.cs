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
using Jube.Dto.Repository.CaseAgentReplay;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.CaseAgentReplay
{
    public sealed class CaseAgentReplayNoteRequestDtoValidator : AbstractValidator<CaseAgentReplayNoteRequestDto>
    {
        public const int MaxNoteLength = 2000;

        public CaseAgentReplayNoteRequestDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.Note)
                .Must(note => !string.IsNullOrWhiteSpace(note))
                .WithMessage(_ => localiser[CaseAgentReplayResources.NoteRequired])
                .WithErrorCode("NoteNotEmpty");

            RuleFor(p => p.Note)
                .Must(note => note is null || note.Trim().Length <= MaxNoteLength)
                .WithMessage(_ => string.Format(localiser[CaseAgentReplayResources.NoteMaxLength], MaxNoteLength))
                .WithErrorCode("NoteMaximumLength");
        }
    }
}
