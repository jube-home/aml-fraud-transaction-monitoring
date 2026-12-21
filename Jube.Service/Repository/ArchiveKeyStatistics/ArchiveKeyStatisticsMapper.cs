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

using Jube.Data.Query.GetArchiveKeyIndexStatisticsQuery;
using Jube.Data.Query.GetArchiveKeyKeyEstimateQuery;
using Jube.Data.Query.GetArchiveKeyReindexListQuery;
using Jube.Data.Query.GetArchiveKeyTableStatisticsQuery;
using Jube.Dto.Repository.ArchiveKeyStatistics;

namespace Jube.Service.Repository.ArchiveKeyStatistics
{
    internal static class ArchiveKeyStatisticsMapper
    {
        internal static ArchiveKeyStatisticsTableStatisticsDto ToDto(GetArchiveKeyTableStatisticsQueryDto model)
        {
            var tuples = model.LiveTuples + model.DeadTuples;

            return new ArchiveKeyStatisticsTableStatisticsDto
            {
                TableName = model.TableName,
                EstimatedRows = model.EstimatedRows,
                TableSizeBytes = model.TableSizeBytes,
                TotalSizeBytes = model.TotalSizeBytes,
                DeadTupleRatio = tuples > 0 ? Math.Round(model.DeadTuples / (double)tuples, 4) : 0,
                LastVacuumDate = model.LastVacuumDate,
                LastAnalyseDate = model.LastAnalyseDate
            };
        }

        internal static ArchiveKeyStatisticsIndexStatisticsDto ToDto(GetArchiveKeyIndexStatisticsQueryDto model)
        {
            return new ArchiveKeyStatisticsIndexStatisticsDto
            {
                IndexName = model.IndexName,
                IndexSizeBytes = model.IndexSizeBytes,
                IndexScans = model.IndexScans,
                IsUnique = model.IsUnique,
                IsValid = model.IsValid,
                Predicate = model.Predicate,
                Definition = model.Definition
            };
        }

        internal static ArchiveKeyStatisticsKeyEstimateDto ToDto(GetArchiveKeyKeyEstimateQueryDto model)
        {
            return new ArchiveKeyStatisticsKeyEstimateDto
            {
                Key = model.Key,
                Frequency = model.Frequency,
                EstimatedRows = Math.Round(model.EstimatedRows)
            };
        }

        internal static ArchiveKeyStatisticsFieldCountersDto ToDto(GetArchiveKeyReindexListQueryDto model)
        {
            return new ArchiveKeyStatisticsFieldCountersDto
            {
                Guid = model.Row.Guid,
                TenantName = model.TenantName,
                EntityAnalysisModelName = model.EntityAnalysisModelName,
                Key = model.Row.Key,
                StatusId = model.Row.StatusId,
                HighWaterMarkId = model.Row.HighWaterMarkId,
                CompletedDate = model.Row.CompletedDate,
                Scanned = model.Row.Scanned,
                WithValue = model.Row.WithValue,
                Inserted = model.Row.Inserted,
                Updated = model.Row.Updated,
                CastFailed = model.Row.CastFailed,
                SampleCompared = model.Row.SampleCompared,
                SampleMismatched = model.Row.SampleMismatched
            };
        }
    }
}