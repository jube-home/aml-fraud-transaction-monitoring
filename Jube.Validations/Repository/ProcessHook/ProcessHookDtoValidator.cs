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
using Jube.Dto.Repository.ProcessHook;

namespace Jube.Validations.Repository.ProcessHook
{
    public sealed class ProcessHookDtoValidator : AbstractValidator<ProcessHookDto>
    {
        public const int MaximumNameCharacters = 100;
        public const int MaximumDescriptionCharacters = 500;
        public const int MaximumDefinitionKeyCharacters = 64;
        public const int MaximumMessageNameCharacters = 100;
        public const int MaximumStartsPerMinute = 10_000;
        public const int MaximumConcurrentInstances = 100_000;

        public ProcessHookDtoValidator()
        {
            RuleFor(p => p.Name)
                .NotEmpty()
                .MaximumLength(MaximumNameCharacters);

            RuleFor(p => p.Description)
                .MaximumLength(MaximumDescriptionCharacters);

            RuleFor(p => p.DefinitionKey)
                .NotEmpty()
                .MaximumLength(MaximumDefinitionKeyCharacters);

            RuleFor(p => p.MessageName)
                .NotEmpty()
                .When(p => p.Mode == (int)ProcessHookModeChoice.Correlate);

            RuleFor(p => p.MessageName)
                .MaximumLength(MaximumMessageNameCharacters);

            RuleFor(p => p.MaxStartsPerMinute)
                .InclusiveBetween(1, MaximumStartsPerMinute);

            RuleFor(p => p.MaxConcurrentInstances)
                .InclusiveBetween(1, MaximumConcurrentInstances);
        }
    }
}
