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

    internal static class EntityAnalysisModelDictionaryKvpVersionMapper
    {
        public static EntityAnalysisModelDictionaryKvpVersion ToVersion(EntityAnalysisModelDictionaryKvp source)
        {
            return new EntityAnalysisModelDictionaryKvpVersion
            {
                Id = source.Id,
                EntityAnalysisModelDictionaryId = source.EntityAnalysisModelDictionaryId,
                KvpKey = source.KvpKey,
                KvpValue = source.KvpValue,
                CreatedDate = source.CreatedDate,
                CreatedUser = source.CreatedUser,
                Deleted = source.Deleted,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                InheritedId = source.InheritedId,
                Version = source.Version,
                Guid = source.Guid,
                DeleteExpiryDate = source.DeleteExpiryDate,
                Active = source.Active,
                Locked = source.Locked,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser
            };
        }

        public static EntityAnalysisModelDictionaryKvp ToEntity(EntityAnalysisModelDictionaryKvpVersion version)
        {
            return new EntityAnalysisModelDictionaryKvp
            {
                EntityAnalysisModelDictionaryId = version.EntityAnalysisModelDictionaryId,
                KvpKey = version.KvpKey,
                KvpValue = version.KvpValue,
                CreatedDate = version.CreatedDate,
                CreatedUser = version.CreatedUser,
                Deleted = version.Deleted,
                DeletedDate = version.DeletedDate,
                DeletedUser = version.DeletedUser,
                InheritedId = version.InheritedId,
                Version = version.Version,
                Guid = version.Guid,
                DeleteExpiryDate = version.DeleteExpiryDate,
                Active = version.Active,
                Locked = version.Locked,
                UpdatedDate = version.UpdatedDate,
                UpdatedUser = version.UpdatedUser
            };
        }
    }
}
