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

using Jube.BackgroundJobs.PlatformHold;
using System.Security.Cryptography;
using System.Text.Json;
using Jube.Analytics.Datasets;
using Jube.Analytics.Datasets.Models;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetNextExhaustiveInstanceDatasetUploadQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Interfaces;
using Jube.Service.Query.ExhaustiveInstanceDatasetUpload.Models;
using Jube.Service.Repository.ExhaustiveInstanceDataset;
using log4net;

namespace Jube.Service.Query.ExhaustiveInstanceDatasetUpload
{
    public sealed class ExhaustiveInstanceDatasetUploadJob(
        ConnectionStringSource connectionString,
        ILog log,
        DatasetLimits limits)
    {
        public const string StaleError = "The node reading the upload stopped before it finished.";
        public const string FailedError = "The upload could not be read.";
        public const string MissingFileError = "The uploaded content was no longer held when the reading began.";

        private const int RowBatchSize = 1000;
        private const int MaxNameBaseLength = 200;

        public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(5);

        public async Task<bool> RunNextAsync(string claimedBy, CancellationToken token = default)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            var uploads = new ExhaustiveInstanceDatasetUploadRepository(dbContext);
            var files = new ExhaustiveInstanceDatasetUploadFileRepository(dbContext);

            foreach (var staleId in await uploads
                         .GetStaleIdsAsync(PlatformHoldStale.Cutoff(DateTime.UtcNow, StaleAfter), token)
                         .ConfigureAwait(false))
            {
                if (await uploads.UpdateRunningToFailedAsync(staleId, StaleError, token).ConfigureAwait(false) > 0)
                {
                    await files.UpdateContentToEmptyAsync(staleId, token).ConfigureAwait(false);
                }
            }

            var claimed = await new GetNextExhaustiveInstanceDatasetUploadQuery(dbContext, claimedBy)
                .ExecuteAsync(token).ConfigureAwait(false);

            if (claimed is null)
            {
                return false;
            }

            await RunClaimedAsync(dbContext, uploads, files, claimed.Id, token).ConfigureAwait(false);

            return true;
        }

        internal async Task<bool> RunAsync(int id, string claimedBy, CancellationToken token = default)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            var uploads = new ExhaustiveInstanceDatasetUploadRepository(dbContext);

            if (await uploads.UpdatePendingToRunningAsync(id, claimedBy, token).ConfigureAwait(false) == 0)
            {
                return false;
            }

            await RunClaimedAsync(dbContext, uploads, new ExhaustiveInstanceDatasetUploadFileRepository(dbContext),
                id, token).ConfigureAwait(false);

            return true;
        }

        private async Task RunClaimedAsync(DbContext dbContext, ExhaustiveInstanceDatasetUploadRepository uploads,
            ExhaustiveInstanceDatasetUploadFileRepository files, int id, CancellationToken token)
        {
            try
            {
                var upload = await uploads.GetByIdAsync(id, token).ConfigureAwait(false);

                if (upload is null)
                {
                    return;
                }

                await ReadAsync(dbContext, uploads, files, upload, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                await RollbackQuietlyAsync(dbContext).ConfigureAwait(false);
                await uploads.UpdateRunningToPendingAsync(id, CancellationToken.None).ConfigureAwait(false);

                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"ExhaustiveInstanceDatasetUploadJob: upload {id} failed.", ex);

                await RollbackQuietlyAsync(dbContext).ConfigureAwait(false);

                await uploads.UpdateRunningToFailedAsync(id, FailedError, CancellationToken.None)
                    .ConfigureAwait(false);

                await files.UpdateContentToEmptyAsync(id, CancellationToken.None).ConfigureAwait(false);
            }
        }

        private async Task ReadAsync(DbContext dbContext, ExhaustiveInstanceDatasetUploadRepository uploads,
            ExhaustiveInstanceDatasetUploadFileRepository files, Data.Poco.ExhaustiveInstanceDatasetUpload upload,
            CancellationToken token)
        {
            var file = await files.GetByExhaustiveInstanceDatasetUploadIdAsync(upload.Id, token)
                .ConfigureAwait(false);

            if (file is null)
            {
                await uploads.UpdateRunningToFailedAsync(upload.Id, MissingFileError, token).ConfigureAwait(false);

                return;
            }

            var kind = upload.DatasetKindId;

            var datasets = new ExhaustiveInstanceDatasetRepository(dbContext, upload.TenantRegistryId,
                upload.CreatedUser);

            var name = await ResolveAvailableNameAsync(datasets, upload.Name, token).ConfigureAwait(false);

            await using var heartbeatContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            var heartbeats = new ExhaustiveInstanceDatasetUploadRepository(heartbeatContext);

            await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

            var datasetId = kind == DatasetKind.Csv
                ? (await datasets.InsertAsync(new ExhaustiveInstanceCsv
                {
                    Name = name, FileName = upload.Source,
                    StatusId = ExhaustiveInstanceDatasetRepository.StatusPending
                }, token).ConfigureAwait(false)).Id
                : (await datasets.InsertAsync(new ExhaustiveInstanceJson
                {
                    Name = name, SourceLabel = upload.Source,
                    StatusId = ExhaustiveInstanceDatasetRepository.StatusPending
                }, token).ConfigureAwait(false)).Id;

            var batch = new List<IDatasetRow>(RowBatchSize);

            using var content = new MemoryStream(file.Content, false);

            var report = kind == DatasetKind.Csv
                ? await DatasetCsvParser.ParseAsync(content, limits, SinkAsync, token).ConfigureAwait(false)
                : await DatasetJsonParser.ParseAsync(content, limits, SinkAsync, token).ConfigureAwait(false);

            if (!report.Success)
            {
                await dbContext.RollbackTransactionAsync(token).ConfigureAwait(false);

                await uploads.UpdateRunningToRejectedAsync(upload.Id, JsonSerializer.Serialize(
                    new ExhaustiveInstanceDatasetUploadReport
                    {
                        Errors = report.Errors, Warnings = report.Warnings
                    }), token).ConfigureAwait(false);

                await files.UpdateContentToEmptyAsync(upload.Id, token).ConfigureAwait(false);

                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"ExhaustiveInstanceDatasetUploadJob: upload {upload.Guid} rejected kind={kind} code={report.Errors.FirstOrDefault()?.Code}.");
                }

                return;
            }

            if (batch.Count > 0)
            {
                await datasets.InsertRowsAsync(kind, batch, token).ConfigureAwait(false);
            }

            await datasets.UpdateInspectionAsync(kind, datasetId, JsonSerializer.Serialize(report.Columns),
                    JsonSerializer.Serialize(new ExhaustiveInstanceDatasetMapper.DatasetStoredReport
                    {
                        Warnings = report.Warnings, BlankLineCount = report.BlankLineCount
                    }), report.RowCount, report.BytesRead,
                    kind == DatasetKind.Json
                        ? Convert.ToHexString(SHA256.HashData(file.Content)).ToLowerInvariant()
                        : report.Delimiter.ToString(), token)
                .ConfigureAwait(false);

            if (await uploads.UpdateRunningToSucceededAsync(upload.Id, datasetId, name, token)
                    .ConfigureAwait(false) == 0)
            {
                await dbContext.RollbackTransactionAsync(token).ConfigureAwait(false);

                return;
            }

            await files.UpdateContentToEmptyAsync(upload.Id, token).ConfigureAwait(false);
            await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);

            if (log.IsInfoEnabled)
            {
                log.Info(
                    $"ExhaustiveInstanceDatasetUploadJob: upload {upload.Guid} read into kind={kind} Id={datasetId} rows={report.RowCount} columns={report.Columns.Count}.");
            }

            return;

            async ValueTask SinkAsync(DatasetRow row, CancellationToken ct)
            {
                batch.Add(ExhaustiveInstanceDatasetRepository.NewRow(kind, datasetId, Guid.NewGuid(),
                    DatasetRowJson.Serialise(row.Cells)));

                if (batch.Count < RowBatchSize)
                {
                    return;
                }

                await datasets.InsertRowsAsync(kind, batch, ct).ConfigureAwait(false);
                batch.Clear();
                await heartbeats.UpdateHeartbeatAsync(upload.Id, ct).ConfigureAwait(false);
            }
        }

        internal static async Task<string> ResolveAvailableNameAsync(ExhaustiveInstanceDatasetRepository datasets,
            string name, CancellationToken token)
        {
            var baseName = name.Length > MaxNameBaseLength ? name[..MaxNameBaseLength] : name;
            var candidate = name;

            for (var suffix = 2;
                 await datasets.NameExistsAsync(candidate, null, null, token).ConfigureAwait(false);
                 suffix++)
            {
                candidate = $"{baseName} ({suffix})";
            }

            return candidate;
        }

        private async Task RollbackQuietlyAsync(DbContext dbContext)
        {
            if (dbContext.Transaction is null)
            {
                return;
            }

            try
            {
                await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error("ExhaustiveInstanceDatasetUploadJob: rollback failed", ex);
            }
        }
    }
}