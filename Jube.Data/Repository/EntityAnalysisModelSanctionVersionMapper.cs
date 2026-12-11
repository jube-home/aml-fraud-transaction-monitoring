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

    internal static class EntityAnalysisModelSanctionVersionMapper
    {
        public static EntityAnalysisModelSanctionVersion ToVersion(EntityAnalysisModelSanction source)
        {
            return new EntityAnalysisModelSanctionVersion
            {
                Id = source.Id,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                MultipartStringDataName = source.MultipartStringDataName,
                Distance = source.Distance,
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
                CacheValue = source.CacheValue,
                CacheInterval = source.CacheInterval,
                Guid = source.Guid,
                AggregationTypeId = source.AggregationTypeId,
                MaxDistanceRatio = source.MaxDistanceRatio,
                MaxCoverageRatio = source.MaxCoverageRatio,
                MatchAlgorithmId = source.MatchAlgorithmId,
                MinimumSimilarity = source.MinimumSimilarity,
                Transliterate = source.Transliterate,
                Description = source.Description,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser
            };
        }

        public static EntityAnalysisModelSanction ToEntity(EntityAnalysisModelSanctionVersion version)
        {
            return new EntityAnalysisModelSanction
            {
                EntityAnalysisModelId = version.EntityAnalysisModelId,
                MultipartStringDataName = version.MultipartStringDataName,
                Distance = version.Distance,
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
                CacheValue = version.CacheValue,
                CacheInterval = version.CacheInterval,
                Guid = version.Guid,
                AggregationTypeId = version.AggregationTypeId,
                MaxDistanceRatio = version.MaxDistanceRatio,
                MaxCoverageRatio = version.MaxCoverageRatio,
                MatchAlgorithmId = version.MatchAlgorithmId,
                MinimumSimilarity = version.MinimumSimilarity,
                Transliterate = version.Transliterate,
                Description = version.Description,
                UpdatedDate = version.UpdatedDate,
                UpdatedUser = version.UpdatedUser
            };
        }
    }
}
