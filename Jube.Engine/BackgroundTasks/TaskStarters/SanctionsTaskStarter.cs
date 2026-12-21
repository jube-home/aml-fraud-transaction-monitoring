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

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Case.Outbound;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Engine.Sanctions;
using Jube.Engine.Sanctions.Models;
using Jube.BackgroundJobs.PlatformHold;
using Jube.UploadScan;
using Jube.UploadScan.Exceptions;
using Microsoft.VisualBasic.FileIO;

namespace Jube.Engine.BackgroundTasks.TaskStarters
{
    using static Int32;
    using SanctionEntry = Sanctions.Models.SanctionEntry;

    public class SanctionsTaskStarter(Context.Context context)
    {
        internal static bool IsFailure(Exception ex, CancellationToken stop)
        {
            return ex is not OperationCanceledException || !stop.IsCancellationRequested;
        }

        public async Task StartAsync()
        {
            var job = context.Services.BackgroundJobs.Register("SanctionsTask");

            try
            {
                while (!context.Services.TaskCoordinator.CancellationToken.IsCancellationRequested)
                {
                    await PlatformHoldGate
                        .WaitAsync("SanctionsTask", context.Services.TaskCoordinator.CancellationToken)
                        .ConfigureAwait(false);

                    var run = job.Start();

                    try
                    {
                        var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                            context.Services.DynamicEnvironment.AppSettings("ConnectionString"), context.Services.Log);

                        try
                        {
                            if (context.Services.Log.IsDebugEnabled)
                            {
                                context.Services.Log.Debug(
                                    "Sanctions Cache Loader: Has opened the database connection for retrieving the Sanctions Cache and Stop Tokens.");
                            }

                            var changeMarker = await ReadChangeMarkerSafelyAsync(dbContext).ConfigureAwait(false);

                            await LoadSanctionsStopTokensAsync(context, dbContext).ConfigureAwait(false);
                            await LoadSanctionExemptionsAsync(context, dbContext).ConfigureAwait(false);
                            await LoadSanctionsEntriesAsync(context, dbContext).ConfigureAwait(false);
                            await LoadSanctionsFromFilesAsync(context, dbContext).ConfigureAwait(false);
                            await RunRescreenAsync(context, dbContext).ConfigureAwait(false);
                            context.Sanctions.SanctionsLoadedForStartup = true;
                            run.Dispose();

                            try
                            {
                                await dbContext.CloseAsync().ConfigureAwait(false);
                            }
                            finally
                            {
                                await dbContext.DisposeAsync().ConfigureAwait(false);
                            }

                            if (context.Services.Log.IsInfoEnabled)
                            {
                                context.Services.Log.Info(
                                    "Sanctions Cache Loader: Has finished entries load,  close the database connection and is waiting.");
                            }

                            await WaitForNextCycleAsync(changeMarker).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException)
                        {
                            try
                            {
                                await dbContext.CloseAsync().ConfigureAwait(false);
                            }
                            finally
                            {
                                await dbContext.DisposeAsync().ConfigureAwait(false);
                            }

                            throw;
                        }
                        catch (Exception ex)
                        {
                            try
                            {
                                await dbContext.CloseAsync().ConfigureAwait(false);
                            }
                            finally
                            {
                                await dbContext.DisposeAsync().ConfigureAwait(false);
                            }

                            run.Failed(ex);
                            run.Dispose();

                            context.Services.Log.Error($"Sanctions Cache Loader: Error {ex}");

                            await Task.Delay(
                                Parse(context.Services.DynamicEnvironment.AppSettings("SanctionLoaderWait")),
                                context.Services.TaskCoordinator.CancellationToken).ConfigureAwait(false);
                        }
                    }
                    finally
                    {
                        run.Dispose();
                    }
                }
            }
            catch (OperationCanceledException ex)
            {
                context.Services.Log.Info($"Graceful Cancellation SanctionsAsync: has produced an error {ex}");
            }
            catch (Exception ex)
            {
                context.Services.Log.Error($"SanctionsAsync: has produced an error {ex}");
            }
        }

        internal static int LightRefreshCount => Volatile.Read(ref lightRefreshCount);
        private static int lightRefreshCount;

        internal static Func<DbContext, CancellationToken, Task<string>> ChangeMarkerReader { get; set; } =
            (dbContext, token) => new SanctionEntryImportRepository(dbContext).GetChangeMarkerAsync(token);

        private async Task<string> ReadChangeMarkerSafelyAsync(DbContext dbContext)
        {
            try
            {
                return await ChangeMarkerReader(dbContext, context.Services.TaskCoordinator.CancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                context.Services.Log.Error($"Sanctions Cache Loader: could not read the import fingerprint {ex}");

                return null;
            }
        }

        private const int DefaultChangePollMilliseconds = 60000;

        internal static int ResolveChangePollMilliseconds(string setting)
        {
            return TryParse(setting, out var value) && value > 0 ? value : DefaultChangePollMilliseconds;
        }

        private async Task WaitForNextCycleAsync(string lastMarker)
        {
            var token = context.Services.TaskCoordinator.CancellationToken;
            var wait = Parse(context.Services.DynamicEnvironment.AppSettings("SanctionLoaderWait"));

            if (!context.Services.DynamicEnvironment.AppSettings("EnableSanctionLoaderChangePoll")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                await Task.Delay(wait, token).ConfigureAwait(false);

                return;
            }

            var poll = Math.Min(
                ResolveChangePollMilliseconds(
                    context.Services.DynamicEnvironment.AppSettings("SanctionLoaderChangePoll")),
                wait);

            var stopwatch = Stopwatch.StartNew();

            while (stopwatch.ElapsedMilliseconds < wait)
            {
                var remaining = wait - (int)stopwatch.ElapsedMilliseconds;
                await Task.Delay(Math.Min(poll, Math.Max(remaining, 0)), token).ConfigureAwait(false);

                await PlatformHoldGate.WaitAsync("SanctionsTask:ChangePoll", token).ConfigureAwait(false);

                lastMarker = await RefreshWhenChangedAsync(lastMarker).ConfigureAwait(false);
            }
        }

        private async Task<string> RefreshWhenChangedAsync(string lastMarker)
        {
            var token = context.Services.TaskCoordinator.CancellationToken;
            DbContext dbContext = null;

            try
            {
                dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                    context.Services.DynamicEnvironment.AppSettings("ConnectionString"), context.Services.Log);

                await LoadSanctionExemptionsAsync(context, dbContext).ConfigureAwait(false);

                var marker = await ChangeMarkerReader(dbContext, token).ConfigureAwait(false);

                if (marker == lastMarker)
                {
                    return lastMarker;
                }

                await LoadSanctionsStopTokensAsync(context, dbContext).ConfigureAwait(false);
                await LoadSanctionsEntriesAsync(context, dbContext).ConfigureAwait(false);
                await RunRescreenAsync(context, dbContext).ConfigureAwait(false);
                Interlocked.Increment(ref lightRefreshCount);

                if (context.Services.Log.IsInfoEnabled)
                {
                    context.Services.Log.Info(
                        $"Sanctions Cache Loader: A new import was seen ({marker}), the cache now holds {context.Sanctions.SanctionsEntries.Count} entries.");
                }

                return marker;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                context.Services.Log.Error($"Sanctions Cache Loader: the change poll has produced an error {ex}");

                return lastMarker;
            }
            finally
            {
                if (dbContext != null)
                {
                    try
                    {
                        try
                        {
                            await dbContext.CloseAsync().ConfigureAwait(false);
                        }
                        finally
                        {
                            await dbContext.DisposeAsync().ConfigureAwait(false);
                        }
                    }
                    catch (Exception ex)
                    {
                        context.Services.Log.Warn(
                            "Sanctions Cache Loader: closing the change poll connection has produced an error.", ex);
                    }
                }
            }
        }

        private static async Task LoadSanctionsEntriesAsync(Context.Context context, DbContext dbContext)
        {
            try
            {
                var repository = new SanctionEntryRepository(dbContext);

                if (context.Services.Log.IsDebugEnabled)
                {
                    context.Services.Log.Debug(
                        "Sanctions Cache Loader: Has instantiated the command object to return all Entries from the Sanctions Cache.");
                }

                var records = await repository.GetAsync(context.Services.TaskCoordinator.CancellationToken)
                    .ConfigureAwait(false);

                if (context.Services.Log.IsDebugEnabled)
                {
                    context.Services.Log.Debug(
                        "Sanctions Cache Loader: Has executed a reader to return all entries from the Sanctions Cache.");
                }

                var liveIds = new HashSet<int>();

                foreach (var record in records)
                {
                    context.Services.TaskCoordinator.CancellationToken.ThrowIfCancellationRequested();
                    liveIds.Add(record.Id);

                    try
                    {
                        if (context.Sanctions.SanctionsEntries.TryGetValue(record.Id, out var existing))
                        {
                            if (existing.SanctionEntrySourceId == (record.SanctionEntrySourceId ?? 0) &&
                                existing.SanctionEntryReference == (record.SanctionEntryReference ?? "NA"))
                            {
                                continue;
                            }
                        }

                        var sanctionEntry = new SanctionEntry
                        {
                            SanctionEntrySourceId = record.SanctionEntrySourceId ?? 0,
                            SanctionEntryReference = record.SanctionEntryReference ?? "NA"
                        };

                        var sanctionPayloadStrings = record.SanctionEntryElementValue
                            .Split([" "], StringSplitOptions.RemoveEmptyEntries)
                            .Select(SanctionEntryFileImporter.NormalizeElementValue)
                            .ToArray();

                        sanctionEntry.SanctionElementValue = sanctionPayloadStrings;

                        sanctionEntry.SanctionEntryId = record.Id;

                        context.Sanctions.SanctionsEntries[sanctionEntry.SanctionEntryId] = sanctionEntry;
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        context.Services.Log.Error($"Sanctions Cache Loader: Error loading a hash value {ex}");
                    }
                }

                foreach (var cachedId in context.Sanctions.SanctionsEntries.Keys.Where(id => !liveIds.Contains(id)))
                {
                    context.Sanctions.SanctionsEntries.TryRemove(cachedId, out _);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                context.Services.Log.Error($"LoadSanctionsEntriesAsync: has produced an error {ex}");
            }
        }

        private static async Task LoadSanctionsFromFilesAsync(Context.Context context, DbContext dbContext)
        {
            try
            {
                var sanctionEntriesSources = await GetSanctionsSourcesAsync(context, dbContext).ConfigureAwait(false);

                if (context.Services.DynamicEnvironment.AppSettings("EnableSanctionLoader")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
                {
                    var processSanctionEntriesSources = sanctionEntriesSources.ToList();

                    foreach (var processSanctionEntriesSource in processSanctionEntriesSources)
                    {
                        context.Services.TaskCoordinator.CancellationToken.ThrowIfCancellationRequested();

                        try
                        {
                            if (processSanctionEntriesSource.EnableHttpLocation)
                            {
                                var import = await StartImportAsync(dbContext,
                                    processSanctionEntriesSource.SanctionEntrySourceId,
                                    context.Services.TaskCoordinator.CancellationToken).ConfigureAwait(false);

                                try
                                {
                                    await using var stream = await SanctionListDownloader.DownloadAsync(
                                            GuardedHttpEndpoint.For(context.Services.DynamicEnvironment),
                                            processSanctionEntriesSource.HttpLocation,
                                            SanctionListDownloader.MaximumBytes, SanctionListDownloader.Timeout,
                                            context.Services.TaskCoordinator.CancellationToken)
                                        .ConfigureAwait(false);

                                    await SanctionFileScan.EnsureDownloadCleanAsync(UploadScanGateProvider.Current,
                                            stream, context.Services.TaskCoordinator.CancellationToken)
                                        .ConfigureAwait(false);

                                    if (context.Services.Log.IsInfoEnabled)
                                    {
                                        context.Services.Log.Info(
                                            $"Sanctions Loader: HTTP request successful for {processSanctionEntriesSource.HttpLocation}.");
                                    }

                                    using var tfp = new TextFieldParser(stream);

                                    tfp.Delimiters =
                                    [
                                        processSanctionEntriesSource.Delimiter
                                    ];

                                    if (context.Services.Log.IsInfoEnabled)
                                    {
                                        context.Services.Log.Info(
                                            "Sanctions Loader: Connection established, data downloaded, and opened with TextFieldParser.");
                                    }

                                    var (result, inserted, revived, unchanged) = await ProcessTextFieldParserAsync(
                                        context, dbContext, tfp, processSanctionEntriesSource,
                                        processSanctionEntriesSource.Skip, import.Id).ConfigureAwait(false);

                                    var removedCount = result.Completed
                                        ? await ReconcileSourceAsync(context, dbContext,
                                                processSanctionEntriesSource.SanctionEntrySourceId, result.Hashes)
                                            .ConfigureAwait(false)
                                        : 0;

                                    await CompleteImportAsync(dbContext, import, result, inserted, revived, unchanged,
                                            removedCount, context.Services.TaskCoordinator.CancellationToken)
                                        .ConfigureAwait(false);

                                    if (context.Services.Log.IsInfoEnabled)
                                    {
                                        context.Services.Log.Info(
                                            $"Sanctions Loader: Has made a connection to {processSanctionEntriesSource.HttpLocation} has finished using the Text Field Parser.");
                                    }
                                }
                                catch (Exception ex) when (IsFailure(ex,
                                                               context.Services.TaskCoordinator.CancellationToken))
                                {
                                    await FailImportAsync(dbContext, import, ex,
                                        context.Services.TaskCoordinator.CancellationToken).ConfigureAwait(false);

                                    throw;
                                }
                            }
                            else
                            {
                                if (Directory.Exists(processSanctionEntriesSource.DirectoryLocation)
                                    && processSanctionEntriesSource.EnableDirectoryLocation)
                                {
                                    var files = Directory.GetFiles(processSanctionEntriesSource.DirectoryLocation);

                                    if (files.Length > 0)
                                    {
                                        var import = await StartImportAsync(dbContext,
                                            processSanctionEntriesSource.SanctionEntrySourceId,
                                            context.Services.TaskCoordinator.CancellationToken).ConfigureAwait(false);

                                        try
                                        {
                                            var seenHashes = new HashSet<string>();
                                            var totalRows = 0;
                                            var rejectedRows = 0;
                                            var inserted = 0;
                                            var revived = 0;
                                            var unchanged = 0;
                                            var allCompleted = true;

                                            foreach (var fileWithinLoop in files)
                                            {
                                                context.Services.TaskCoordinator.CancellationToken
                                                    .ThrowIfCancellationRequested();

                                                try
                                                {
                                                    if (context.Services.Log.IsInfoEnabled)
                                                    {
                                                        context.Services.Log.Info(
                                                            "Sanctions Loader: Has loaded the database connection. Will now try and open it using the Text Field Parser.");
                                                    }

                                                    await using var scanned = await SanctionFileScan
                                                        .OpenCleanAsync(UploadScanGateProvider.Current, fileWithinLoop,
                                                            context.Services.TaskCoordinator.CancellationToken)
                                                        .ConfigureAwait(false);

                                                    using var tfp = new TextFieldParser(scanned);

                                                    tfp.Delimiters = [processSanctionEntriesSource.Delimiter];

                                                    var (result, fileInserted, fileRevived, fileUnchanged) =
                                                        await ProcessTextFieldParserAsync(context, dbContext, tfp,
                                                                processSanctionEntriesSource,
                                                                processSanctionEntriesSource.Skip, import.Id)
                                                            .ConfigureAwait(false);

                                                    allCompleted &= result.Completed;
                                                    seenHashes.UnionWith(result.Hashes);
                                                    totalRows += result.TotalRows;
                                                    rejectedRows += result.RejectedRows;
                                                    inserted += fileInserted;
                                                    revived += fileRevived;
                                                    unchanged += fileUnchanged;

                                                    if (context.Services.Log.IsInfoEnabled)
                                                    {
                                                        context.Services.Log.Info(
                                                            "Sanctions Loader: Has finished looping through the Sanctions and has closed the database connection and the file.");
                                                    }

                                                    if (context.Services.Log.IsInfoEnabled)
                                                    {
                                                        context.Services.Log.Info(
                                                            $"Sanctions Loader: Is about to delete {fileWithinLoop}.");
                                                    }

                                                    if (result.Completed)
                                                    {
                                                        tfp.Close();
                                                        File.Delete(fileWithinLoop);
                                                    }

                                                    if (context.Services.Log.IsInfoEnabled)
                                                    {
                                                        context.Services.Log.Info(
                                                            $"Sanctions Loader: Has deleted {fileWithinLoop}.");
                                                    }
                                                }
                                                catch (Exception ex) when (ex is not OperationCanceledException)
                                                {
                                                    allCompleted = false;

                                                    if (context.Services.Log.IsInfoEnabled)
                                                    {
                                                        context.Services.Log.Info(
                                                            $"Sanctions Loader: Error loading record {ex}");
                                                    }
                                                }
                                            }

                                            var removedCount = allCompleted
                                                ? await ReconcileSourceAsync(context, dbContext,
                                                        processSanctionEntriesSource.SanctionEntrySourceId, seenHashes)
                                                    .ConfigureAwait(false)
                                                : 0;

                                            await CompleteImportAsync(dbContext, import,
                                                    new SanctionEntryFileImportResult(seenHashes, totalRows,
                                                        rejectedRows, allCompleted),
                                                    inserted, revived, unchanged, removedCount,
                                                    context.Services.TaskCoordinator.CancellationToken)
                                                .ConfigureAwait(false);
                                        }
                                        catch (Exception ex) when (ex is not OperationCanceledException)
                                        {
                                            await FailImportAsync(dbContext, import, ex,
                                                    context.Services.TaskCoordinator.CancellationToken)
                                                .ConfigureAwait(false);

                                            throw;
                                        }
                                    }
                                }
                                else
                                {
                                    if (context.Services.Log.IsInfoEnabled)
                                    {
                                        context.Services.Log.Info(
                                            $"Sanctions Loader: Directory does not exist {processSanctionEntriesSource.DirectoryLocation} for {processSanctionEntriesSource.SanctionEntrySourceId}.");
                                    }
                                }
                            }
                        }
                        catch (Exception ex) when (IsFailure(ex, context.Services.TaskCoordinator.CancellationToken))
                        {
                            if (context.Services.Log.IsInfoEnabled)
                            {
                                context.Services.Log.Info(
                                    $"Sanctions Loader: Has made a connection to {processSanctionEntriesSource.HttpLocation} has created an error as {ex}.");
                            }
                        }
                    }
                }
                else
                {
                    if (context.Services.Log.IsInfoEnabled)
                    {
                        context.Services.Log.Info("Sanctions Loader: Sanctions loading is disabled on this server.");
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                context.Services.Log.Error($"LoadSanctionsFromFilesAsync: has produced an error {ex}");
            }
        }

        private static async Task<IEnumerable<SanctionEntriesSource>> GetSanctionsSourcesAsync(Context.Context context,
            DbContext dbContext)
        {
            var sanctionEntriesSources = new List<SanctionEntriesSource>();

            try
            {
                var repository = new SanctionEntrySourceRepository(dbContext);

                if (context.Services.Log.IsDebugEnabled)
                {
                    context.Services.Log.Debug(
                        "Sanctions Cache Loader: Has instantiated the command object to return all Sources for the Sanctions Cache.");
                }

                var records = await repository.GetAsync(context.Services.TaskCoordinator.CancellationToken)
                    .ConfigureAwait(false);

                if (context.Services.Log.IsDebugEnabled)
                {
                    context.Services.Log.Debug(
                        "Sanctions Cache Loader: Has executed a reader to return all Sources for the Sanctions Cache.");
                }

                foreach (var record in records)
                {
                    context.Services.TaskCoordinator.CancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        SanctionEntriesSource sanctionEntriesSource;

                        if (!context.Sanctions.SanctionsSources.TryGetValue(record.Id, out var source))
                        {
                            sanctionEntriesSource = new SanctionEntriesSource
                            {
                                SanctionEntrySourceId = record.Id
                            };

                            context.Sanctions.SanctionsSources.TryAdd(record.Id, sanctionEntriesSource);
                        }
                        else
                        {
                            sanctionEntriesSource = source;
                        }

                        sanctionEntriesSource.Name = record.Name ?? "";

                        if (record.Severity.HasValue)
                        {
                        }

                        if (record.EnableHttpLocation != null)
                        {
                            sanctionEntriesSource.EnableHttpLocation = record.EnableHttpLocation == 1;
                        }
                        else
                        {
                            sanctionEntriesSource.EnableHttpLocation = false;
                        }

                        if (record.EnableDirectoryLocation.HasValue)
                        {
                            sanctionEntriesSource.EnableDirectoryLocation = record.EnableDirectoryLocation == 1;
                        }
                        else
                        {
                            sanctionEntriesSource.EnableDirectoryLocation = false;
                        }

                        if (record.DirectoryLocation != null)
                        {
                            sanctionEntriesSource.DirectoryLocation = record.DirectoryLocation;
                        }

                        if (record.HttpLocation != null)
                        {
                            sanctionEntriesSource.HttpLocation = record.HttpLocation;
                        }

                        sanctionEntriesSource.Delimiter =
                            record.Delimiter.HasValue ? record.Delimiter.Value.ToString() : ",";

                        sanctionEntriesSource.Skip = record.Skip ?? 0;
                        sanctionEntriesSource.AliasIndex = record.AliasIndex;
                        sanctionEntriesSource.AliasSeparator = record.AliasSeparator;
                        sanctionEntriesSource.FilterIndex = record.FilterIndex;
                        sanctionEntriesSource.FilterValues = record.FilterValues;

                        if (record.MultiPartStringIndex != null)
                        {
                            sanctionEntriesSource.MultiPartStringIndex = record.MultiPartStringIndex;
                        }

                        if (record.ReferenceIndex.HasValue)
                        {
                            sanctionEntriesSource.ReferenceIndex = record.ReferenceIndex.Value;
                        }

                        sanctionEntriesSource.SanctionEntrySourceId = record.Id;

                        sanctionEntriesSources.Add(sanctionEntriesSource);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        context.Services.Log.Error($"Sanctions Cache Loader: has created an error as {ex}.");
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                context.Services.Log.Error($"GetSanctionsSourcesAsync: has produced an error {ex}");
            }

            return sanctionEntriesSources;
        }

        private static async Task RunRescreenAsync(Context.Context context, DbContext dbContext)
        {
            var environment = context.Services.DynamicEnvironment;

            if (!environment.AppSettings("EnableSanctionRescreen").Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                var token = context.Services.TaskCoordinator.CancellationToken;
                var runRepository = new SanctionRescreenRunRepository(dbContext);
                var entryRepository = new SanctionEntryRepository(dbContext);

                var watermark = await runRepository.GetMaxUpToImportIdCompletedOnlyAsync(token)
                    .ConfigureAwait(false);

                var latest = await entryRepository.GetMaxLastImportIdAsync(token).ConfigureAwait(false);

                if (watermark < 0)
                {
                    var first = await runRepository
                        .InsertAsync(new SanctionRescreenRun { UpToImportId = latest }, token).ConfigureAwait(false);

                    await runRepository.UpdateAsync(first, token).ConfigureAwait(false);

                    context.Services.Log.Info(
                        $"Sanctions Rescreen: switched on, so the existing list ({latest}) is the starting point and only later changes are rescreened.");

                    return;
                }

                if (latest <= watermark)
                {
                    return;
                }

                var changed = (await entryRepository.GetIdsByLastImportIdAfterAsync(watermark, token)
                        .ConfigureAwait(false))
                    .ToHashSet();

                var checks = context.Tasks.EntityAnalysisModelManager.Context.EntityAnalysisModels
                    .ActiveEntityAnalysisModels.Values
                    .SelectMany(model => model.Snapshot.EntityAnalysisModelSanctions,
                        (model, check) => new RescreenCheck(model.Instance.TenantRegistryId, model.Instance.Id,
                            check.MultipartStringDataName, check.Distance, check.MaxDistanceRatio,
                            check.MaxCoverageRatio, check.MatchAlgorithmId, check.MinimumSimilarity,
                            check.Transliterate))
                    .ToList();

                var run = await SanctionRescreen.RunAsync(dbContext, [.. checks.Distinct()],
                        context.Sanctions.SanctionsEntries, changed, context.Sanctions.SanctionsStopTokens,
                        Parse(environment.AppSettings("SanctionRescreenDays")),
                        Parse(environment.AppSettings("SanctionRescreenMaximumNames")), DateTime.UtcNow, latest, token)
                    .ConfigureAwait(false);

                context.Services.Log.Info(
                    $"Sanctions Rescreen: {run.EntriesConsidered} changed entries against {run.NamesScreened} recently screened names found {run.Hits} new matches.");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                context.Services.Log.Error($"Sanctions Rescreen: has produced an error {ex}");
            }
        }

        private static async Task LoadSanctionExemptionsAsync(Context.Context context, DbContext dbContext)
        {
            try
            {
                var approved = await new SanctionExemptionRepository(dbContext)
                    .GetApprovedAllTenantsAsync(context.Services.TaskCoordinator.CancellationToken)
                    .ConfigureAwait(false);

                SanctionExemptionSet.Shared.Replace(SanctionExemptionSet.InForce(approved.Select(a =>
                    new ApprovedSanctionExemption(a.Id, a.TenantRegistryId, a.NameKey, a.SanctionEntrySourceId,
                        a.SanctionEntryReference, a.ExpiryDate)), DateTime.UtcNow));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                context.Services.Log.Error($"Sanctions Cache Loader: the exemptions could not be loaded as {ex}");
            }
        }

        private static async Task LoadSanctionsStopTokensAsync(Context.Context context, DbContext dbContext)
        {
            try
            {
                var repository = new SanctionStopTokenRepository(dbContext);

                if (context.Services.Log.IsDebugEnabled)
                {
                    context.Services.Log.Debug(
                        "Sanctions Cache Loader: Has instantiated the command object to return all Stop Tokens for the Sanctions Cache.");
                }

                var records = await repository.GetAsync(context.Services.TaskCoordinator.CancellationToken)
                    .ConfigureAwait(false);

                if (context.Services.Log.IsDebugEnabled)
                {
                    context.Services.Log.Debug(
                        "Sanctions Cache Loader: Has executed a reader to return all Stop Tokens for the Sanctions Cache.");
                }

                var liveStopTokens = new List<(string Token, byte Category)>();

                foreach (var record in records)
                {
                    context.Services.TaskCoordinator.CancellationToken.ThrowIfCancellationRequested();

                    if (string.IsNullOrWhiteSpace(record.Token))
                    {
                        if (context.Services.Log.IsDebugEnabled)
                        {
                            context.Services.Log.Debug(
                                $"Sanctions Cache Loader: Stop Token id {record.Id} is null or whitespace and has been skipped.");
                        }

                        continue;
                    }

                    liveStopTokens.Add((record.Token, record.CategoryId ?? 1));
                }

                SanctionStopTokenSynchroniser.Synchronise(context.Sanctions.SanctionsStopTokens, liveStopTokens);

                if (context.Services.Log.IsDebugEnabled)
                {
                    context.Services.Log.Debug(
                        $"Sanctions Cache Loader: Has loaded {context.Sanctions.SanctionsStopTokens.Count} Stop Tokens for the Sanctions Cache.");
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                context.Services.Log.Error($"GetSanctionsStopTokensAsync: has produced an error {ex}");
            }
        }

        private static async Task<int> ReconcileSourceAsync(Context.Context context, DbContext dbContext,
            int sanctionEntrySourceId, HashSet<string> seenHashes)
        {
            var repository = new SanctionEntryRepository(dbContext);

            var removed = await SanctionEntryFileImporter.ReconcileRemovedAsync(repository, sanctionEntrySourceId,
                seenHashes, "Sanctions Loader", context.Services.Log,
                context.Services.TaskCoordinator.CancellationToken).ConfigureAwait(false);

            foreach (var entry in removed)
            {
                context.Sanctions.SanctionsEntries.TryRemove(entry.Id, out _);
            }

            return removed.Count;
        }

        private static Task<SanctionEntryImport> StartImportAsync(DbContext dbContext,
            int sanctionEntrySourceId, CancellationToken token)
        {
            var repository = new SanctionEntryImportRepository(dbContext);

            return repository.InsertAsync(new SanctionEntryImport
            {
                SanctionEntrySourceId = sanctionEntrySourceId,
                Guid = Guid.NewGuid(),
                StatusId = (short)SanctionEntryImportStatus.Running,
                StartDate = DateTime.UtcNow,
                CreatedUser = "Sanctions Loader",
                CreatedDate = DateTime.UtcNow
            }, token);
        }

        private static Task CompleteImportAsync(DbContext dbContext, SanctionEntryImport import,
            SanctionEntryFileImportResult result, int inserted, int revived, int unchanged, int removed,
            CancellationToken token)
        {
            import.EndDate = DateTime.UtcNow;
            import.TotalRows = result.TotalRows;
            import.InsertedCount = inserted;
            import.RevivedCount = revived;
            import.UnchangedCount = unchanged;
            import.RemovedCount = removed;
            import.RejectedCount = result.RejectedRows;
            import.Successful = (byte)(result.Completed ? 1 : 0);

            import.StatusId = (short)(result.Completed
                ? SanctionEntryImportStatus.Succeeded
                : SanctionEntryImportStatus.Failed);

            if (!result.Completed)
            {
                import.ErrorMessage = "The list could not be read to the end; nothing was delisted.";
            }

            return new SanctionEntryImportRepository(dbContext).UpdateAsync(import, token);
        }

        private static Task FailImportAsync(DbContext dbContext, SanctionEntryImport import, Exception ex,
            CancellationToken token)
        {
            import.EndDate = DateTime.UtcNow;
            import.Successful = 0;
            import.StatusId = (short)SanctionEntryImportStatus.Failed;
            import.ErrorMessage = ex is UploadScanRefusedException
                ? "The list was not accepted by the malware scan."
                : ex.Message;

            return new SanctionEntryImportRepository(dbContext).UpdateAsync(import, token);
        }

        private static async Task<(SanctionEntryFileImportResult Result, int Inserted, int Revived, int Unchanged)>
            ProcessTextFieldParserAsync(Context.Context context, DbContext dbContext, TextFieldParser tfp,
                SanctionEntriesSource processSanctionEntriesSource, int skip, int sanctionEntryImportId)
        {
            var repository = new SanctionEntryRepository(dbContext);
            var rejectionRepository = new SanctionEntryRejectionRepository(dbContext);

            var inserted = 0;
            var revived = 0;
            var unchanged = 0;

            var result = await SanctionEntryFileImporter.ImportAsync(tfp,
                processSanctionEntriesSource.SanctionEntrySourceId,
                processSanctionEntriesSource.MultiPartStringIndex, processSanctionEntriesSource.ReferenceIndex, skip,
                processSanctionEntriesSource.FileOptions,
                async (record, token) =>
                {
                    var insert = new Data.Poco.SanctionEntry
                    {
                        SanctionEntryElementValue = record.ElementValue,
                        SanctionEntrySourceId = processSanctionEntriesSource.SanctionEntrySourceId,
                        SanctionPayload = record.Payload,
                        SanctionEntryReference = record.Reference,
                        SanctionEntryHash = record.Hash
                    };

                    var (persisted, outcome) = await repository.UpsertAsync(insert, sanctionEntryImportId, token)
                        .ConfigureAwait(false);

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

                    var sanctionEntry = new SanctionEntry
                    {
                        SanctionEntrySourceId = processSanctionEntriesSource.SanctionEntrySourceId,
                        SanctionEntryReference = !string.IsNullOrEmpty(record.Reference) ? record.Reference : "NA",
                        SanctionElementValue =
                        [
                            .. record.ElementValue
                                .Split([" "], StringSplitOptions.RemoveEmptyEntries)
                                .Select(SanctionEntryFileImporter.NormalizeElementValue)
                        ],
                        SanctionEntryId = persisted.Id
                    };

                    if (context.Sanctions.SanctionsEntries.TryAdd(persisted.Id, sanctionEntry))
                    {
                        if (context.Services.Log.IsInfoEnabled)
                        {
                            context.Services.Log.Info(
                                $"Sanctions Loader: Has loaded records with value of {record.ElementValue} for source {processSanctionEntriesSource.SanctionEntrySourceId} with reference of {record.Reference} and a hash value of {record.Hash}.");
                        }
                    }
                    else if (context.Services.Log.IsInfoEnabled)
                    {
                        context.Services.Log.Info(
                            $"Sanctions Loader: Has not reloaded records with value of {record.ElementValue} for source {processSanctionEntriesSource.SanctionEntrySourceId} with reference of {record.Reference} and a hash value of {record.Hash} as already exists.");
                    }
                },
                async (rejection, token) =>
                {
                    await rejectionRepository.InsertAsync(new SanctionEntryRejection
                    {
                        SanctionEntryImportId = sanctionEntryImportId,
                        SanctionEntrySourceId = processSanctionEntriesSource.SanctionEntrySourceId,
                        RowNumber = rejection.RowNumber,
                        RawData = rejection.RawData,
                        ReasonId = (int)rejection.ReasonId,
                        CreatedDate = DateTime.UtcNow
                    }, token).ConfigureAwait(false);
                },
                context.Services.Log,
                context.Services.TaskCoordinator.CancellationToken).ConfigureAwait(false);

            return (result, inserted, revived, unchanged);
        }
    }
}