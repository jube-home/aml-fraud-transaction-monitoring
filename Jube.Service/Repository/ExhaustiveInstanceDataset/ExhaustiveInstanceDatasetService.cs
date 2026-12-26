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

using System.ComponentModel;
using System.Text;
using System.Text.Json;
using Jube.Analytics.Datasets.Models;
using Jube.BackgroundJobs;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.ExhaustiveInstanceDataset;
using Jube.Resources;
using Jube.Service.Exceptions.ExhaustiveInstanceDataset;
using Jube.Service.Exceptions.ExhaustiveSearchInstance;
using Jube.Service.Observability;
using Jube.Service.Query.JobAwait;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Service.UploadScan;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;
using Jube.Validations.ExhaustiveInstanceDataset;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ExhaustiveInstanceDataset
{
    public sealed class ExhaustiveInstanceDatasetService
    {
        private const int ReadBufferBytes = 81920;
        private const int MaxFileNameLength = 200;
        private const int MaxSourceLabelLength = 256;
        private static readonly int[] permissions = [16];
        private static readonly string[] csvExtensions = [".csv", ".txt"];
        private static readonly string[] jsonExtensions = [".json"];

        private static readonly string[] jsonContentTypes =
        [
            "application/json", "text/json", "text/plain", "application/octet-stream"
        ];

        private static readonly string[] allowedContentTypes =
        [
            "text/csv", "text/plain", "application/csv", "application/vnd.ms-excel", "application/octet-stream",
            "text/comma-separated-values", "application/x-csv", "text/x-csv"
        ];

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly ExhaustiveInstanceDatasetRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly ExhaustiveInstanceDatasetUploadFileRepository uploadFiles;
        private UploadScanGuard uploadScanGuard;
        private readonly ExhaustiveInstanceDatasetUploadRepository uploads;
        private readonly string userName;

        private ExhaustiveInstanceDatasetService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, DatasetLimits limits, IStringLocalizerFactory stringLocalizerFactory)
        {
            this.dbContext = dbContext;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            Limits = limits;
            uploadScanGuard = UploadScanGuard.Create(stringLocalizerFactory, log);
            repository = new ExhaustiveInstanceDatasetRepository(dbContext, tenantRegistryId, userName);
            uploads = new ExhaustiveInstanceDatasetUploadRepository(dbContext);
            uploadFiles = new ExhaustiveInstanceDatasetUploadFileRepository(dbContext);
        }

        public DatasetLimits Limits { get; }

        internal ExhaustiveInstanceDatasetService WithUploadScanGate(IUploadScanGate gate,
            IStringLocalizerFactory stringLocalizerFactory)
        {
            uploadScanGuard = UploadScanGuard.Create(stringLocalizerFactory, log, gate);

            return this;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<ExhaustiveInstanceDatasetService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, DatasetLimits limits, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus, limits,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ExhaustiveInstanceDatasetService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, DatasetLimits limits, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ExhaustiveInstanceDatasetResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException(strings[ExhaustiveInstanceDatasetResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                throw new NotAuthenticatedException(strings[ExhaustiveInstanceDatasetResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ExhaustiveInstanceDatasetService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings, limits,
                stringLocalizerFactory);
        }

        [Description(
            "Lists the uploaded Exhaustive training datasets of the caller's tenant, both CSV and JSON unless a kind is given, without column detail. Each row shows its kind.")]
        public async Task<List<ExhaustiveInstanceDatasetDto>> GetAsync(DatasetKind? kind = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveInstanceDataset", "List", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("ExhaustiveInstanceDataset.List");

                var dtos = (await repository.GetAsync(kind, token).ConfigureAwait(false))
                    .Select(s => ExhaustiveInstanceDatasetMapper.ToDto(s, false)).ToList();
                op.Rows(dtos.Count);

                return dtos;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ExhaustiveInstanceDataset.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns one uploaded Exhaustive training dataset with its columns and warnings, scoped to " +
                     "the caller's tenant. Returns null when it does not exist or is not visible.")]
        public async Task<ExhaustiveInstanceDatasetDto?> GetByIdAsync(
            [Description("Csv or Json: the store the dataset lives in.")]
            DatasetKind kind,
            [Description("Numeric identifier of the dataset.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveInstanceDataset", "Get", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("ExhaustiveInstanceDataset.Get");
                var dataset = await repository.GetByIdAsync(kind, id, token).ConfigureAwait(false);

                if (dataset == null)
                {
                    return null;
                }

                op.Entity(dataset.Id);

                var dto = ExhaustiveInstanceDatasetMapper.ToDto(dataset, true);

                if (dataset.RowCount > 0 &&
                    await repository.CountRowsAsync(kind, dataset.Id, token).ConfigureAwait(false) == 0)
                {
                    dto.Warnings.Add(strings[ExhaustiveInstanceDatasetResources.RowsNotCarried]);
                }

                return dto;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ExhaustiveInstanceDataset.Get: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Step one of the two step upload for a CSV file (UTF-8, header row, comma or semicolon). " +
                     "Stores the file and queues it to be read in the background, and returns the upload with " +
                     "its Guid and a status of Pending. Follow it with the upload read: when it has succeeded " +
                     "the dataset exists with its validation report (row count, column types, missing counts, " +
                     "class balance candidates and warnings) and awaits its mapping; when it is rejected the " +
                     "upload carries the errors and no dataset is stored at all.")]
        public Task<ExhaustiveInstanceDatasetUploadDto> UploadCsvAsync(string? name, string? fileName,
            string? contentType, Stream content, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(content);

            return UploadCoreAsync("UploadCsv", DatasetKind.Csv, name, () =>
            {
                var safeFileName = SanitiseFileName(fileName, csvExtensions);

                if (safeFileName == null)
                {
                    throw new UploadRejectedException(
                        strings[ExhaustiveInstanceDatasetResources.FileNameInvalid]);
                }

                if (!IsAcceptableContentType(contentType))
                {
                    throw new UploadRejectedException(
                        strings[ExhaustiveInstanceDatasetResources.ContentTypeInvalid]);
                }

                return (safeFileName, Path.GetFileNameWithoutExtension(safeFileName));
            }, content, token);
        }

        [Description("Step one of the two step upload for JSON supplied directly, without a file. Accepts an array " +
                     "of flat objects or the columnar form {\"columns\":[...],\"rows\":[[...]]} as a stream, " +
                     "stores and queues it as a CSV upload is, to be read with the same caps, inspection and " +
                     "two step confirmation, and returns the upload to follow. The source label describes where " +
                     "the JSON came from.")]
        public Task<ExhaustiveInstanceDatasetUploadDto> UploadJsonAsync(string? name, string? sourceLabel,
            string? contentType, Stream content, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(content);

            return UploadCoreAsync("UploadJson", DatasetKind.Json, name, () =>
            {
                var label = SanitiseSourceLabel(sourceLabel);

                if (label == null)
                {
                    throw new UploadRejectedException(
                        strings[ExhaustiveInstanceDatasetResources.SourceLabelInvalid]);
                }

                if (!IsAcceptableJsonContentType(contentType))
                {
                    throw new UploadRejectedException(
                        strings[ExhaustiveInstanceDatasetResources.ContentTypeInvalid]);
                }

                return (label, Path.GetFileNameWithoutExtension(label));
            }, content, token);
        }

        [Description("Step one of the two step upload for a JSON file (name ends .json). The file name, reduced to " +
                     "its leaf, becomes the source label. Otherwise identical to the stream form.")]
        public Task<ExhaustiveInstanceDatasetUploadDto> UploadJsonFileAsync(string? name, string? fileName,
            string? contentType, Stream content, CancellationToken token = default)
        {
            var leaf = SanitiseJsonFileName(fileName);

            return leaf == null
                ? throw new UploadRejectedException(strings[ExhaustiveInstanceDatasetResources.FileNameInvalid])
                : UploadJsonAsync(name, leaf, contentType, content, token);
        }

        [Description("Step one of the two step upload for JSON supplied as text in hand rather than a stream. " +
                     "Identical to the stream form: the same shapes, caps, inspection and confirmation.")]
        public async Task<ExhaustiveInstanceDatasetUploadDto> UploadJsonAsync(string? name, string? sourceLabel,
            string? json, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(json))
            {
                throw new UploadRejectedException(strings[ExhaustiveInstanceDatasetResources.JsonRequired]);
            }

            if (json.Length > Limits.MaxBytes)
            {
                throw new UploadTooLargeException(strings[ExhaustiveInstanceDatasetResources.UploadTooLarge]);
            }

            byte[] bytes;

            try
            {
                bytes = new UTF8Encoding(false, true).GetBytes(json);
            }
            catch (EncoderFallbackException)
            {
                throw new UploadRejectedException(strings[ExhaustiveInstanceDatasetResources.JsonRequired]);
            }

            await using var stream = new MemoryStream(bytes, false);

            return await UploadJsonAsync(name, sourceLabel, "application/json", stream, token).ConfigureAwait(false);
        }

        [Description("Reads one upload of an Exhaustive training dataset by its Guid, scoped to the caller's " +
                     "tenant: its status, the dataset it was read into once it has succeeded, and the errors " +
                     "and warnings of a rejection. Returns null when it does not exist or is not visible. With " +
                     "waitSeconds above 0 the call answers when the upload has reached a final status or the " +
                     "wait is over, whichever is first.")]
        public async Task<ExhaustiveInstanceDatasetUploadDto?> GetUploadAsync(
            [Description("The Guid the upload was given when it was queued.")]
            Guid guid,
            [Description("Seconds to wait for a final status, 0 to 150. 0 answers at once.")]
            int waitSeconds = 0,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveInstanceDataset", "GetUpload", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("ExhaustiveInstanceDataset.GetUpload");

                var upload = await JobAwaiter.WaitAsync(
                    ct => uploads.GetByGuidAsync(guid, tenantRegistryId, ct),
                    current => current is null || ExhaustiveInstanceDatasetUploadMapper.IsFinal(current.StatusId),
                    waitSeconds, token).ConfigureAwait(false);

                if (upload == null)
                {
                    return null;
                }

                op.Entity(upload.Id);

                return ExhaustiveInstanceDatasetUploadMapper.ToDto(upload);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ExhaustiveInstanceDataset.GetUpload: unexpected failure guid={guid} user={userName}", ex);
                throw;
            }
        }

        private async Task<ExhaustiveInstanceDatasetUploadDto> UploadCoreAsync(string operation, DatasetKind kind,
            string? name, Func<(string Source, string NameBase)> validate, Stream content, CancellationToken token)
        {
            using var op = OperationScope.Start("ExhaustiveInstanceDataset", operation, userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            var transactionOpen = false;

            try
            {
                EnsurePermitted("ExhaustiveInstanceDataset." + operation);

                var (source, nameBase) = validate();
                var displayName = await ResolveNameAsync(name, nameBase, token).ConfigureAwait(false);

                if (await uploads.CountPendingOrRunningAsync(tenantRegistryId, token).ConfigureAwait(false)
                    >= Limits.MaxQueuedUploads)
                {
                    throw new UploadQueueFullException(strings[ExhaustiveInstanceDatasetResources.UploadQueueFull]);
                }

                var bytes = await ReadBoundedAsync(content, token).ConfigureAwait(false);

                await EnsureScannedAsync(kind, bytes, token).ConfigureAwait(false);

                await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);
                transactionOpen = true;

                var upload = await uploads.InsertAsync(new ExhaustiveInstanceDatasetUpload
                {
                    TenantRegistryId = tenantRegistryId,
                    DatasetKindId = kind,
                    Name = displayName,
                    Source = source,
                    SizeBytes = bytes.Length,
                    CreatedUser = userName
                }, token).ConfigureAwait(false);

                await uploadFiles.InsertAsync(new ExhaustiveInstanceDatasetUploadFile
                {
                    ExhaustiveInstanceDatasetUploadId = upload.Id, Content = bytes
                }, token).ConfigureAwait(false);

                await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);
                transactionOpen = false;

                JobWakeSignal.Signal(JobWakeNames.ExhaustiveInstanceDatasetUpload);

                op.Entity(upload.Id);
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"ExhaustiveInstanceDataset.{operation}: queued kind={kind} upload={upload.Guid} bytes={bytes.Length} user={userName}");
                }

                return ExhaustiveInstanceDatasetUploadMapper.ToDto(upload);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (UploadRejectedException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (UploadTooLargeException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (UploadQueueFullException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                await RollbackQuietlyAsync(transactionOpen).ConfigureAwait(false);
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ExhaustiveInstanceDataset.{operation}: unexpected failure user={userName}", ex);
                await RollbackQuietlyAsync(transactionOpen).ConfigureAwait(false);
                throw;
            }
        }

        private async Task EnsureScannedAsync(DatasetKind kind, byte[] bytes, CancellationToken token)
        {
            var subject = new UploadScanSubject(UploadScanSource.ExhaustiveDataset, tenantRegistryId, userName,
                kind == DatasetKind.Csv ? ".csv" : ".json");
            var refusal = await uploadScanGuard.InspectAsync(subject, bytes, token).ConfigureAwait(false);

            if (refusal is null)
            {
                return;
            }

            throw refusal.Outcome == UploadScanOutcome.TooLarge
                ? new UploadTooLargeException(refusal.Message)
                : new UploadRejectedException(refusal.Message);
        }

        private async Task<byte[]> ReadBoundedAsync(Stream content, CancellationToken token)
        {
            using var buffered = new MemoryStream();
            var buffer = new byte[ReadBufferBytes];
            int read;

            while ((read = await content.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
            {
                if (buffered.Length + read > Limits.MaxBytes)
                {
                    throw new UploadTooLargeException(strings[ExhaustiveInstanceDatasetResources.UploadTooLarge]);
                }

                await buffered.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
            }

            return buffered.ToArray();
        }

        [Description("Step two of the upload. Validates and saves the column mapping (dependent column, included " +
                     "columns, variable names and processing types) and makes the dataset usable as training data.")]
        public async Task<ExhaustiveInstanceDatasetDto> ConfirmAsync(
            [Description("Csv or Json: the store the dataset lives in.")]
            DatasetKind kind,
            [Description("The mapping to confirm.")]
            ExhaustiveInstanceDatasetMappingDto? mapping,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveInstanceDataset", "Confirm", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(mapping);
                EnsurePermitted("ExhaustiveInstanceDataset.Confirm");

                var dataset = await repository.GetByIdAsync(kind, mapping.Id, token).ConfigureAwait(false);

                if (dataset == null)
                {
                    throw new NotFoundException(strings[ExhaustiveInstanceDatasetResources.NotFound]);
                }

                if (dataset.StatusId == ExhaustiveInstanceDatasetRepository.StatusConfirmed
                    && await repository.IsReferencedAsync(kind, dataset.Id, token).ConfigureAwait(false))
                {
                    throw new DatasetInUseException(
                        strings[ExhaustiveInstanceDatasetResources.AlreadyConfirmed]);
                }

                var columns = ExhaustiveInstanceDatasetMapper.ReadColumns(dataset.ColumnsJson);

                var results = await new ExhaustiveInstanceDatasetMappingDtoValidator(columns, repository, kind, strings)
                    .ValidateAsync(mapping, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    throw new DtoValidationException(results);
                }

                foreach (var supplied in mapping.Columns!)
                {
                    var column = columns.First(f => f.Index == supplied.Index);
                    column.Include = supplied.Include;

                    if (!column.Include)
                    {
                        continue;
                    }

                    column.Name = supplied.Name!;
                    column.ProcessingTypeId = supplied.ProcessingTypeId;
                }

                var name = string.IsNullOrWhiteSpace(mapping.Name) ? dataset.Name : mapping.Name.Trim();

                if (!await repository.UpdateMappingAsync(kind, dataset.Id, name, JsonSerializer.Serialize(columns),
                        token).ConfigureAwait(false))
                {
                    throw new NotFoundException(strings[ExhaustiveInstanceDatasetResources.NotFound]);
                }

                op.Entity(dataset.Id);
                op.Updated();

                var stored = await repository.GetByIdAsync(kind, dataset.Id, token).ConfigureAwait(false);

                return ExhaustiveInstanceDatasetMapper.ToDto(stored, true);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (DatasetInUseException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ExhaustiveInstanceDataset.Confirm: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Deletes an uploaded Exhaustive training dataset and its rows. Refused while any " +
                     "non-deleted Exhaustive instance still references it, regardless of training status.")]
        public async Task DeleteAsync(
            [Description("Csv or Json: the store the dataset lives in.")]
            DatasetKind kind,
            [Description("Numeric identifier of the dataset to delete.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveInstanceDataset", "Delete", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            var transactionOpen = false;

            try
            {
                EnsurePermitted("ExhaustiveInstanceDataset.Delete");

                if (await repository.GetByIdAsync(kind, id, token).ConfigureAwait(false) == null)
                {
                    throw new NotFoundException(strings[ExhaustiveInstanceDatasetResources.NotFound]);
                }

                if (await repository.IsReferencedAsync(kind, id, token).ConfigureAwait(false))
                {
                    throw new DatasetInUseException(strings[ExhaustiveInstanceDatasetResources.DatasetInUse]);
                }

                await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);
                transactionOpen = true;
                await repository.DeleteAsync(kind, id, token).ConfigureAwait(false);
                await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);
                transactionOpen = false;

                op.Entity(id);
                op.Deleted();
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (DatasetInUseException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                await RollbackQuietlyAsync(transactionOpen).ConfigureAwait(false);
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ExhaustiveInstanceDataset.Delete: unexpected failure id={id} user={userName}", ex);
                await RollbackQuietlyAsync(transactionOpen).ConfigureAwait(false);
                throw;
            }
        }

        internal static string? SanitiseFileName(string? fileName, string[] allowedExtensions)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return null;
            }

            var lastSeparator = fileName.LastIndexOfAny(['/', '\\']);
            var leaf = (lastSeparator >= 0 ? fileName[(lastSeparator + 1)..] : fileName).Trim();

            if (leaf.Length == 0 || leaf.Length > MaxFileNameLength || leaf.Any(c =>
                    char.IsControl(c) || c is '<' or '>' or '"' or '|' or '?' or '*' or ':')
                || (leaf.StartsWith('.') && leaf.IndexOf('.', 1) < 0))
            {
                return null;
            }

            var extension = Path.GetExtension(leaf).ToLowerInvariant();

            return allowedExtensions.Contains(extension) ? leaf : null;
        }

        internal static string? SanitiseFileName(string? fileName)
        {
            return SanitiseFileName(fileName, csvExtensions);
        }

        internal static string? SanitiseJsonFileName(string? fileName)
        {
            return SanitiseFileName(fileName, jsonExtensions);
        }

        internal static string? SanitiseSourceLabel(string? label)
        {
            if (string.IsNullOrWhiteSpace(label))
            {
                return "Direct JSON";
            }

            var trimmed = label.Trim();

            if (trimmed.Length > MaxSourceLabelLength
                || trimmed.Contains("..", StringComparison.Ordinal)
                || trimmed.Any(c => char.IsControl(c) || c is '<' or '>' or '"' or '|' or '?' or '*' or '/' or '\\'))
            {
                return null;
            }

            return trimmed;
        }

        internal static bool IsAcceptableContentType(string? contentType)
        {
            if (string.IsNullOrWhiteSpace(contentType))
            {
                return true;
            }

            var mediaType = contentType.Split(';')[0].Trim().ToLowerInvariant();

            return allowedContentTypes.Contains(mediaType);
        }

        internal static bool IsAcceptableJsonContentType(string? contentType)
        {
            if (string.IsNullOrWhiteSpace(contentType))
            {
                return true;
            }

            var parts = contentType.Split(';');

            if (!jsonContentTypes.Contains(parts[0].Trim().ToLowerInvariant()))
            {
                return false;
            }

            return !parts.Skip(1).Select(parameter => parameter.Split('=', 2)).Any(pair =>
                pair.Length == 2 && pair[0].Trim().Equals("charset", StringComparison.OrdinalIgnoreCase)
                                 && !pair[1].Trim().Trim('"').Equals("utf-8", StringComparison.OrdinalIgnoreCase));
        }

        private async Task<string> ResolveNameAsync(string? name, string baseName, CancellationToken token)
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                var supplied = name.Trim();

                if (supplied.Length > ExhaustiveInstanceDatasetMappingDtoValidator.MaxNameLength
                    || !NameText.IsAcceptable(supplied))
                {
                    throw new UploadRejectedException(strings[ExhaustiveInstanceDatasetResources.NameRequired]);
                }

                if (await NameTakenAsync(supplied, token).ConfigureAwait(false))
                {
                    throw new UploadRejectedException(
                        strings[ExhaustiveInstanceDatasetResources.NameAlreadyExists]);
                }

                return supplied;
            }

            if (baseName.Length == 0)
            {
                baseName = "Dataset";
            }

            if (baseName.Length > 200)
            {
                baseName = baseName[..200];
            }

            var candidate = baseName;

            for (var suffix = 2;
                 await NameTakenAsync(candidate, token).ConfigureAwait(false);
                 suffix++)
            {
                candidate = $"{baseName} ({suffix})";
            }

            return candidate;
        }

        private async Task<bool> NameTakenAsync(string name, CancellationToken token)
        {
            return await repository.NameExistsAsync(name, null, null, token).ConfigureAwait(false)
                   || await uploads.NameExistsPendingOrRunningAsync(tenantRegistryId, name, token)
                       .ConfigureAwait(false);
        }

        private async Task RollbackQuietlyAsync(bool transactionOpen)
        {
            if (!transactionOpen)
            {
                return;
            }

            try
            {
                await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error("ExhaustiveInstanceDataset: rollback failed", ex);
            }
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Validate(permissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", permissions)}]");
            }

            throw new ForbiddenException(strings[ExhaustiveInstanceDatasetResources.PermissionDenied],
                permissions);
        }
    }
}