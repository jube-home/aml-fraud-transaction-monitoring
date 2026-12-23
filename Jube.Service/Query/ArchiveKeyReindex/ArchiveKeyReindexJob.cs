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
using System.Diagnostics;
using ArchiveKeyReindexRow = Jube.Data.Poco.ArchiveKeyReindex;
using Jube.Data.Context;
using Jube.Data.Query.GetArchiveKeyReindexArchiveSizeQuery;
using Jube.Data.Query.GetArchiveKeyReindexBoundaryQuery;
using Jube.Data.Query.GetArchiveKeyReindexSampleQuery;
using Jube.Data.Query.ReleaseAdvisoryLockByKeyQuery;
using Jube.Data.Query.TryAcquireAdvisoryLockByKeyQuery;
using Jube.Data.Query.UpsertArchiveKeyReindexBatchQuery;
using Jube.Data.Repository;
using Jube.Service.Query.ArchiveKeyReindex.Models;
using log4net;

namespace Jube.Service.Query.ArchiveKeyReindex
{
    public sealed class ArchiveKeyReindexJob(
        ConnectionStringSource connectionString,
        ILog log,
        ArchiveKeyReindexOptions options)
    {
        public const long AdvisoryLockKey = 7304012;
        public const int SampleSize = 500;
        public const int FullSampleBelowRows = 1_000_000;
        public const double SampleRows = 20_000;

        public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(5);

        private static readonly ArchiveKeyReindexWalkSummary idle = new(false, 0, 0, 0, 0, false);

        private readonly ArchiveKeyReindexReconciler reconciler = new(connectionString, log);

        public async Task<ArchiveKeyReindexCycleSummary> RunCycleAsync(string claimedBy,
            CancellationToken token = default)
        {
            ArchiveKeyReindexReconcileSummary reconcile;

            try
            {
                reconcile = await reconciler.ReconcileAsync(DateTime.UtcNow, options.SettleSeconds, token)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !token.IsCancellationRequested)
            {
                log.Error("ArchiveKeyReindexJob: the reconcile of declared Archive Keys failed.", ex);

                reconcile = new ArchiveKeyReindexReconcileSummary(true, 0, 0, 0, 0);
            }

            var walk = await WalkAsync(claimedBy, token).ConfigureAwait(false);

            return new ArchiveKeyReindexCycleSummary(reconcile, walk);
        }

        public async Task<ArchiveKeyReindexWalkSummary> WalkAsync(string claimedBy, CancellationToken token = default)
        {
            await using var lockContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            if (!await new TryAcquireAdvisoryLockByKeyQuery(lockContext).ExecuteAsync(AdvisoryLockKey, token)
                    .ConfigureAwait(false))
            {
                return idle with { Blocked = true };
            }

            try
            {
                return await WalkLockedAsync(claimedBy, token).ConfigureAwait(false);
            }
            finally
            {
                await UnlockAsync(lockContext).ConfigureAwait(false);
            }
        }

        private async Task<ArchiveKeyReindexWalkSummary> WalkLockedAsync(string claimedBy, CancellationToken token)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            dbContext.CommandTimeout = options.CommandTimeoutSeconds;

            var repository = new ArchiveKeyReindexRepository(dbContext);
            var now = DateTime.UtcNow;

            var claimable = await repository.GetClaimableAsync(now, PlatformHoldStale.Cutoff(now, StaleAfter), token)
                .ConfigureAwait(false);

            if (claimable.Count == 0)
            {
                return idle;
            }

            var size = await new GetArchiveKeyReindexArchiveSizeQuery(dbContext).ExecuteAsync(token)
                .ConfigureAwait(false);

            foreach (var row in claimable)
            {
                await repository.UpdateToRunningAsync(row.Id, claimedBy, now, IsResume(row), size.HighWaterMarkId,
                    token).ConfigureAwait(false);
            }

            var cohort = await repository.GetRunningByClaimedByAsync(claimedBy, token).ConfigureAwait(false);

            if (cohort.Count == 0)
            {
                return idle;
            }

            var batches = 0;
            var watch = Stopwatch.StartNew();

            try
            {
                var lo = cohort.Min(m => m.LastArchiveId);
                var highWaterMark = cohort.Max(m => m.HighWaterMarkId);
                var models = cohort.Select(s => s.EntityAnalysisModelId).Distinct().ToArray();
                var boundary = new GetArchiveKeyReindexBoundaryQuery(dbContext);
                var upsert = new UpsertArchiveKeyReindexBatchQuery(dbContext);

                while (lo < highWaterMark)
                {
                    token.ThrowIfCancellationRequested();
                    await PlatformHoldGate.WaitWithinRunAsync("ArchiveKeyReindexJob:Batch", token)
                        .ConfigureAwait(false);

                    var hi = await boundary.ExecuteAsync(lo, highWaterMark, models, options.BatchSize, token)
                        .ConfigureAwait(false);

                    if (hi is null)
                    {
                        break;
                    }

                    await upsert.ExecuteAsync(lo, hi.Value, DateTime.UtcNow, token).ConfigureAwait(false);

                    lo = hi.Value;
                    batches++;

                    if (lo >= highWaterMark)
                    {
                        break;
                    }

                    if (watch.Elapsed >= TimeSpan.FromSeconds(options.CycleSeconds))
                    {
                        await repository.UpdateToReleasedAsync(claimedBy, CancellationToken.None)
                            .ConfigureAwait(false);

                        return new ArchiveKeyReindexWalkSummary(false, cohort.Count, batches, 0, 0, true);
                    }

                    if (options.PauseMilliseconds > 0)
                    {
                        await Task.Delay(options.PauseMilliseconds, token).ConfigureAwait(false);
                    }
                }

                await repository.UpdateToFinishedCursorAsync(claimedBy, DateTime.UtcNow, token)
                    .ConfigureAwait(false);

                var indexed = await SampleAsync(dbContext, repository, cohort, size, claimedBy, token)
                    .ConfigureAwait(false);

                return new ArchiveKeyReindexWalkSummary(false, cohort.Count, batches, indexed, 0, false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                await repository.UpdateToReleasedAsync(claimedBy, CancellationToken.None).ConfigureAwait(false);

                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                var code = ArchiveKeyReindexErrorCodes.Of(ex);

                log.Error($"ArchiveKeyReindexJob: the walk of Archive failed with {code}.", ex);

                var failed = await repository.UpdateToFailedAsync(claimedBy, code, DateTime.UtcNow,
                    CancellationToken.None).ConfigureAwait(false);

                return new ArchiveKeyReindexWalkSummary(false, cohort.Count, batches, 0, failed, false);
            }
        }

        private async Task<int> SampleAsync(DbContext dbContext, ArchiveKeyReindexRepository repository,
            List<ArchiveKeyReindexRow> cohort, GetArchiveKeyReindexArchiveSizeQueryDto size, string claimedBy,
            CancellationToken token)
        {
            var percent = size.EstimatedRows < FullSampleBelowRows
                ? 100d
                : Math.Clamp(100d * SampleRows / size.EstimatedRows, 1d, 100d);

            var query = new GetArchiveKeyReindexSampleQuery(dbContext);
            var indexed = 0;

            foreach (var row in cohort)
            {
                token.ThrowIfCancellationRequested();

                var sample = await query.ExecuteAsync(row.Id, percent, SampleSize, token).ConfigureAwait(false);

                indexed += await repository.UpdateToIndexedAsync(row.Id, claimedBy, sample.Compared,
                    sample.Mismatched, DateTime.UtcNow, token).ConfigureAwait(false);

                if (sample.Mismatched > 0 && log.IsWarnEnabled)
                {
                    log.Warn(
                        $"ArchiveKeyReindexJob: {sample.Mismatched} of {sample.Compared} sampled keys of field {row.Id} disagree with the archived JSON.");
                }
            }

            return indexed;
        }

        private static bool IsResume(ArchiveKeyReindexRow row)
        {
            return row is { StartedDate: not null, CompletedDate: null, HighWaterMarkId: > 0 };
        }

        private async Task UnlockAsync(DbContext lockContext)
        {
            try
            {
                await new ReleaseAdvisoryLockByKeyQuery(lockContext)
                    .ExecuteAsync(AdvisoryLockKey, CancellationToken.None)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn(
                    "ArchiveKeyReindexJob: releasing the advisory lock failed; it is released when the connection closes.",
                    ex);
            }
        }
    }
}