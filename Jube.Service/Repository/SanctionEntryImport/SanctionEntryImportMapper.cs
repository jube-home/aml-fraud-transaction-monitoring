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

using Jube.Dto.Options;
using Jube.Dto.Repository.SanctionEntryImport;
using Jube.Service.Query.SanctionEntryImport;

namespace Jube.Service.Repository.SanctionEntryImport
{
    internal static class SanctionEntryImportMapper
    {
        private static readonly HashSet<string> plainErrors = new(StringComparer.Ordinal)
        {
            SanctionEntryImportJob.StaleError, SanctionEntryImportJob.FailedError,
            SanctionEntryImportJob.IncompleteError, SanctionEntryImportJob.MissingFileError
        };

        internal static SanctionEntryImportDto ToDto(Data.Poco.SanctionEntryImport model)
        {
            var status = model.StatusId ?? (short)(model.Successful == 1
                ? SanctionEntryImportStatus.Succeeded
                : SanctionEntryImportStatus.Failed);

            return new SanctionEntryImportDto
            {
                Guid = model.Guid ?? Guid.Empty,
                SanctionEntrySourceId = model.SanctionEntrySourceId ?? 0,
                StatusId = status,
                FileName = model.FileName,
                StartDate = model.StartDate,
                EndDate = model.EndDate,
                TotalRows = model.TotalRows,
                InsertedCount = model.InsertedCount,
                RevivedCount = model.RevivedCount,
                UnchangedCount = model.UnchangedCount,
                RemovedCount = model.RemovedCount,
                RejectedCount = model.RejectedCount,
                Error = status != (short)SanctionEntryImportStatus.Failed
                    ? null
                    : model.ErrorMessage is { } error && plainErrors.Contains(error)
                        ? error
                        : SanctionEntryImportJob.FailedError,
                CreatedUser = model.CreatedUser,
                CreatedDate = model.CreatedDate
            };
        }
    }
}