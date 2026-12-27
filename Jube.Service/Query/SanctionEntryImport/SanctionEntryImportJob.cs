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
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetNextSanctionEntryImportQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Engine.Sanctions;
using log4net;
using Microsoft.VisualBasic.FileIO;
using SanctionEntryFileOptions = Jube.Engine.Sanctions.Models.SanctionEntryFileOptions;

namespace Jube.Service.Query.SanctionEntryImport
{
    public sealed class SanctionEntryImportJob(ConnectionStringSource connectionString, ILog log)
    {
        public const string StaleError = "The node importing the file stopped before it finished.";
        public const string FailedError = "The import could not be completed.";
        public const string IncompleteError = "The file could not be read to the end; nothing was delisted.";
        public const string MissingFileError = "The uploaded file was no longer held when the import began.";

        private const int HeartbeatEveryRows = 500;

        public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(5);

        public async Task<bool> RunNextAsync(string claimedBy, CancellationToken token = default)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            var imports = new SanctionEntryImportRepository(dbContext);

            await imports
                .UpdateStaleToFailedAsync(PlatformHoldStale.Cutoff(DateTime.UtcNow, StaleAfter), StaleError, token)
                .ConfigureAwait(false);

            var claimed = await new GetNextSanctionEntryImportQuery(dbContext, claimedBy).ExecuteAsync(token)
                .ConfigureAwait(false);

            if (claimed is null)
            {
                return false;
            }

            var import = await imports.GetByIdAsync(claimed.Id, token).ConfigureAwait(false);

            if (import is null)
            {
                return false;
            }

            var files = new SanctionEntryImportFileRepository(dbContext);

            try
            {
                await RunAsync(dbContext, imports, files, import, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"SanctionEntryImportJob: import {import.Guid} failed.", ex);

                await FailAsync(imports, import, FailedError).ConfigureAwait(false);
            }

            await files.UpdateContentToEmptyAsync(import.Id, CancellationToken.None).ConfigureAwait(false);

            return true;
        }

        private async Task RunAsync(DbContext dbContext, SanctionEntryImportRepository imports,
            SanctionEntryImportFileRepository files, Data.Poco.SanctionEntryImport import, CancellationToken token)
        {
            var source = import.SanctionEntrySourceId is { } sourceId
                ? await new SanctionEntrySourceRepository(dbContext).GetByIdAsync(sourceId, token).ConfigureAwait(false)
                : null;

            var file = await files.GetBySanctionEntryImportIdAsync(import.Id, token).ConfigureAwait(false);

            if (source?.Delimiter is null || file is null || file.Content.Length == 0)
            {
                await FailAsync(imports, import, source?.Delimiter is null ? FailedError : MissingFileError)
                    .ConfigureAwait(false);

                return;
            }

            var entries = new SanctionEntryRepository(dbContext);
            var rejections = new SanctionEntryRejectionRepository(dbContext);
            var inserted = 0;
            var revived = 0;
            var unchanged = 0;
            var handled = 0;

            using var content = new MemoryStream(file.Content, false);
            using var parser = new TextFieldParser(content);

            parser.Delimiters = [source.Delimiter.Value.ToString()];
            parser.TextFieldType = FieldType.Delimited;

            var result = await SanctionEntryFileImporter.ImportAsync(parser, source.Id, source.MultiPartStringIndex,
                source.ReferenceIndex, source.Skip ?? 0,
                new SanctionEntryFileOptions(source.AliasIndex, source.AliasSeparator, source.FilterIndex,
                    source.FilterValues),
                async (record, ct) =>
                {
                    var (_, outcome) = await entries.UpsertAsync(new SanctionEntry
                    {
                        SanctionEntryElementValue = record.ElementValue,
                        SanctionEntrySourceId = source.Id,
                        SanctionPayload = record.Payload,
                        SanctionEntryReference = record.Reference,
                        SanctionEntryHash = record.Hash,
                        CreatedDate = DateTime.UtcNow,
                        CreatedUser = import.CreatedUser
                    }, import.Id, ct).ConfigureAwait(false);

                    switch (outcome)
                    {
                        case SanctionEntryUpsertOutcome.Inserted:
                            inserted++;
                            break;
                        case SanctionEntryUpsertOutcome.Revived:
                            revived++;
                            break;
                        case SanctionEntryUpsertOutcome.Unchanged:
                        default:
                            unchanged++;
                            break;
                    }

                    if (++handled % HeartbeatEveryRows == 0)
                    {
                        await imports.UpdateHeartbeatAsync(import.Id, ct).ConfigureAwait(false);
                    }
                },
                async (rejection, ct) =>
                {
                    await rejections.InsertAsync(new SanctionEntryRejection
                    {
                        SanctionEntryImportId = import.Id,
                        SanctionEntrySourceId = source.Id,
                        RowNumber = rejection.RowNumber,
                        RawData = rejection.RawData,
                        ReasonId = (int)rejection.ReasonId,
                        CreatedDate = DateTime.UtcNow
                    }, ct).ConfigureAwait(false);
                },
                log,
                token).ConfigureAwait(false);

            IReadOnlyCollection<SanctionEntry> removed = [];

            if (result.Completed)
            {
                await imports.UpdateHeartbeatAsync(import.Id, token).ConfigureAwait(false);

                removed = await SanctionEntryFileImporter.ReconcileRemovedAsync(entries, source.Id, result.Hashes,
                    import.CreatedUser, log, token).ConfigureAwait(false);
            }

            import.EndDate = DateTime.UtcNow;
            import.HeartbeatDate = import.EndDate;
            import.TotalRows = result.TotalRows;
            import.InsertedCount = inserted;
            import.RevivedCount = revived;
            import.UnchangedCount = unchanged;
            import.RemovedCount = removed.Count;
            import.RejectedCount = result.RejectedRows;
            import.Successful = (byte)(result.Completed ? 1 : 0);

            import.StatusId = (short)(result.Completed
                ? SanctionEntryImportStatus.Succeeded
                : SanctionEntryImportStatus.Failed);

            import.ErrorMessage = result.Completed ? null : IncompleteError;

            await imports.UpdateAsync(import, token).ConfigureAwait(false);

            if (log.IsInfoEnabled)
            {
                log.Info(
                    $"SanctionEntryImportJob: import {import.Guid} of source {source.Id} read {result.TotalRows} row(s): {inserted} inserted, {revived} revived, {unchanged} unchanged, {removed.Count} removed, {result.RejectedRows} rejected, completed={result.Completed}.");
            }
        }

        private static Task FailAsync(SanctionEntryImportRepository imports, Data.Poco.SanctionEntryImport import,
            string error)
        {
            import.EndDate = DateTime.UtcNow;
            import.Successful = 0;
            import.StatusId = (short)SanctionEntryImportStatus.Failed;
            import.ErrorMessage = error;

            return imports.UpdateAsync(import, CancellationToken.None);
        }
    }
}