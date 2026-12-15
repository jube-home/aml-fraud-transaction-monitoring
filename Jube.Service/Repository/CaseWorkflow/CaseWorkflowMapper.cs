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

using System.Diagnostics.CodeAnalysis;
using Jube.Data.Helpers;
using Jube.Dto.Repository.CaseWorkflow;
using RulePoco = Jube.Data.Poco.CaseWorkflow;

namespace Jube.Service.Repository.CaseWorkflow
{
    internal static class CaseWorkflowMapper
    {
        [return: NotNullIfNotNull(nameof(rulePoco))]
        public static CaseWorkflowDto? ToDto(RulePoco? rulePoco) => rulePoco is null
            ? null
            : new CaseWorkflowDto
            {
                Id = rulePoco.Id,
                Name = rulePoco.Name,
                Description = rulePoco.Description,
                Active = rulePoco.Active == 1,
                Locked = rulePoco.Locked == 1,
                EnableVisualisation = rulePoco.EnableVisualisation == 1,
                VisualisationRegistryGuid = rulePoco.VisualisationRegistryGuid,
                EnableGraph = rulePoco.EnableGraph == 1,
                GraphRegistryGuid = rulePoco.GraphRegistryGuid,
                ValueField = rulePoco.ValueField,
                TypologySeverityId = rulePoco.TypologySeverityId,
                FirstViewTargetMinutes = rulePoco.FirstViewTargetMinutes,
                FirstViewTargetInterval = rulePoco.FirstViewTargetValue is null
                    ? IntervalDuration.FromMinutes(rulePoco.FirstViewTargetMinutes)?.Interval ??
                      rulePoco.FirstViewTargetInterval ?? "n"
                    : rulePoco.FirstViewTargetInterval,
                FirstViewTargetValue = rulePoco.FirstViewTargetValue ??
                                       IntervalDuration.FromMinutes(rulePoco.FirstViewTargetMinutes)?.Value,
                OwnershipTargetMinutes = rulePoco.OwnershipTargetMinutes,
                OwnershipTargetInterval = rulePoco.OwnershipTargetValue is null
                    ? IntervalDuration.FromMinutes(rulePoco.OwnershipTargetMinutes)?.Interval ??
                      rulePoco.OwnershipTargetInterval ?? "h"
                    : rulePoco.OwnershipTargetInterval,
                OwnershipTargetValue = rulePoco.OwnershipTargetValue ??
                                       IntervalDuration.FromMinutes(rulePoco.OwnershipTargetMinutes)?.Value,
                ResolutionTargetMinutes = rulePoco.ResolutionTargetMinutes,
                ResolutionTargetInterval = rulePoco.ResolutionTargetValue is null
                    ? IntervalDuration.FromMinutes(rulePoco.ResolutionTargetMinutes)?.Interval ??
                      rulePoco.ResolutionTargetInterval ?? "d"
                    : rulePoco.ResolutionTargetInterval,
                ResolutionTargetValue = rulePoco.ResolutionTargetValue ??
                                        IntervalDuration.FromMinutes(rulePoco.ResolutionTargetMinutes)?.Value,
                RiskKappa = rulePoco.RiskKappa,
                RiskRho = rulePoco.RiskRho,
                RiskPriorStrength = rulePoco.RiskPriorStrength,
                RiskBaseRatePrior = rulePoco.RiskBaseRatePrior,
                RiskDeadlineLaneDays = rulePoco.RiskDeadlineLaneDays,
                RiskDeadlineLaneInterval = rulePoco.RiskDeadlineLaneValue is null
                    ? IntervalDuration.FromDays(rulePoco.RiskDeadlineLaneDays)?.Interval ??
                      rulePoco.RiskDeadlineLaneInterval ?? "d"
                    : rulePoco.RiskDeadlineLaneInterval,
                RiskDeadlineLaneValue = rulePoco.RiskDeadlineLaneValue ??
                                        IntervalDuration.FromDays(rulePoco.RiskDeadlineLaneDays)?.Value,
                RiskKeyHistoryHalfLifeDays = rulePoco.RiskKeyHistoryHalfLifeDays,
                RiskKeyHistoryHalfLifeInterval = rulePoco.RiskKeyHistoryHalfLifeValue is null
                    ? IntervalDuration.FromFractionalDays(rulePoco.RiskKeyHistoryHalfLifeDays)?.Interval ??
                      rulePoco.RiskKeyHistoryHalfLifeInterval ?? "d"
                    : rulePoco.RiskKeyHistoryHalfLifeInterval,
                RiskKeyHistoryHalfLifeValue = rulePoco.RiskKeyHistoryHalfLifeValue ??
                                              IntervalDuration.FromFractionalDays(rulePoco.RiskKeyHistoryHalfLifeDays)
                                                  ?.Value,
                RiskImpactWeights = rulePoco.RiskImpactWeights,
                RiskMoneyBands = rulePoco.RiskMoneyBands,
                RiskQaSampleRate = rulePoco.RiskQaSampleRate,
                DailyGoal = rulePoco.DailyGoal,
                EnableNarrative = rulePoco.EnableNarrative == 1,
                EntityAnalysisModelId = rulePoco.EntityAnalysisModelId.GetValueOrDefault(),
                Guid = rulePoco.Guid,
                CreatedDate = ToOffset(rulePoco.CreatedDate),
                CreatedUser = rulePoco.CreatedUser,
                UpdatedUser = rulePoco.UpdatedUser,
                UpdatedDate = ToOffset(rulePoco.UpdatedDate),
                Version = rulePoco.Version.GetValueOrDefault(),
                DeletedUser = rulePoco.DeletedUser,
                DeletedDate = ToOffset(rulePoco.DeletedDate)
            };

        public static List<CaseWorkflowDto> ToDto(IEnumerable<RulePoco> source) =>
            [.. source.Select(rulePoco => ToDto(rulePoco))];

        public static RulePoco ToPoco(CaseWorkflowDto caseWorkflowDto) => new()
        {
            Version = caseWorkflowDto.Version,
            Id = caseWorkflowDto.Id,
            Name = caseWorkflowDto.Name,
            Description = caseWorkflowDto.Description,
            Active = (byte)(caseWorkflowDto.Active ? 1 : 0),
            Locked = (byte)(caseWorkflowDto.Locked ? 1 : 0),
            EnableVisualisation = (byte)(caseWorkflowDto.EnableVisualisation ? 1 : 0),
            VisualisationRegistryGuid = caseWorkflowDto.VisualisationRegistryGuid,
            EnableGraph = (byte)(caseWorkflowDto.EnableGraph ? 1 : 0),
            GraphRegistryGuid = caseWorkflowDto.GraphRegistryGuid,
            ValueField = string.IsNullOrWhiteSpace(caseWorkflowDto.ValueField)
                ? null
                : caseWorkflowDto.ValueField.Trim(),
            TypologySeverityId = (byte)caseWorkflowDto.TypologySeverityId,
            FirstViewTargetMinutes = IntervalDuration.WholeMinutes(caseWorkflowDto.FirstViewTargetInterval,
                caseWorkflowDto.FirstViewTargetValue),
            FirstViewTargetInterval = caseWorkflowDto.FirstViewTargetInterval,
            FirstViewTargetValue = caseWorkflowDto.FirstViewTargetValue,
            OwnershipTargetMinutes = IntervalDuration.WholeMinutes(caseWorkflowDto.OwnershipTargetInterval,
                caseWorkflowDto.OwnershipTargetValue),
            OwnershipTargetInterval = caseWorkflowDto.OwnershipTargetInterval,
            OwnershipTargetValue = caseWorkflowDto.OwnershipTargetValue,
            ResolutionTargetMinutes = IntervalDuration.WholeMinutes(caseWorkflowDto.ResolutionTargetInterval,
                caseWorkflowDto.ResolutionTargetValue),
            ResolutionTargetInterval = caseWorkflowDto.ResolutionTargetInterval,
            ResolutionTargetValue = caseWorkflowDto.ResolutionTargetValue,
            RiskKappa = caseWorkflowDto.RiskKappa,
            RiskRho = caseWorkflowDto.RiskRho,
            RiskPriorStrength = caseWorkflowDto.RiskPriorStrength,
            RiskBaseRatePrior = caseWorkflowDto.RiskBaseRatePrior,
            RiskDeadlineLaneDays = IntervalDuration.WholeDays(caseWorkflowDto.RiskDeadlineLaneInterval,
                caseWorkflowDto.RiskDeadlineLaneValue),
            RiskDeadlineLaneInterval = caseWorkflowDto.RiskDeadlineLaneInterval,
            RiskDeadlineLaneValue = caseWorkflowDto.RiskDeadlineLaneValue,
            RiskKeyHistoryHalfLifeDays = IntervalDuration.Days(caseWorkflowDto.RiskKeyHistoryHalfLifeInterval,
                caseWorkflowDto.RiskKeyHistoryHalfLifeValue),
            RiskKeyHistoryHalfLifeInterval = caseWorkflowDto.RiskKeyHistoryHalfLifeInterval,
            RiskKeyHistoryHalfLifeValue = caseWorkflowDto.RiskKeyHistoryHalfLifeValue,
            RiskImpactWeights = Clean(caseWorkflowDto.RiskImpactWeights),
            RiskMoneyBands = Clean(caseWorkflowDto.RiskMoneyBands),
            RiskQaSampleRate = caseWorkflowDto.RiskQaSampleRate,
            DailyGoal = caseWorkflowDto.DailyGoal,
            EnableNarrative = (byte)(caseWorkflowDto.EnableNarrative ? 1 : 0),
            EntityAnalysisModelId = caseWorkflowDto.EntityAnalysisModelId
        };

        private static string? Clean(string? list) => string.IsNullOrWhiteSpace(list)
            ? null
            : string.Join(",", list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        private static DateTimeOffset? ToOffset(DateTime? value) =>
            value.HasValue
                ? new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc))
                : null;
    }
}