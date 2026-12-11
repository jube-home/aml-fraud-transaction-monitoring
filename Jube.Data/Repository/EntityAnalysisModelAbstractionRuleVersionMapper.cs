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

    internal static class EntityAnalysisModelAbstractionRuleVersionMapper
    {
        public static EntityAnalysisModelAbstractionRuleVersion ToVersion(EntityAnalysisModelAbstractionRule source)
        {
            return new EntityAnalysisModelAbstractionRuleVersion
            {
                Id = source.Id,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                BuilderRuleScript = source.BuilderRuleScript,
                Name = source.Name,
                SearchKey = source.SearchKey,
                SearchFunctionTypeId = source.SearchFunctionTypeId,
                CreatedDate = source.CreatedDate,
                SearchInterval = source.SearchInterval,
                SearchFunctionKey = source.SearchFunctionKey,
                Json = source.Json,
                Active = source.Active,
                Locked = source.Locked,
                SearchValue = source.SearchValue,
                Search = source.Search,
                CreatedUser = source.CreatedUser,
                InheritedId = source.InheritedId,
                Version = source.Version,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                Deleted = source.Deleted,
                ResponsePayload = source.ResponsePayload,
                ReportTable = source.ReportTable,
                Offset = source.Offset,
                OffsetTypeId = source.OffsetTypeId,
                OffsetValue = source.OffsetValue,
                CoderRuleScript = source.CoderRuleScript,
                RuleScriptTypeId = source.RuleScriptTypeId,
                Guid = source.Guid,
                IterationOrderId = source.IterationOrderId,
                SearchFunctionParameters = source.SearchFunctionParameters,
                Description = source.Description,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser
            };
        }

        public static EntityAnalysisModelAbstractionRule ToEntity(EntityAnalysisModelAbstractionRuleVersion version)
        {
            return new EntityAnalysisModelAbstractionRule
            {
                EntityAnalysisModelId = version.EntityAnalysisModelId,
                BuilderRuleScript = version.BuilderRuleScript,
                Name = version.Name,
                SearchKey = version.SearchKey,
                SearchFunctionTypeId = version.SearchFunctionTypeId,
                CreatedDate = version.CreatedDate,
                SearchInterval = version.SearchInterval,
                SearchFunctionKey = version.SearchFunctionKey,
                Json = version.Json,
                Active = version.Active,
                Locked = version.Locked,
                SearchValue = version.SearchValue,
                Search = version.Search,
                CreatedUser = version.CreatedUser,
                InheritedId = version.InheritedId,
                Version = version.Version,
                DeletedDate = version.DeletedDate,
                DeletedUser = version.DeletedUser,
                Deleted = version.Deleted,
                ResponsePayload = version.ResponsePayload,
                ReportTable = version.ReportTable,
                Offset = version.Offset,
                OffsetTypeId = version.OffsetTypeId,
                OffsetValue = version.OffsetValue,
                CoderRuleScript = version.CoderRuleScript,
                RuleScriptTypeId = version.RuleScriptTypeId,
                Guid = version.Guid,
                IterationOrderId = version.IterationOrderId,
                SearchFunctionParameters = version.SearchFunctionParameters,
                Description = version.Description,
                UpdatedDate = version.UpdatedDate,
                UpdatedUser = version.UpdatedUser
            };
        }
    }
}
