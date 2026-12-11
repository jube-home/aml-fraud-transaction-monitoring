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

using System.Text.Json;
using Jube.Dto.Options;
using Jube.Dto.Repository.PreservationOperation;
using Jube.Service.Repository.PreservationOperation.Models;
using OperationRow = Jube.Data.Poco.PreservationOperation;

namespace Jube.Service.Repository.PreservationOperation
{
    internal static class PreservationOperationMapper
    {
        public static bool IsFinal(byte statusId)
        {
            return statusId is not (byte)PreservationOperationStatus.Pending
                and not (byte)PreservationOperationStatus.Running;
        }

        public static PreservationOperationDto ToDto(OperationRow row, Guid? packageGuid, bool includeResult)
        {
            var result = includeResult && !string.IsNullOrEmpty(row.ResultJson)
                ? JsonSerializer.Deserialize<PreservationOperationResult>(row.ResultJson)
                : null;

            return new PreservationOperationDto
            {
                Guid = row.Guid,
                PreservationOperationKindId = (PreservationOperationKind)row.PreservationOperationKindId,
                StatusId = (PreservationOperationStatus)row.StatusId,
                PackageGuid = packageGuid,
                CreatedUser = row.CreatedUser,
                CreatedDate = Utc(row.CreatedDate),
                StartDate = row.StartDate is { } start ? Utc(start) : null,
                EndDate = row.EndDate is { } end ? Utc(end) : null,
                ErrorMessage = row.ErrorMessage,
                CancelRequested = row.CancelRequested == 1,
                Refusal = result?.Refusal,
                Preview = result?.Preview,
                Import = result?.Import,
                ExportWarnings = result?.ExportWarnings ?? []
            };
        }

        private static DateTime Utc(DateTime value)
        {
            return DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }
    }
}
