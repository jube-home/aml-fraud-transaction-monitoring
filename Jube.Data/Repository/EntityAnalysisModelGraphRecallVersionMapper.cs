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

    internal static class EntityAnalysisModelGraphRecallVersionMapper
    {
        public static EntityAnalysisModelGraphRecallVersion ToVersion(EntityAnalysisModelGraphRecall source)
        {
            return new EntityAnalysisModelGraphRecallVersion
            {
                Id = source.Id,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                Name = source.Name,
                RequestXPathName = source.RequestXPathName,
                NodeKey = source.NodeKey,
                GraphRegistryGuid = source.GraphRegistryGuid,
                CounterpartName = source.CounterpartName,
                ResponsePayload = source.ResponsePayload,
                ReportTable = source.ReportTable,
                Active = source.Active,
                Locked = source.Locked,
                Version = source.Version,
                Guid = source.Guid,
                CreatedDate = source.CreatedDate,
                CreatedUser = source.CreatedUser,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser,
                Deleted = source.Deleted,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                Description = source.Description
            };
        }

        public static EntityAnalysisModelGraphRecall ToEntity(EntityAnalysisModelGraphRecallVersion version)
        {
            return new EntityAnalysisModelGraphRecall
            {
                EntityAnalysisModelId = version.EntityAnalysisModelId,
                Name = version.Name,
                RequestXPathName = version.RequestXPathName,
                NodeKey = version.NodeKey,
                GraphRegistryGuid = version.GraphRegistryGuid,
                CounterpartName = version.CounterpartName,
                ResponsePayload = version.ResponsePayload,
                ReportTable = version.ReportTable,
                Active = version.Active,
                Locked = version.Locked,
                Version = version.Version,
                Guid = version.Guid,
                CreatedDate = version.CreatedDate,
                CreatedUser = version.CreatedUser,
                UpdatedDate = version.UpdatedDate,
                UpdatedUser = version.UpdatedUser,
                Deleted = version.Deleted,
                DeletedDate = version.DeletedDate,
                DeletedUser = version.DeletedUser,
                Description = version.Description
            };
        }
    }
}
