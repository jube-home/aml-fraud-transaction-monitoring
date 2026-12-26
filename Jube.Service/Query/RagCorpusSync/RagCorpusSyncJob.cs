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

using System.Diagnostics;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetRagCorpusSyncChunksQuery;
using Jube.Data.Query.ReleaseAdvisoryLockByKeyQuery;
using Jube.Data.Query.RemoveRagCorpusChunkBatchQuery;
using Jube.Data.Query.TryAcquireAdvisoryLockByKeyQuery;
using Jube.Data.Query.UpdateRagCorpusChunkMetadataBatchQuery;
using Jube.Data.Query.UpsertRagCorpusChunkBatchQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Rag.Building;
using Jube.Rag.Building.Models;
using Jube.Rag.Reading;
using Jube.Rag.Reading.Exceptions;
using Jube.Rag.Reading.Models;
using Jube.Service.Exceptions.RagCorpusSync;
using Jube.Service.Query.ArchiveKeyReindex;
using Jube.Service.Query.RagCorpusSync.Models;
using log4net;

namespace Jube.Service.Query.RagCorpusSync
{
    public sealed class RagCorpusSyncJob(
        ConnectionStringSource connectionString,
        ILog log,
        RagCorpusSyncOptions options,
        string corpusDirectory,
        string hostName,
        Action<RagCorpusSyncProgress>? progress = null,
        Action<string>? console = null)
    {
        public const long AdvisoryLockKey = 7304031;

        private static readonly RagCorpusSyncCounters empty = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

        private void Say(string line)
        {
            log.Info($"RagCorpusSyncJob: {line}");
            console?.Invoke($"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} RAG corpus sync: {line}");
        }

        public async Task<RagCorpusSyncResult> RunAsync(CancellationToken token = default)
        {
            await using var lockContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            if (!await new TryAcquireAdvisoryLockByKeyQuery(lockContext).ExecuteAsync(AdvisoryLockKey, token)
                    .ConfigureAwait(false))
            {
                Say("another node holds the RAG corpus sync lock, so this node leaves the sync to it.");

                return new RagCorpusSyncResult(RagCorpusSyncOutcome.LockNotAcquired, null, null, string.Empty, empty);
            }

            try
            {
                return await RunLockedAsync(token).ConfigureAwait(false);
            }
            finally
            {
                await UnlockAsync(lockContext).ConfigureAwait(false);
            }
        }

        private async Task<RagCorpusSyncResult> RunLockedAsync(CancellationToken token)
        {
            var watch = Stopwatch.StartNew();

            var digest = Directory.Exists(corpusDirectory)
                ? await Task.Run(() => RagCorpusDigest.Compute(corpusDirectory), token).ConfigureAwait(false)
                : string.Empty;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            dbContext.CommandTimeout = options.CommandTimeoutSeconds;

            await using var runContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            var runs = new RagHashRepository(runContext);

            var latest = await runs.GetLatestAppliedAsync(token).ConfigureAwait(false);

            if (digest.Length > 0 && latest is not null && latest.Sha256 == digest)
            {
                Say(
                    $"the corpus digest {digest[..12]} is the corpus already applied by {latest.HostName}, so there is nothing to do ({watch.ElapsedMilliseconds} ms to digest the directory).");

                return new RagCorpusSyncResult(RagCorpusSyncOutcome.InStep, null, latest.Id, digest, empty);
            }

            var now = DateTime.UtcNow;

            await runs.UpdateAbandonedToCancelledAsync(now, token).ConfigureAwait(false);

            var row = await runs.InsertAsync(new RagHash
            {
                Guid = Guid.NewGuid(),
                HostName = hostName,
                Sha256 = digest,
                StatusId = (short)RagCorpusSyncStatus.Running,
                StartedDate = now,
                UpdatedDate = now
            }, token).ConfigureAwait(false);

            var run = new RagCorpusSyncRun(row, runs, log, progress, options.ProgressSeconds, Say);

            Say(
                $"START host {hostName}; corpus directory {corpusDirectory}; digest {(digest.Length > 0 ? digest[..12] : "(none)")}.");

            run.StartTicker();

            try
            {
                await ApplyAsync(dbContext, runs, run, digest, latest, token).ConfigureAwait(false);

                await run.AppliedAsync(token).ConfigureAwait(false);

                var done = run.Counters();

                Say(done.PendingCount == 0
                    ? $"COMPLETE: the corpus is applied after {watch.Elapsed.TotalSeconds:F1} seconds and every chunk has a vector."
                    : $"COMPLETE: the corpus is applied after {watch.Elapsed.TotalSeconds:F1} seconds; {done.PendingCount} chunks have no vector in the corpus and are found by their text until the corpus is embedded at build time.");

                return new RagCorpusSyncResult(RagCorpusSyncOutcome.Applied, null, run.Id, digest, done);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                await run.FailedAsync(RagCorpusSyncFailure.Cancelled).ConfigureAwait(false);

                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                var failure = Classify(ex);

                if (failure == RagCorpusSyncFailure.DatabaseFailure)
                {
                    Say(
                        $"FAILED: the sync stopped on a database failure (SQLSTATE {ArchiveKeyReindexErrorCodes.Of(ex)}, {ex.GetType().Name}); nothing further was written.");
                    log.Error(
                        $"RagCorpusSyncJob: the sync stopped on a database failure (SQLSTATE {ArchiveKeyReindexErrorCodes.Of(ex)}, {ex.GetType().Name}).");
                }
                else
                {
                    Say($"FAILED: the sync stopped and wrote nothing further: {failure}.");
                }

                await run.FailedAsync(failure).ConfigureAwait(false);

                return new RagCorpusSyncResult(RagCorpusSyncOutcome.Failed, failure, run.Id, digest, run.Counters());
            }
        }

        private async Task ApplyAsync(DbContext dbContext, RagHashRepository runs, RagCorpusSyncRun run,
            string digest, RagHash? latest, CancellationToken token)
        {
            if (!options.Force && latest is not null && latest.Sha256 != digest
                && await runs.AnyAppliedAsync(digest, token).ConfigureAwait(false))
            {
                throw new RagCorpusSyncException(RagCorpusSyncFailure.Superseded);
            }

            var phase = Stopwatch.StartNew();

            run.Enter(RagCorpusSyncPhase.Reading);

            var snapshot = await Task.Run(() => RagCorpusReader.Load(corpusDirectory, (total, read) =>
                run.Change(r =>
                {
                    r.FileCount = total;
                    r.FilesRead = Math.Max(r.FilesRead, read);
                }), token), token).ConfigureAwait(false);

            run.Change(r =>
            {
                r.ChunkCount = snapshot.Entries.Count;
                r.PendingCount = snapshot.PendingCount;
            });

            Say(
                $"read {snapshot.FileCount} corpus files and {snapshot.Entries.Count} chunks ({snapshot.PendingCount} without a vector in the corpus) in {phase.Elapsed.TotalSeconds:F1} s.");

            phase.Restart();

            run.Enter(RagCorpusSyncPhase.Comparing);

            var stored = (await new GetRagCorpusSyncChunksQuery(dbContext).ExecuteAsync(token).ConfigureAwait(false))
                .ToDictionary(s => s.Hash, StringComparer.Ordinal);

            var liveRows = stored.Values.Count(s => s.Deleted == 0);

            if (!options.Force && liveRows > 0 && snapshot.Entries.Count < options.MinimumRowRatio * liveRows)
            {
                throw new RagCorpusSyncException(RagCorpusSyncFailure.ImplausiblySmall);
            }

            var corpusHashes = new HashSet<string>(snapshot.Entries.Select(e => e.Hash), StringComparer.Ordinal);
            var inserts = new List<RagCorpusEntry>();
            var updates = new List<RagCorpusEntry>();

            foreach (var entry in snapshot.Entries)
            {
                if (!stored.TryGetValue(entry.Hash, out var existing) || existing.Deleted != 0
                                                                      || (!existing.HasEmbedding &&
                                                                          entry.State == RagEmbeddingState.Embedded))
                {
                    inserts.Add(entry);
                }
                else if (existing.ParentHash != entry.ParentHash || existing.SourceFile != entry.SourceFile
                                                                 || existing.StartLine != entry.StartLine
                                                                 || existing.EndLine != entry.EndLine
                                                                 || existing.RoutingDomainId != entry.RoutingDomainId
                                                                 || existing.SourceRoute != entry.SourceRoute
                                                                 || existing.SourceHash != entry.SourceHash)
                {
                    updates.Add(entry);
                }
            }

            var removes = stored
                .Where(s => s.Value.Deleted == 0 && !corpusHashes.Contains(s.Key))
                .Select(s => s.Key)
                .OrderBy(h => h, StringComparer.Ordinal)
                .ToList();

            run.Change(r =>
            {
                r.InsertPlannedCount = inserts.Count;
                r.UpdatePlannedCount = updates.Count;
                r.RemovePlannedCount = removes.Count;
                r.UnchangedCount = snapshot.Entries.Count - inserts.Count - updates.Count;
            });

            Say(
                $"compared with {stored.Count} rows in {phase.Elapsed.TotalSeconds:F1} s: {inserts.Count} to insert, {updates.Count} to update, {removes.Count} to remove, {snapshot.Entries.Count - inserts.Count - updates.Count} unchanged.");

            phase.Restart();

            await run.FlushAsync(token).ConfigureAwait(false);

            run.Enter(RagCorpusSyncPhase.Inserting);

            var upsert = new UpsertRagCorpusChunkBatchQuery(dbContext);

            foreach (var batch in inserts.Chunk(options.BatchSize))
            {
                await BetweenBatchesAsync("Insert", token).ConfigureAwait(false);

                var written = await upsert.ExecuteAsync(await ReadBatchAsync(batch, token).ConfigureAwait(false),
                    run.Id, DateTime.UtcNow, token).ConfigureAwait(false);

                run.Change(r => r.InsertedCount += written);

                await run.BatchDoneAsync(token).ConfigureAwait(false);
            }

            Say($"inserted {run.Counters().InsertedCount} chunks in {phase.Elapsed.TotalSeconds:F1} s.");

            phase.Restart();

            run.Enter(RagCorpusSyncPhase.Updating);

            var update = new UpdateRagCorpusChunkMetadataBatchQuery(dbContext);

            foreach (var batch in updates.Chunk(options.BatchSize))
            {
                await BetweenBatchesAsync("Update", token).ConfigureAwait(false);

                var written = await update.ExecuteAsync(new UpdateRagCorpusChunkMetadataBatch
                {
                    Hashes = [.. batch.Select(e => e.Hash)],
                    ParentHashes = [.. batch.Select(e => e.ParentHash)],
                    SourceFiles = [.. batch.Select(e => e.SourceFile)],
                    StartLines = [.. batch.Select(e => e.StartLine)],
                    EndLines = [.. batch.Select(e => e.EndLine)],
                    RoutingDomainIds = [.. batch.Select(e => (short?)e.RoutingDomainId)],
                    SourceRoutes = [.. batch.Select(e => e.SourceRoute)],
                    SourceHashes = [.. batch.Select(e => e.SourceHash)]
                }, run.Id, token).ConfigureAwait(false);

                run.Change(r => r.UpdatedCount += written);

                await run.BatchDoneAsync(token).ConfigureAwait(false);
            }

            Say($"updated {run.Counters().UpdatedCount} chunks in {phase.Elapsed.TotalSeconds:F1} s.");

            phase.Restart();

            run.Enter(RagCorpusSyncPhase.Removing);

            var remove = new RemoveRagCorpusChunkBatchQuery(dbContext);

            foreach (var batch in removes.Chunk(options.BatchSize))
            {
                await BetweenBatchesAsync("Remove", token).ConfigureAwait(false);

                var written = await remove.ExecuteAsync(batch, DateTime.UtcNow, run.Id, token).ConfigureAwait(false);

                run.Change(r => r.RemovedCount += written);

                await run.BatchDoneAsync(token).ConfigureAwait(false);
            }

            Say(
                $"removed {run.Counters().RemovedCount} chunks in {phase.Elapsed.TotalSeconds:F1} s; the load is complete.");
        }

        private async Task<UpsertRagCorpusChunkBatch> ReadBatchAsync(RagCorpusEntry[] batch, CancellationToken token)
        {
            var chunks = await Task.Run(() => RagCorpusReader.ReadChunks(corpusDirectory, batch, token), token)
                .ConfigureAwait(false);

            return new UpsertRagCorpusChunkBatch
            {
                Hashes = [.. batch.Select(e => e.Hash)],
                ParentHashes = [.. batch.Select(e => e.ParentHash)],
                CategoryIds = [.. chunks.Select(c => (short?)c.CategoryId)],
                KindIds = [.. chunks.Select(c => (short?)c.KindId)],
                SourceFiles = [.. batch.Select(e => e.SourceFile)],
                StartLines = [.. batch.Select(e => e.StartLine)],
                EndLines = [.. batch.Select(e => e.EndLine)],
                QualifiedNames = [.. chunks.Select(c => c.QualifiedName)],
                Contents = [.. chunks.Select(c => c.Content)],
                Embeddings =
                    [.. chunks.Select(c => c.Embedding is null ? null : RagCorpusReader.VectorText(c.Embedding))],
                RoutingDomainIds = [.. batch.Select(e => (short?)e.RoutingDomainId)],
                SourceRoutes = [.. batch.Select(e => e.SourceRoute)],
                SourceHashes = [.. batch.Select(e => e.SourceHash)]
            };
        }

        private async Task BetweenBatchesAsync(string name, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            await PlatformHoldGate.WaitWithinRunAsync($"RagCorpusSyncJob:{name}", token).ConfigureAwait(false);

            if (options.PauseMilliseconds > 0)
            {
                await Task.Delay(options.PauseMilliseconds, token).ConfigureAwait(false);
            }
        }

        private static RagCorpusSyncFailure Classify(Exception exception)
        {
            return exception switch
            {
                RagCorpusSyncException sync => sync.Failure,
                RagCorpusException corpus => corpus.Problem switch
                {
                    RagCorpusProblem.Missing => RagCorpusSyncFailure.CorpusMissing,
                    RagCorpusProblem.FileUnreadable => RagCorpusSyncFailure.FileUnreadable,
                    RagCorpusProblem.ChunkInvalid => RagCorpusSyncFailure.ChunkInvalid,
                    _ => RagCorpusSyncFailure.DuplicateHash
                },
                AggregateException { InnerException: { } inner } => Classify(inner),
                IOException => RagCorpusSyncFailure.FileMissing,
                _ => RagCorpusSyncFailure.DatabaseFailure
            };
        }

        private async Task UnlockAsync(DbContext lockContext)
        {
            try
            {
                await new ReleaseAdvisoryLockByKeyQuery(lockContext).ExecuteAsync(AdvisoryLockKey,
                    CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn(
                    $"RagCorpusSyncJob: releasing the advisory lock failed ({ex.GetType().Name}); it is released when the connection closes.");
            }
        }
    }
}