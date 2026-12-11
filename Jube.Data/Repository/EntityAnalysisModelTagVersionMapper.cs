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

    internal static class EntityAnalysisModelTagVersionMapper
    {
        public static EntityAnalysisModelTagVersion ToVersion(EntityAnalysisModelTag source)
        {
            return new EntityAnalysisModelTagVersion
            {
                Id = source.Id,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                Name = source.Name,
                Locked = source.Locked,
                Active = source.Active,
                ResponsePayload = source.ResponsePayload,
                ReportTable = source.ReportTable,
                CreatedDate = source.CreatedDate,
                CreatedUser = source.CreatedUser,
                Deleted = source.Deleted,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                Version = source.Version,
                InheritedId = source.InheritedId,
                Guid = source.Guid,
                Description = source.Description,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser
            };
        }

        public static EntityAnalysisModelTag ToEntity(EntityAnalysisModelTagVersion version)
        {
            return new EntityAnalysisModelTag
            {
                EntityAnalysisModelId = version.EntityAnalysisModelId,
                Name = version.Name,
                Locked = version.Locked,
                Active = version.Active,
                ResponsePayload = version.ResponsePayload,
                ReportTable = version.ReportTable,
                CreatedDate = version.CreatedDate,
                CreatedUser = version.CreatedUser,
                Deleted = version.Deleted,
                DeletedDate = version.DeletedDate,
                DeletedUser = version.DeletedUser,
                Version = version.Version,
                InheritedId = version.InheritedId,
                Guid = version.Guid,
                Description = version.Description,
                UpdatedDate = version.UpdatedDate,
                UpdatedUser = version.UpdatedUser
            };
        }
    }
}
