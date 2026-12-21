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
using Jube.Dto.Repository.AskJoobyBenchmarkInstance;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.AskJoobyBenchmarkInstance
{
    public sealed class AskJoobyBenchmarkInstanceRequestDtoValidator
        : AbstractValidator<AskJoobyBenchmarkInstanceRequestDto>
    {
        public const int MaxAskIds = 200;
        public const int MaxLoadConcurrency = 64;
        public const int MinLoadPromptTokens = 1000;
        public const int MaxLoadPromptTokens = 100000;

        public AskJoobyBenchmarkInstanceRequestDtoValidator(IStringLocalizer localiser, int maxRepeats,
            Func<string, bool> askExists)
        {
            RuleFor(p => p.ConfirmExternalEgress)
                .Equal(true)
                .WithMessage(_ => localiser[AskJoobyBenchmarkInstanceResources.EgressNotConfirmed])
                .WithErrorCode("EgressNotConfirmed");

            RuleFor(p => p.KindId)
                .Must(k => k is (int)AskJoobyBenchmarkKind.Compatibility or (int)AskJoobyBenchmarkKind.Benchmark
                    or (int)AskJoobyBenchmarkKind.Load)
                .WithMessage(_ => localiser[AskJoobyBenchmarkInstanceResources.KindInvalid])
                .WithErrorCode("KindInvalid");

            RuleFor(p => p.Repeats)
                .InclusiveBetween(1, Math.Max(1, maxRepeats))
                .When(p => p.KindId == (int)AskJoobyBenchmarkKind.Benchmark)
                .WithMessage(_ =>
                    string.Format(localiser[AskJoobyBenchmarkInstanceResources.RepeatsOutOfRange], maxRepeats))
                .WithErrorCode("RepeatsRange");

            RuleFor(p => p.LoadMaxConcurrency)
                .InclusiveBetween(1, MaxLoadConcurrency)
                .When(p => p.KindId == (int)AskJoobyBenchmarkKind.Load && p.LoadMaxConcurrency.HasValue)
                .WithMessage(_ => string.Format(
                    localiser[AskJoobyBenchmarkInstanceResources.LoadConcurrencyOutOfRange], MaxLoadConcurrency))
                .WithErrorCode("LoadConcurrencyRange");

            RuleFor(p => p.LoadPromptTokens)
                .InclusiveBetween(MinLoadPromptTokens, MaxLoadPromptTokens)
                .When(p => p.KindId == (int)AskJoobyBenchmarkKind.Load && p.LoadPromptTokens.HasValue)
                .WithMessage(_ => string.Format(localiser[AskJoobyBenchmarkInstanceResources.LoadPromptOutOfRange],
                    MinLoadPromptTokens, MaxLoadPromptTokens))
                .WithErrorCode("LoadPromptRange");

            RuleFor(p => p.AreaIds)
                .Must(a => a is null || a.All(i => Enum.IsDefined(typeof(AskJoobyCapabilityArea), i)))
                .WithMessage(_ => localiser[AskJoobyBenchmarkInstanceResources.AreaUnknown])
                .WithErrorCode("AreaUnknown");

            RuleFor(p => p.AskIds)
                .Must(a => a is null || (a.Count <= MaxAskIds && a.All(i => i is { Length: <= 20 } && askExists(i))))
                .WithMessage(_ => localiser[AskJoobyBenchmarkInstanceResources.AskUnknown])
                .WithErrorCode("AskUnknown");
        }
    }
}