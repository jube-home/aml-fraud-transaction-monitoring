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

    internal static class EntityAnalysisModelGatewayRuleVersionMapper
    {
        public static EntityAnalysisModelGatewayRuleVersion ToVersion(EntityAnalysisModelGatewayRule source)
        {
            return new EntityAnalysisModelGatewayRuleVersion
            {
                Id = source.Id,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                Priority = source.Priority,
                BuilderRuleScript = source.BuilderRuleScript,
                Json = source.Json,
                Name = source.Name,
                CreatedDate = source.CreatedDate,
                MaxResponseElevation = source.MaxResponseElevation,
                Active = source.Active,
                Version = source.Version,
                CreatedUser = source.CreatedUser,
                Deleted = source.Deleted,
                DeletedUser = source.DeletedUser,
                InheritedId = source.InheritedId,
                DeletedDate = source.DeletedDate,
                Locked = source.Locked,
                ActivationCounter = source.ActivationCounter.HasValue ? (int)source.ActivationCounter.Value : null,
                ActivationCounterDate = source.ActivationCounterDate,
                CoderRuleScript = source.CoderRuleScript,
                RuleScriptTypeId = source.RuleScriptTypeId,
                GatewaySample = source.GatewaySample,
                Guid = source.Guid,
                EvaluationCounter = source.EvaluationCounter,
                Description = source.Description,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser
            };
        }

        public static EntityAnalysisModelGatewayRule ToEntity(EntityAnalysisModelGatewayRuleVersion version)
        {
            return new EntityAnalysisModelGatewayRule
            {
                EntityAnalysisModelId = version.EntityAnalysisModelId,
                Priority = version.Priority,
                BuilderRuleScript = version.BuilderRuleScript,
                Json = version.Json,
                Name = version.Name,
                CreatedDate = version.CreatedDate,
                MaxResponseElevation = version.MaxResponseElevation,
                Active = version.Active,
                Version = version.Version,
                CreatedUser = version.CreatedUser,
                Deleted = version.Deleted,
                DeletedUser = version.DeletedUser,
                InheritedId = version.InheritedId,
                DeletedDate = version.DeletedDate,
                Locked = version.Locked,
                ActivationCounter = version.ActivationCounter.HasValue ? version.ActivationCounter.Value : null,
                ActivationCounterDate = version.ActivationCounterDate,
                CoderRuleScript = version.CoderRuleScript,
                RuleScriptTypeId = version.RuleScriptTypeId,
                GatewaySample = version.GatewaySample,
                Guid = version.Guid,
                EvaluationCounter = version.EvaluationCounter,
                Description = version.Description,
                UpdatedDate = version.UpdatedDate,
                UpdatedUser = version.UpdatedUser
            };
        }
    }
}
