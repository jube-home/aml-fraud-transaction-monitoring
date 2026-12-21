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
using Jube.Data.Helpers;
using Jube.Validations.Models;
using Jube.CaseRisk;
using Jube.CaseRisk.Models;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseWorkflow;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.CaseWorkflow
{
    public sealed class CaseWorkflowDtoValidator : AbstractValidator<CaseWorkflowDto>
    {
        private const int MaxNameLength = 256;
        private const int MaxDescriptionLength = 500;
        private const int MaxRiskSettingLength = 200;
        private const int MaxDailyGoal = 1000;
        private const int MaxServiceLevelMinutes = 525_600;
        private const int MaxValueFieldLength = 100;

        public CaseWorkflowDtoValidator(CaseWorkflowRepository repository, IStringLocalizer localiser,
            Func<int, string, CancellationToken, Task<bool>>? numericFieldExists = null)
        {
            numericFieldExists ??= repository.ExistsNumericRequestXPathAsync;

            RuleFor(p => p.ValueField)
                .Cascade(CascadeMode.Stop)
                .MaximumLength(MaxValueFieldLength)
                .WithMessage(_ => string.Format(localiser[CaseWorkflowResources.ValueFieldMaxLength],
                    MaxValueFieldLength))
                .WithErrorCode("ValueFieldMaximumLength")
                .MustAsync(async (dto, valueField, cancellation) => string.IsNullOrWhiteSpace(valueField)
                                                                    || await numericFieldExists(
                                                                        dto.EntityAnalysisModelId, valueField.Trim(),
                                                                        cancellation))
                .WithMessage(_ => localiser[CaseWorkflowResources.ValueFieldNotFound])
                .WithErrorCode("ValueFieldNotFound");

            RuleFor(p => p.TypologySeverityId)
                .Must(severity => Enum.IsDefined((CaseImpactBand)severity))
                .WithMessage(_ => localiser[CaseWorkflowResources.TypologySeverityIdInvalid])
                .WithErrorCode("TypologySeverityIdInvalid");

            RuleFor(p => p.ResolutionTargetValue)
                .Must((dto, _) =>
                {
                    var resolution =
                        IntervalDuration.Minutes(dto.ResolutionTargetInterval, dto.ResolutionTargetValue);

                    return resolution is null
                           || !(resolution < IntervalDuration.Minutes(dto.FirstViewTargetInterval,
                                    dto.FirstViewTargetValue)
                                || resolution < IntervalDuration.Minutes(dto.OwnershipTargetInterval,
                                    dto.OwnershipTargetValue));
                })
                .WithMessage(_ => localiser[CaseWorkflowResources.ResolutionTargetBeforeEarlierTarget])
                .WithErrorCode("ResolutionTargetBeforeEarlierTarget");

            RuleFor(p => p.EntityAnalysisModelId)
                .GreaterThan(0)
                .WithMessage(_ => localiser[CaseWorkflowResources.EntityAnalysisModelIdInvalid])
                .WithErrorCode("EntityAnalysisModelIdInvalid")
                .MustAsync(async (entityAnalysisModelId, cancellation) =>
                    await repository.ExistsEntityAnalysisModelAsync(entityAnalysisModelId, cancellation))
                .WithMessage(_ => localiser[CaseWorkflowResources.EntityAnalysisModelNotFound])
                .WithErrorCode("EntityAnalysisModelIdNotFound");

            RuleFor(p => p.Name)
                .NotEmpty()
                .WithMessage(_ => localiser[CaseWorkflowResources.NameRequired])
                .WithErrorCode("NameNotEmpty")
                .MaximumLength(MaxNameLength)
                .WithMessage(_ => string.Format(localiser[CaseWorkflowResources.NameMaxLength], MaxNameLength))
                .WithErrorCode("NameMaximumLength")
                .MustAsync(async (dto, name, cancellation) =>
                {
                    var existing = await repository
                        .GetByNameEntityAnalysisModelIdAsync(name, dto.EntityAnalysisModelId, cancellation);

                    return existing == null || existing.Id == dto.Id;
                })
                .WithMessage(_ => localiser[CaseWorkflowResources.NameAlreadyExists])
                .WithErrorCode("NameDuplicate");

            RuleFor(p => p.Description)
                .MaximumLength(MaxDescriptionLength)
                .WithMessage(_ =>
                    string.Format(localiser[CaseWorkflowResources.DescriptionMaxLength], MaxDescriptionLength))
                .WithErrorCode("DescriptionMaximumLength");

            RuleFor(p => p.RiskKappa)
                .Must((dto, _) => !CaseRiskSettingsResolver.Check(CaseWorkflowRiskOverrides.From(dto))
                    .Contains(CaseRiskSettingsProblem.KappaOutOfRange))
                .WithMessage(_ => localiser[CaseWorkflowResources.RiskKappaOutOfRange])
                .WithErrorCode("RiskKappaOutOfRange");

            RuleFor(p => p.RiskRho)
                .Must((dto, _) => !CaseRiskSettingsResolver.Check(CaseWorkflowRiskOverrides.From(dto))
                    .Contains(CaseRiskSettingsProblem.RhoOutOfRange))
                .WithMessage(_ => localiser[CaseWorkflowResources.RiskRhoOutOfRange])
                .WithErrorCode("RiskRhoOutOfRange");

            RuleFor(p => p.RiskPriorStrength)
                .Must((dto, _) => !CaseRiskSettingsResolver.Check(CaseWorkflowRiskOverrides.From(dto))
                    .Contains(CaseRiskSettingsProblem.PriorStrengthOutOfRange))
                .WithMessage(_ => localiser[CaseWorkflowResources.RiskPriorStrengthOutOfRange])
                .WithErrorCode("RiskPriorStrengthOutOfRange");

            RuleFor(p => p.RiskBaseRatePrior)
                .Must((dto, _) => !CaseRiskSettingsResolver.Check(CaseWorkflowRiskOverrides.From(dto))
                    .Contains(CaseRiskSettingsProblem.BaseRatePriorOutOfRange))
                .WithMessage(_ => localiser[CaseWorkflowResources.RiskBaseRatePriorOutOfRange])
                .WithErrorCode("RiskBaseRatePriorOutOfRange");

            this.RuleForDuration(new DurationRule<CaseWorkflowDto>
            {
                Name = "RiskDeadlineLane",
                Interval = p => p.RiskDeadlineLaneInterval,
                Value = p => p.RiskDeadlineLaneValue,
                Letters = ["d", "m", "y"],
                Minimum = 0,
                WithinBounds = dto => !CaseRiskSettingsResolver.Check(CaseWorkflowRiskOverrides.From(dto))
                    .Contains(CaseRiskSettingsProblem.DeadlineLaneDaysOutOfRange),
                BoundsCode = "RiskDeadlineLaneDaysOutOfRange",
                BoundsMessage = () => localiser[CaseWorkflowResources.RiskDeadlineLaneDaysOutOfRange],
                IntervalMessage = () => localiser[CaseWorkflowResources.DurationIntervalInvalid],
                ValueMessage = (from, to) =>
                    string.Format(localiser[CaseWorkflowResources.DurationValueOutOfRange], from, to)
            });

            this.RuleForDuration(new DurationRule<CaseWorkflowDto>
            {
                Name = "RiskKeyHistoryHalfLife",
                Interval = p => p.RiskKeyHistoryHalfLifeInterval,
                Value = p => p.RiskKeyHistoryHalfLifeValue,
                Letters = ["h", "d", "m", "y"],
                WithinBounds = dto => !CaseRiskSettingsResolver.Check(CaseWorkflowRiskOverrides.From(dto))
                    .Contains(CaseRiskSettingsProblem.KeyHistoryHalfLifeOutOfRange),
                BoundsCode = "RiskKeyHistoryHalfLifeOutOfRange",
                BoundsMessage = () => localiser[CaseWorkflowResources.RiskKeyHistoryHalfLifeOutOfRange],
                IntervalMessage = () => localiser[CaseWorkflowResources.DurationIntervalInvalid],
                ValueMessage = (from, to) =>
                    string.Format(localiser[CaseWorkflowResources.DurationValueOutOfRange], from, to)
            });

            RuleFor(p => p.RiskImpactWeights)
                .MaximumLength(MaxRiskSettingLength)
                .WithMessage(_ => localiser[CaseWorkflowResources.RiskImpactWeightsTooLong])
                .WithErrorCode("RiskImpactWeightsMaximumLength")
                .Must((dto, _) => !CaseRiskSettingsResolver.Check(CaseWorkflowRiskOverrides.From(dto))
                    .Contains(CaseRiskSettingsProblem.ImpactWeightsInvalid))
                .WithMessage(_ => localiser[CaseWorkflowResources.RiskImpactWeightsInvalid])
                .WithErrorCode("RiskImpactWeightsInvalid");

            RuleFor(p => p.RiskMoneyBands)
                .MaximumLength(MaxRiskSettingLength)
                .WithMessage(_ => localiser[CaseWorkflowResources.RiskMoneyBandsTooLong])
                .WithErrorCode("RiskMoneyBandsMaximumLength")
                .Must((dto, _) => !CaseRiskSettingsResolver.Check(CaseWorkflowRiskOverrides.From(dto))
                    .Contains(CaseRiskSettingsProblem.MoneyBandsInvalid))
                .WithMessage(_ => localiser[CaseWorkflowResources.RiskMoneyBandsInvalid])
                .WithErrorCode("RiskMoneyBandsInvalid");

            RuleFor(p => p.RiskQaSampleRate)
                .Must((dto, _) => !CaseRiskSettingsResolver.Check(CaseWorkflowRiskOverrides.From(dto))
                    .Contains(CaseRiskSettingsProblem.QaSampleRateOutOfRange))
                .WithMessage(_ => localiser[CaseWorkflowResources.RiskQaSampleRateOutOfRange])
                .WithErrorCode("RiskQaSampleRateOutOfRange");

            RuleFor(p => p.DailyGoal)
                .InclusiveBetween(1, MaxDailyGoal)
                .When(p => p.DailyGoal.HasValue)
                .WithMessage(_ => localiser[CaseWorkflowResources.DailyGoalOutOfRange])
                .WithErrorCode("DailyGoalOutOfRange");

            this.RuleForDuration(new DurationRule<CaseWorkflowDto>
            {
                Name = "FirstViewTarget",
                Interval = p => p.FirstViewTargetInterval,
                Value = p => p.FirstViewTargetValue,
                Letters = ["n", "h", "d"],
                WithinBounds = dto =>
                    IntervalDuration.WholeMinutes(dto.FirstViewTargetInterval, dto.FirstViewTargetValue)
                        is >= 1 and <= MaxServiceLevelMinutes,
                BoundsCode = "ServiceLevelTargetOutOfRange",
                BoundsMessage = () => localiser[CaseWorkflowResources.ServiceLevelTargetOutOfRange],
                IntervalMessage = () => localiser[CaseWorkflowResources.DurationIntervalInvalid],
                ValueMessage = (from, to) =>
                    string.Format(localiser[CaseWorkflowResources.DurationValueOutOfRange], from, to)
            });

            this.RuleForDuration(new DurationRule<CaseWorkflowDto>
            {
                Name = "OwnershipTarget",
                Interval = p => p.OwnershipTargetInterval,
                Value = p => p.OwnershipTargetValue,
                Letters = ["n", "h", "d"],
                WithinBounds = dto =>
                    IntervalDuration.WholeMinutes(dto.OwnershipTargetInterval, dto.OwnershipTargetValue)
                        is >= 1 and <= MaxServiceLevelMinutes,
                BoundsCode = "ServiceLevelTargetOutOfRange",
                BoundsMessage = () => localiser[CaseWorkflowResources.ServiceLevelTargetOutOfRange],
                IntervalMessage = () => localiser[CaseWorkflowResources.DurationIntervalInvalid],
                ValueMessage = (from, to) =>
                    string.Format(localiser[CaseWorkflowResources.DurationValueOutOfRange], from, to)
            });

            this.RuleForDuration(new DurationRule<CaseWorkflowDto>
            {
                Name = "ResolutionTarget",
                Interval = p => p.ResolutionTargetInterval,
                Value = p => p.ResolutionTargetValue,
                Letters = ["n", "h", "d"],
                WithinBounds = dto =>
                    IntervalDuration.WholeMinutes(dto.ResolutionTargetInterval, dto.ResolutionTargetValue)
                        is >= 1 and <= MaxServiceLevelMinutes,
                BoundsCode = "ServiceLevelTargetOutOfRange",
                BoundsMessage = () => localiser[CaseWorkflowResources.ServiceLevelTargetOutOfRange],
                IntervalMessage = () => localiser[CaseWorkflowResources.DurationIntervalInvalid],
                ValueMessage = (from, to) =>
                    string.Format(localiser[CaseWorkflowResources.DurationValueOutOfRange], from, to)
            });

            RuleFor(p => p.VisualisationRegistryGuid)
                .NotEmpty()
                .When(w => w.EnableVisualisation)
                .WithMessage(_ => localiser[CaseWorkflowResources.VisualisationRegistryGuidRequired])
                .WithErrorCode("VisualisationRegistryGuidNotEmpty")
                .MustAsync(async (visualisationRegistryGuid, cancellation) =>
                    await repository.ExistsVisualisationRegistryAsync(visualisationRegistryGuid, cancellation))
                .When(w => w.EnableVisualisation)
                .WithMessage(_ => localiser[CaseWorkflowResources.VisualisationRegistryNotFound])
                .WithErrorCode("VisualisationRegistryNotFound");

            RuleFor(p => p.GraphRegistryGuid)
                .NotEmpty()
                .When(w => w.EnableGraph)
                .WithMessage(_ => localiser[CaseWorkflowResources.GraphRegistryGuidRequired])
                .WithErrorCode("GraphRegistryGuidNotEmpty")
                .MustAsync(async (graphRegistryGuid, cancellation) =>
                    await repository.ExistsGraphRegistryAsync(graphRegistryGuid, cancellation))
                .When(w => w.EnableGraph)
                .WithMessage(_ => localiser[CaseWorkflowResources.GraphRegistryNotFound])
                .WithErrorCode("GraphRegistryNotFound");
        }
    }
}