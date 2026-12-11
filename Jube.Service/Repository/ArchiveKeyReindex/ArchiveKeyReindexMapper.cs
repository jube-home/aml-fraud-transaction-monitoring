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

using Jube.Data.Query.GetArchiveKeyReindexListQuery;
using Jube.Dto.Options;
using Jube.Dto.Repository.ArchiveKeyReindex;
using Jube.Resources;
using Jube.Service.Query.ArchiveKeyReindex;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ArchiveKeyReindex
{
    internal sealed class ArchiveKeyReindexMapper(IStringLocalizer strings)
    {
        internal ArchiveKeyReindexDto ToDto(GetArchiveKeyReindexListQueryDto model)
        {
            var row = model.Row;
            var status = (ArchiveKeyReindexStatus)row.StatusId;
            var percent = Percent(row.StatusId, row.LastArchiveId, row.HighWaterMarkId);
            var continuing = status == ArchiveKeyReindexStatus.Running && row.ClaimedBy is null;
            var errorMessage = status == ArchiveKeyReindexStatus.Failed ? ErrorMessage(row.ErrorCode) : null;

            return new ArchiveKeyReindexDto
            {
                Guid = row.Guid,
                EntityAnalysisModelGuid = model.EntityAnalysisModelGuid,
                EntityAnalysisModelName = model.EntityAnalysisModelName,
                TenantName = model.TenantName,
                SourceKindId = row.SourceKindId,
                SourceGuid = row.SourceGuid,
                Key = row.Key,
                StatusId = row.StatusId,
                StatusPhrase = StatusPhrase(row.StatusId, percent, continuing, row.CompletedDate, errorMessage),
                RequestKindId = row.RequestKindId,
                RequestedDate = row.RequestedDate,
                RequestedUser = row.RequestedUser,
                EligibleDate = row.EligibleDate,
                StartedDate = row.StartedDate,
                CompletedDate = row.CompletedDate,
                HeartbeatDate = row.HeartbeatDate,
                Continuing = continuing,
                RunCount = row.RunCount,
                ErrorCode = row.ErrorCode,
                ErrorMessage = errorMessage,
                HighWaterMarkId = row.HighWaterMarkId,
                LastArchiveId = row.LastArchiveId,
                Percent = percent,
                Scanned = row.Scanned,
                WithValue = row.WithValue,
                Inserted = row.Inserted,
                Updated = row.Updated,
                CastFailed = row.CastFailed,
                SampleCompared = row.SampleCompared,
                SampleMismatched = row.SampleMismatched
            };
        }

        internal ArchiveKeyReindexFieldStatusDto ToFieldStatus(GetArchiveKeyReindexListQueryDto? model)
        {
            if (model is null)
            {
                return new ArchiveKeyReindexFieldStatusDto
                {
                    HasRecord = false,
                    StatusId = 0,
                    StatusPhrase = strings[ArchiveKeyReindexResources.StatusNoRecord]
                };
            }

            var dto = ToDto(model);

            return new ArchiveKeyReindexFieldStatusDto
            {
                HasRecord = true,
                Guid = dto.Guid,
                StatusId = dto.StatusId,
                StatusPhrase = dto.StatusPhrase,
                Percent = dto.Percent,
                Continuing = dto.Continuing,
                CompletedDate = dto.CompletedDate,
                WithValue = dto.WithValue,
                ErrorMessage = dto.ErrorMessage
            };
        }

        internal ArchiveKeyReindexModelSummaryDto ToSummary(Guid entityAnalysisModelGuid,
            string entityAnalysisModelName, IReadOnlyCollection<ArchiveKeyReindexDto> fields)
        {
            var awaiting = Count(ArchiveKeyReindexStatus.AwaitingSynchronisation);
            var pending = Count(ArchiveKeyReindexStatus.Pending);
            var running = Count(ArchiveKeyReindexStatus.Running);
            var retired = Count(ArchiveKeyReindexStatus.Retired);

            return new ArchiveKeyReindexModelSummaryDto
            {
                EntityAnalysisModelGuid = entityAnalysisModelGuid,
                EntityAnalysisModelName = entityAnalysisModelName,
                Total = fields.Count - retired,
                AwaitingSynchronisation = awaiting,
                Pending = pending,
                Running = running,
                Indexed = Count(ArchiveKeyReindexStatus.Indexed),
                Failed = Count(ArchiveKeyReindexStatus.Failed),
                Retired = retired,
                Indexing = awaiting + pending + running,
                Fields = [.. fields]
            };

            int Count(ArchiveKeyReindexStatus status)
            {
                return fields.Count(c => c.StatusId == (int)status);
            }
        }

        private static double Percent(short statusId, long lastArchiveId, long highWaterMarkId)
        {
            if (statusId == (short)ArchiveKeyReindexStatus.Indexed)
            {
                return 100;
            }

            if (highWaterMarkId <= 0 || statusId is (short)ArchiveKeyReindexStatus.AwaitingSynchronisation
                    or (short)ArchiveKeyReindexStatus.Pending)
            {
                return 0;
            }

            return Math.Round(Math.Clamp(lastArchiveId * 100d / highWaterMarkId, 0d, 100d), 1);
        }

        private string StatusPhrase(short statusId, double percent, bool continuing, DateTime? completedDate,
            string? errorMessage)
        {
            var shown = Math.Floor(percent).ToString("0", System.Globalization.CultureInfo.CurrentUICulture);

            return (ArchiveKeyReindexStatus)statusId switch
            {
                ArchiveKeyReindexStatus.AwaitingSynchronisation =>
                    strings[ArchiveKeyReindexResources.StatusAwaitingSynchronisation],
                ArchiveKeyReindexStatus.Pending => strings[ArchiveKeyReindexResources.StatusPending],
                ArchiveKeyReindexStatus.Running => string.Format(
                    strings[continuing
                        ? ArchiveKeyReindexResources.StatusRunningContinuing
                        : ArchiveKeyReindexResources.StatusRunning], shown),
                ArchiveKeyReindexStatus.Indexed => string.Format(strings[ArchiveKeyReindexResources.StatusIndexed],
                    completedDate?.ToString("d MMM yyyy", System.Globalization.CultureInfo.CurrentUICulture)
                    ?? string.Empty),
                ArchiveKeyReindexStatus.Failed => string.Format(strings[ArchiveKeyReindexResources.StatusFailed],
                    errorMessage ?? string.Empty).TrimEnd(),
                _ => strings[ArchiveKeyReindexResources.StatusRetired]
            };
        }

        private string ErrorMessage(string? errorCode)
        {
            return errorCode switch
            {
                ArchiveKeyReindexErrorCodes.Timeout => strings[ArchiveKeyReindexResources.ErrorTimeout],
                ArchiveKeyReindexErrorCodes.UniqueViolation => strings[ArchiveKeyReindexResources.ErrorUniqueViolation],
                "53100" or "53200" or "53300" => strings[ArchiveKeyReindexResources.ErrorResources],
                _ => strings[ArchiveKeyReindexResources.ErrorGeneric]
            };
        }
    }
}
