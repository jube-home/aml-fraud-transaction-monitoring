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

    internal static class EntityAnalysisModelHoldDecisionVersionMapper
    {
        public static EntityAnalysisModelHoldDecisionVersion ToVersion(EntityAnalysisModelHoldDecision source)
        {
            return new EntityAnalysisModelHoldDecisionVersion
            {
                Id = source.Id,
                Guid = source.Guid,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                EntityAnalysisModelInstanceEntryGuid = source.EntityAnalysisModelInstanceEntryGuid,
                EntryKeyValue = source.EntryKeyValue,
                ActionId = source.ActionId,
                Reason = source.Reason,
                RangeName = source.RangeName,
                Elevation = source.Elevation,
                CreatedDate = source.CreatedDate,
                CreatedUser = source.CreatedUser,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser,
                Deleted = source.Deleted,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                Version = source.Version
            };
        }

        public static EntityAnalysisModelHoldDecision ToEntity(EntityAnalysisModelHoldDecisionVersion version)
        {
            return new EntityAnalysisModelHoldDecision
            {
                Guid = version.Guid,
                EntityAnalysisModelId = version.EntityAnalysisModelId,
                EntityAnalysisModelInstanceEntryGuid = version.EntityAnalysisModelInstanceEntryGuid,
                EntryKeyValue = version.EntryKeyValue,
                ActionId = version.ActionId,
                Reason = version.Reason,
                RangeName = version.RangeName,
                Elevation = version.Elevation,
                CreatedDate = version.CreatedDate,
                CreatedUser = version.CreatedUser,
                UpdatedDate = version.UpdatedDate,
                UpdatedUser = version.UpdatedUser,
                Deleted = version.Deleted,
                DeletedDate = version.DeletedDate,
                DeletedUser = version.DeletedUser,
                Version = version.Version
            };
        }
    }
}
