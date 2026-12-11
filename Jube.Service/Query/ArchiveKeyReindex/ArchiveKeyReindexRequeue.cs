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

using ArchiveKeyReindexRow = Jube.Data.Poco.ArchiveKeyReindex;
using Jube.Dto.Options;
using Jube.Engine.Integrity.Models;

namespace Jube.Service.Query.ArchiveKeyReindex
{
    public static class ArchiveKeyReindexRequeue
    {
        public static void Apply(ArchiveKeyReindexRow row, ArchiveKeyReindexStatus status,
            ArchiveKeyReindexRequestKind kind, string user, DateTime now, DateTime? eligibleDate)
        {
            row.StatusId = (short)status;
            row.RequestKindId = (short)kind;
            row.RequestedDate = now;
            row.RequestedUser = user;
            row.EligibleDate = eligibleDate;
            row.StartedDate = null;
            row.CompletedDate = null;
            row.HeartbeatDate = null;
            row.ClaimedBy = null;
            row.ErrorCode = null;
            row.HighWaterMarkId = 0;
            row.LastArchiveId = 0;
            row.Scanned = 0;
            row.WithValue = 0;
            row.Inserted = 0;
            row.Updated = 0;
            row.CastFailed = 0;
            row.SampleCompared = 0;
            row.SampleMismatched = 0;
        }

        public static void ApplyDefinition(ArchiveKeyReindexRow row, EngineArchiveKey declared)
        {
            row.Key = declared.Key;
            row.ProcessingTypeId = (short)declared.ProcessingTypeId;
            row.ValueColumnId = (short)declared.ValueColumnId;
            row.DataTypeId = (short)declared.DataTypeId;
            row.ExtractionId = (short)declared.ExtractionId;
            row.JsonPath = [.. declared.JsonPath];
        }

        public static bool SameDefinition(ArchiveKeyReindexRow row, EngineArchiveKey declared)
        {
            return row.Key == declared.Key
                   && row.ProcessingTypeId == declared.ProcessingTypeId
                   && row.ValueColumnId == declared.ValueColumnId
                   && row.DataTypeId == declared.DataTypeId
                   && row.ExtractionId == declared.ExtractionId
                   && row.JsonPath != null
                   && row.JsonPath.SequenceEqual(declared.JsonPath);
        }
    }
}
