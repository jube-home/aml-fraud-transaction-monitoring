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
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Preservation.Exceptions;
using Jube.Preservation.Models;

namespace Jube.Preservation
{
    internal sealed class ExhaustiveInstanceDatasetUploadPreservation(
        DbContext dbContext,
        int tenantRegistryId,
        string userName)
    {
        private const string NotReadMessage =
            "The upload was still waiting or being read when the package was exported and was not read on import.";

        private const int MaximumTextCharacters = 256;

        private readonly ExhaustiveInstanceDatasetUploadRepository uploadRepository = new(dbContext);
        private readonly ExhaustiveInstanceDatasetUploadFileRepository fileRepository = new(dbContext);

        public async Task ExportAsync(Payload payload, bool includeContent, CancellationToken token)
        {
            var uploads = await uploadRepository.GetByTenantRegistryIdAsync(tenantRegistryId, token)
                .ConfigureAwait(false);

            var files = uploads.Count == 0 || !includeContent
                ? []
                : await fileRepository
                    .GetByExhaustiveInstanceDatasetUploadIdsAsync([.. uploads.Select(s => s.Id)], token)
                    .ConfigureAwait(false);

            foreach (var upload in uploads)
            {
                upload.TenantRegistryId = 0;
                upload.Deleted = null;
                upload.DeletedDate = null;
                upload.DeletedUser = null;
            }

            foreach (var file in files)
            {
                file.Deleted = null;
                file.DeletedDate = null;
                file.DeletedUser = null;
            }

            DateTimeKinds.MarkUtc(uploads);
            DateTimeKinds.MarkUtc(files);

            payload.ExhaustiveInstanceDatasetUpload = uploads;
            payload.ExhaustiveInstanceDatasetUploadFile = files;
        }

        public async Task ImportAsync(Payload payload, IReadOnlyDictionary<int, int> csvIdMap,
            IReadOnlyDictionary<int, int> jsonIdMap, CancellationToken token)
        {
            var uploads = (payload.ExhaustiveInstanceDatasetUpload ?? []).ToList();
            var files = (payload.ExhaustiveInstanceDatasetUploadFile ?? []).ToList();

            var uploadIds = new HashSet<int>();

            foreach (var upload in uploads)
            {
                if (!uploadIds.Add(upload.Id))
                {
                    throw Invalid("ExhaustiveInstanceDatasetUpload contains an id more than once.");
                }

                Validate(upload);
            }

            var fileUploadIds = new HashSet<int>();

            foreach (var file in files)
            {
                if (!uploadIds.Contains(file.ExhaustiveInstanceDatasetUploadId))
                {
                    throw Invalid(
                        "ExhaustiveInstanceDatasetUploadFile refers to an upload that is not in the package.");
                }

                if (!fileUploadIds.Add(file.ExhaustiveInstanceDatasetUploadId))
                {
                    throw Invalid("ExhaustiveInstanceDatasetUploadFile holds more than one file for an upload.");
                }
            }

            await DeleteExistingAsync(token).ConfigureAwait(false);

            var filesByUploadId = files.ToDictionary(f => f.ExhaustiveInstanceDatasetUploadId);

            var inUse = (await uploadRepository.GetGuidsInUseAsync([.. uploads.Select(s => s.Guid)], token)
                .ConfigureAwait(false)).ToHashSet();

            var seen = new HashSet<Guid>();
            var newUploadIds = new Dictionary<int, int>();

            foreach (var upload in uploads)
            {
                var oldId = upload.Id;

                upload.Guid = upload.Guid == Guid.Empty || inUse.Contains(upload.Guid) || !seen.Add(upload.Guid)
                    ? Guid.NewGuid()
                    : upload.Guid;

                seen.Add(upload.Guid);

                upload.TenantRegistryId = tenantRegistryId;
                upload.HeartbeatDate = null;
                upload.ClaimedBy = null;
                upload.DatasetId = RemapDataset(upload, csvIdMap, jsonIdMap);

                upload.Deleted = null;
                upload.DeletedDate = null;
                upload.DeletedUser = null;

                if (upload.StatusId is (byte)ExhaustiveInstanceDatasetUploadStatus.Pending
                    or (byte)ExhaustiveInstanceDatasetUploadStatus.Running)
                {
                    var carried = filesByUploadId.TryGetValue(oldId, out var carriedFile)
                                  && carriedFile.Content is { Length: > 0 };

                    if (carried)
                    {
                        upload.StatusId = (byte)ExhaustiveInstanceDatasetUploadStatus.Pending;
                        upload.StartDate = null;
                        upload.EndDate = null;
                        upload.ErrorMessage = null;
                    }
                    else
                    {
                        upload.StatusId = (byte)ExhaustiveInstanceDatasetUploadStatus.Failed;
                        upload.ErrorMessage = NotReadMessage;
                        upload.EndDate ??= DateTime.UtcNow;
                    }
                }

                newUploadIds[oldId] = await uploadRepository.InsertImportedAsync(upload, token).ConfigureAwait(false);
            }

            foreach (var file in files)
            {
                file.Id = 0;
                file.ExhaustiveInstanceDatasetUploadId = newUploadIds[file.ExhaustiveInstanceDatasetUploadId];
                file.Content ??= [];
                file.Deleted = null;
                file.DeletedDate = null;
                file.DeletedUser = null;

                await fileRepository.InsertImportedAsync(file, token).ConfigureAwait(false);
            }
        }

        public async Task DeleteExistingAsync(CancellationToken token)
        {
            var ids = await uploadRepository.GetLiveIdsByTenantRegistryIdAsync(tenantRegistryId, token)
                .ConfigureAwait(false);

            if (ids.Count == 0)
            {
                return;
            }

            await fileRepository.LogicallyDeleteByExhaustiveInstanceDatasetUploadIdsAsync(ids, userName, token)
                .ConfigureAwait(false);

            await uploadRepository.LogicallyDeleteByIdsAsync(ids, userName, token).ConfigureAwait(false);
        }

        private static int? RemapDataset(ExhaustiveInstanceDatasetUpload upload, IReadOnlyDictionary<int, int> csvIdMap,
            IReadOnlyDictionary<int, int> jsonIdMap)
        {
            if (upload.StatusId != (byte)ExhaustiveInstanceDatasetUploadStatus.Succeeded || !upload.DatasetId.HasValue)
            {
                return null;
            }

            var map = upload.DatasetKindId == DatasetKind.Csv ? csvIdMap : jsonIdMap;

            return map.TryGetValue(upload.DatasetId.Value, out var newId) ? newId : null;
        }

        private static void Validate(ExhaustiveInstanceDatasetUpload upload)
        {
            if (!Enum.IsDefined(upload.DatasetKindId))
            {
                throw Invalid("ExhaustiveInstanceDatasetUpload.DatasetKind holds a value that is not defined.");
            }

            if (!Enum.IsDefined((ExhaustiveInstanceDatasetUploadStatus)upload.StatusId))
            {
                throw Invalid("ExhaustiveInstanceDatasetUpload.Status holds a value that is not defined.");
            }

            if (string.IsNullOrWhiteSpace(upload.Name))
            {
                throw Invalid("ExhaustiveInstanceDatasetUpload holds a name that is empty.");
            }

            if (upload.SizeBytes < 0)
            {
                throw Invalid("ExhaustiveInstanceDatasetUpload holds a negative size.");
            }

            foreach (var (value, what) in new[]
                     {
                         (upload.Name, "Name"), (upload.Source, "Source"), (upload.ErrorMessage, "ErrorMessage"),
                         (upload.CreatedUser, "CreatedUser")
                     })
            {
                if (value == null)
                {
                    continue;
                }

                if (value.Length > MaximumTextCharacters || value.Contains('\0'))
                {
                    throw Invalid(
                        $"ExhaustiveInstanceDatasetUpload.{what} is longer than {MaximumTextCharacters} characters or holds a null character.");
                }
            }

            ValidateReportJson(upload.ReportJson);
        }

        private static void ValidateReportJson(string? json)
        {
            if (json == null)
            {
                return;
            }

            if (json.Length > AdvancedAnalyticsPreservationLimits.MaximumJsonCharacters
                || json.Contains("\\u0000", StringComparison.Ordinal))
            {
                throw Invalid(
                    "ExhaustiveInstanceDatasetUpload.ReportJson is too large or holds a null character escape.");
            }

            try
            {
                using var document = JsonDocument.Parse(json, new JsonDocumentOptions
                {
                    MaxDepth = AdvancedAnalyticsPreservationLimits.MaximumJsonDepth
                });
            }
            catch (JsonException)
            {
                throw Invalid(
                    $"ExhaustiveInstanceDatasetUpload.ReportJson is not well formed JSON within the depth limit of {AdvancedAnalyticsPreservationLimits.MaximumJsonDepth}.");
            }
        }

        private static InvalidExhaustiveInstanceDatasetUploadPreservationException Invalid(string message)
        {
            return new InvalidExhaustiveInstanceDatasetUploadPreservationException(message);
        }
    }
}