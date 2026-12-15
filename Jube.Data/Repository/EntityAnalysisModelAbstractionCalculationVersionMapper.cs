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

    internal static class EntityAnalysisModelAbstractionCalculationVersionMapper
    {
        public static EntityAnalysisModelAbstractionCalculationVersion ToVersion(
            EntityAnalysisModelAbstractionCalculation source)
        {
            return new EntityAnalysisModelAbstractionCalculationVersion
            {
                Id = source.Id,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                Name = source.Name,
                Locked = source.Locked,
                Active = source.Active,
                CreatedDate = source.CreatedDate,
                CreatedUser = source.CreatedUser,
                Deleted = source.Deleted,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                Version = source.Version,
                InheritedId = source.InheritedId,
                ResponsePayload = source.ResponsePayload,
                ReportTable = source.ReportTable,
                FunctionScript = source.FunctionScript,
                Guid = source.Guid,
                Description = source.Description,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser
            };
        }

        public static EntityAnalysisModelAbstractionCalculation ToEntity(
            EntityAnalysisModelAbstractionCalculationVersion version)
        {
            return new EntityAnalysisModelAbstractionCalculation
            {
                EntityAnalysisModelId = version.EntityAnalysisModelId,
                Name = version.Name,
                Locked = version.Locked,
                Active = version.Active,
                CreatedDate = version.CreatedDate,
                CreatedUser = version.CreatedUser,
                Deleted = version.Deleted,
                DeletedDate = version.DeletedDate,
                DeletedUser = version.DeletedUser,
                Version = version.Version,
                InheritedId = version.InheritedId,
                ResponsePayload = version.ResponsePayload,
                ReportTable = version.ReportTable,
                FunctionScript = version.FunctionScript,
                Guid = version.Guid,
                Description = version.Description,
                UpdatedDate = version.UpdatedDate,
                UpdatedUser = version.UpdatedUser
            };
        }
    }
}