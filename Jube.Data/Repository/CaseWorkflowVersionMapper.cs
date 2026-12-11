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

namespace Jube.Data.Repository
{
    using Poco;

    internal static class CaseWorkflowVersionMapper
    {
        public static CaseWorkflowVersion ToVersion(CaseWorkflow source)
        {
            return new CaseWorkflowVersion
            {
                Id = source.Id,
                Name = source.Name,
                TenantRegistryId = source.TenantRegistryId,
                CaseStatusId = source.CaseStatusId,
                Active = source.Active,
                Locked = source.Locked,
                CreatedDate = source.CreatedDate,
                CreatedUser = source.CreatedUser,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser,
                Deleted = source.Deleted,
                DeletedUser = source.DeletedUser,
                DeletedDate = source.DeletedDate,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                EnableVisualisation = source.EnableVisualisation,
                Version = source.Version,
                ValueField = source.ValueField,
                TypologySeverityId = source.TypologySeverityId,
                FirstViewTargetMinutes = source.FirstViewTargetMinutes,
                FirstViewTargetInterval = source.FirstViewTargetInterval,
                FirstViewTargetValue = source.FirstViewTargetValue,
                OwnershipTargetMinutes = source.OwnershipTargetMinutes,
                OwnershipTargetInterval = source.OwnershipTargetInterval,
                OwnershipTargetValue = source.OwnershipTargetValue,
                ResolutionTargetMinutes = source.ResolutionTargetMinutes,
                ResolutionTargetInterval = source.ResolutionTargetInterval,
                ResolutionTargetValue = source.ResolutionTargetValue,
                RiskKappa = source.RiskKappa,
                RiskRho = source.RiskRho,
                RiskPriorStrength = source.RiskPriorStrength,
                RiskBaseRatePrior = source.RiskBaseRatePrior,
                RiskDeadlineLaneDays = source.RiskDeadlineLaneDays,
                RiskDeadlineLaneInterval = source.RiskDeadlineLaneInterval,
                RiskDeadlineLaneValue = source.RiskDeadlineLaneValue,
                RiskKeyHistoryHalfLifeDays = source.RiskKeyHistoryHalfLifeDays,
                RiskKeyHistoryHalfLifeInterval = source.RiskKeyHistoryHalfLifeInterval,
                RiskKeyHistoryHalfLifeValue = source.RiskKeyHistoryHalfLifeValue,
                RiskImpactWeights = source.RiskImpactWeights,
                RiskMoneyBands = source.RiskMoneyBands,
                RiskQaSampleRate = source.RiskQaSampleRate,
                DailyGoal = source.DailyGoal,
                EnableNarrative = source.EnableNarrative,
                GraphRegistryGuid = source.GraphRegistryGuid,
                EnableGraph = source.EnableGraph,
                Description = source.Description,
                VisualisationRegistryGuid = source.VisualisationRegistryGuid,
                Guid = source.Guid,
                InheritedId = source.InheritedId
            };
        }
    }
}
