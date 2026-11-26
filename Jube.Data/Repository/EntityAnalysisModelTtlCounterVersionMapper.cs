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

    internal static class EntityAnalysisModelTtlCounterVersionMapper
    {
        public static EntityAnalysisModelTtlCounterVersion ToVersion(EntityAnalysisModelTtlCounter source)
        {
            return new EntityAnalysisModelTtlCounterVersion
            {
                Id = source.Id,
                Name = source.Name,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                Active = source.Active,
                Locked = source.Locked,
                CreatedDate = source.CreatedDate,
                CreatedUser = source.CreatedUser,
                Version = source.Version,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                Deleted = source.Deleted,
                TtlCounterInterval = source.TtlCounterInterval,
                TtlCounterValue = source.TtlCounterValue,
                ResponsePayload = source.ResponsePayload,
                ReportTable = source.ReportTable,
                TtlCounterDataName = source.TtlCounterDataName,
                OnlineAggregation = source.OnlineAggregation,
                EnableLiveForever = source.EnableLiveForever,
                EnableSum = source.EnableSum,
                ResolutionInterval = source.ResolutionInterval,
                TtlCounterDataValue = source.TtlCounterDataValue,
                Description = source.Description
            };
        }

        public static EntityAnalysisModelTtlCounter ToEntity(EntityAnalysisModelTtlCounterVersion version)
        {
            return new EntityAnalysisModelTtlCounter
            {
                Name = version.Name,
                EntityAnalysisModelId = version.EntityAnalysisModelId,
                Active = version.Active,
                Locked = version.Locked,
                CreatedDate = version.CreatedDate,
                CreatedUser = version.CreatedUser,
                Version = version.Version,
                DeletedDate = version.DeletedDate,
                DeletedUser = version.DeletedUser,
                Deleted = version.Deleted,
                TtlCounterInterval = version.TtlCounterInterval,
                TtlCounterValue = version.TtlCounterValue,
                ResponsePayload = version.ResponsePayload,
                ReportTable = version.ReportTable,
                TtlCounterDataName = version.TtlCounterDataName,
                OnlineAggregation = version.OnlineAggregation,
                EnableLiveForever = version.EnableLiveForever,
                EnableSum = version.EnableSum,
                ResolutionInterval = version.ResolutionInterval,
                TtlCounterDataValue = version.TtlCounterDataValue,
                Description = version.Description
            };
        }
    }
}
