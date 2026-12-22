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
    public sealed class CaseAgentReplayRequestDtoValidator : AbstractValidator<CaseAgentReplayRequestDto>
    {
        public const int MaxPromptLength = 4000;
        public const int MaxWindowDays = 366;
        public const int MinCases = 1;
        public const int MaxCases = 200;
        public const int MinAsOfMinutes = 0;
        public const int MaxAsOfMinutes = 10080;

        public CaseAgentReplayRequestDtoValidator(IStringLocalizer localiser)
        {
            RuleFor(p => p.ToDate)
                .GreaterThan(p => p.FromDate)
                .WithMessage(_ => localiser[CaseAgentReplayResources.ToDateBeforeFromDate])
                .WithErrorCode("ToDateGreaterThan");

            RuleFor(p => p.ToDate)
                .Must((model, to) => (to - model.FromDate).TotalDays <= MaxWindowDays)
                .WithMessage(_ => string.Format(localiser[CaseAgentReplayResources.WindowMaxDays], MaxWindowDays))
                .WithErrorCode("WindowMaximumDays");

            RuleFor(p => p.MaximumCases)
                .InclusiveBetween(MinCases, MaxCases)
                .WithMessage(_ =>
                    string.Format(localiser[CaseAgentReplayResources.MaximumCasesRange], MinCases, MaxCases))
                .WithErrorCode("MaximumCasesInclusiveBetween");

            RuleFor(p => p.AsOfMinutes)
                .InclusiveBetween(MinAsOfMinutes, MaxAsOfMinutes)
                .WithMessage(_ => string.Format(localiser[CaseAgentReplayResources.AsOfMinutesRange], MinAsOfMinutes,
                    MaxAsOfMinutes))
                .WithErrorCode("AsOfMinutesInclusiveBetween");

            RuleFor(p => p.Prompt)
                .MaximumLength(MaxPromptLength)
                .WithMessage(_ => string.Format(localiser[CaseAgentReplayResources.PromptMaxLength], MaxPromptLength))
                .WithErrorCode("PromptMaximumLength");
        }
    }
}