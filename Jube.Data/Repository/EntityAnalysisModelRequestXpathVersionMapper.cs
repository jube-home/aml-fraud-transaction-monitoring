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

    internal static class EntityAnalysisModelRequestXpathVersionMapper
    {
        public static EntityAnalysisModelRequestXpathVersion ToVersion(EntityAnalysisModelRequestXpath source)
        {
            return new EntityAnalysisModelRequestXpathVersion
            {
                Id = source.Id,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                Name = source.Name,
                DataTypeId = source.DataTypeId,
                XPath = source.XPath,
                Active = source.Active,
                Locked = source.Locked,
                SearchKey = source.SearchKey,
                CreatedDate = source.CreatedDate,
                CreatedUser = source.CreatedUser,
                InheritedId = source.InheritedId,
                Version = source.Version,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                Deleted = source.Deleted,
                SearchKeyCache = source.SearchKeyCache,
                SearchKeyCacheInterval = source.SearchKeyCacheInterval,
                SearchKeyCacheValue = source.SearchKeyCacheValue,
                ResponsePayload = source.ResponsePayload,
                SearchKeyTtlInterval = source.SearchKeyTtlInterval,
                SearchKeyTtlIntervalValue = source.SearchKeyTtlIntervalValue,
                SearchKeyCacheTtlInterval = source.SearchKeyCacheTtlInterval,
                SearchKeyCacheTtlValue = source.SearchKeyCacheTtlValue,
                SearchKeyCacheFetchLimit = source.SearchKeyCacheFetchLimit,
                ReportTable = source.ReportTable,
                SearchKeyCacheSample = source.SearchKeyCacheSample,
                EnableOverride = source.EnableOverride,
                DefaultValue = source.DefaultValue,
                SearchKeyFetchLimit = source.SearchKeyFetchLimit,
                Guid = source.Guid,
                Cache = source.Cache,
                CacheIndexId = source.CacheIndexId,
                EncryptionId = source.EncryptionId,
                Description = source.Description,
                PayloadLocationTypeId = source.PayloadLocationTypeId,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser
            };
        }

        public static EntityAnalysisModelRequestXpath ToEntity(EntityAnalysisModelRequestXpathVersion version)
        {
            return new EntityAnalysisModelRequestXpath
            {
                EntityAnalysisModelId = version.EntityAnalysisModelId,
                Name = version.Name,
                DataTypeId = version.DataTypeId,
                XPath = version.XPath,
                Active = version.Active,
                Locked = version.Locked,
                SearchKey = version.SearchKey,
                CreatedDate = version.CreatedDate,
                CreatedUser = version.CreatedUser,
                InheritedId = version.InheritedId,
                Version = version.Version,
                DeletedDate = version.DeletedDate,
                DeletedUser = version.DeletedUser,
                Deleted = version.Deleted,
                SearchKeyCache = version.SearchKeyCache,
                SearchKeyCacheInterval = version.SearchKeyCacheInterval,
                SearchKeyCacheValue = version.SearchKeyCacheValue,
                ResponsePayload = version.ResponsePayload,
                SearchKeyTtlInterval = version.SearchKeyTtlInterval,
                SearchKeyTtlIntervalValue = version.SearchKeyTtlIntervalValue,
                SearchKeyCacheTtlInterval = version.SearchKeyCacheTtlInterval,
                SearchKeyCacheTtlValue = version.SearchKeyCacheTtlValue,
                SearchKeyCacheFetchLimit = version.SearchKeyCacheFetchLimit,
                ReportTable = version.ReportTable,
                SearchKeyCacheSample = version.SearchKeyCacheSample,
                EnableOverride = version.EnableOverride,
                DefaultValue = version.DefaultValue,
                SearchKeyFetchLimit = version.SearchKeyFetchLimit,
                Guid = version.Guid,
                Cache = version.Cache,
                CacheIndexId = version.CacheIndexId,
                EncryptionId = version.EncryptionId,
                Description = version.Description,
                PayloadLocationTypeId = version.PayloadLocationTypeId,
                UpdatedDate = version.UpdatedDate,
                UpdatedUser = version.UpdatedUser
            };
        }
    }
}
