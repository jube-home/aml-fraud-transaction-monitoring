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
using Jube.Data.Poco;
using Jube.Dto.ExhaustiveInstanceDataset;
using Jube.Dto.Options;
using Jube.Service.Query.ExhaustiveInstanceDatasetUpload.Models;

namespace Jube.Service.Repository.ExhaustiveInstanceDataset
{
    internal static class ExhaustiveInstanceDatasetUploadMapper
    {
        public static bool IsFinal(byte statusId)
        {
            return statusId is (byte)ExhaustiveInstanceDatasetUploadStatus.Succeeded
                or (byte)ExhaustiveInstanceDatasetUploadStatus.Rejected
                or (byte)ExhaustiveInstanceDatasetUploadStatus.Failed;
        }

        public static ExhaustiveInstanceDatasetUploadDto ToDto(ExhaustiveInstanceDatasetUpload poco)
        {
            var report = string.IsNullOrWhiteSpace(poco.ReportJson)
                ? null
                : JsonSerializer.Deserialize<ExhaustiveInstanceDatasetUploadReport>(poco.ReportJson);

            return new ExhaustiveInstanceDatasetUploadDto
            {
                Guid = poco.Guid,
                Kind = poco.DatasetKindId.ToString(),
                Name = poco.Name,
                Source = poco.Source,
                SizeBytes = poco.SizeBytes,
                StatusId = poco.StatusId,
                DatasetId = poco.DatasetId,
                Errors = report?.Errors.Select(s => new ExhaustiveInstanceDatasetUploadErrorDto
                {
                    Code = s.Code, Message = s.Message, Row = s.Row, Column = s.Column, Line = s.Line
                }).ToList() ?? [],
                Warnings = report?.Warnings ?? [],
                ErrorMessage = poco.ErrorMessage,
                CreatedDate = Utc(poco.CreatedDate),
                StartDate = Utc(poco.StartDate),
                EndDate = Utc(poco.EndDate)
            };
        }

        private static DateTimeOffset? Utc(DateTime? value)
        {
            return value.HasValue
                ? new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc))
                : null;
        }
    }
}
