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

using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Service.Query.RagCorpusSync.Models;
using log4net;

namespace Jube.Service.Query.RagCorpusSync
{
    internal sealed class RagCorpusSyncRun(
        RagHash row,
        RagHashRepository repository,
        ILog log,
        Action<RagCorpusSyncProgress>? sink,
        int progressSeconds,
        Action<string> say)
    {
        private readonly Lock gate = new();
        private readonly SemaphoreSlim writeGate = new(1, 1);
        private RagCorpusSyncPhase phase = RagCorpusSyncPhase.Reading;
        private int batch;
        private Task ticker = Task.CompletedTask;
        private CancellationTokenSource? tickerStop;

        public int Id => row.Id;

        public RagCorpusSyncCounters Counters()
        {
            lock (gate)
            {
                return new RagCorpusSyncCounters(row.FileCount, row.FilesRead, row.ChunkCount,
                    row.PendingCount, row.InsertPlannedCount, row.UpdatePlannedCount, row.RemovePlannedCount,
                    row.InsertedCount, row.UpdatedCount, row.RemovedCount, row.UnchangedCount);
            }
        }

        public void Change(Action<RagHash> change)
        {
            lock (gate)
            {
                change(row);
            }
        }

        public void Enter(RagCorpusSyncPhase next)
        {
            lock (gate)
            {
                phase = next;
                batch = 0;
            }
        }

        public void StartTicker()
        {
            if (progressSeconds <= 0)
            {
                return;
            }

            tickerStop = new CancellationTokenSource();
            var stop = tickerStop.Token;

            ticker = Task.Run(async () =>
            {
                using var timer = new PeriodicTimer(TimeSpan.FromSeconds(progressSeconds));

                try
                {
                    while (await timer.WaitForNextTickAsync(stop).ConfigureAwait(false))
                    {
                        await FlushAsync(stop).ConfigureAwait(false);
                        Log();
                    }
                }
                // codeql[cs/empty-catch-block]
                catch (OperationCanceledException)
                {
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Warn($"RagCorpusSyncJob: the progress report stopped ({ex.GetType().Name}).");
                }
            }, CancellationToken.None);
        }

        public async Task StopTickerAsync()
        {
            if (tickerStop is null)
            {
                return;
            }

            await tickerStop.CancelAsync().ConfigureAwait(false);
#pragma warning disable VSTHRD003
            await ticker.ConfigureAwait(false);
#pragma warning restore VSTHRD003
            tickerStop.Dispose();
            tickerStop = null;
        }

        public async Task BatchDoneAsync(CancellationToken token)
        {
            int number;

            lock (gate)
            {
                number = ++batch;
            }

            await FlushAsync(token).ConfigureAwait(false);

            sink?.Invoke(new RagCorpusSyncProgress(phase, number, Counters()));
        }

        public async Task FlushAsync(CancellationToken token)
        {
            await writeGate.WaitAsync(token).ConfigureAwait(false);

            try
            {
                RagHash copy;

                lock (gate)
                {
                    copy = Copy();
                }

                await repository.UpdateProgressAsync(copy, DateTime.UtcNow, token).ConfigureAwait(false);
            }
            finally
            {
                writeGate.Release();
            }
        }

        public async Task AppliedAsync(CancellationToken token)
        {
            await StopTickerAsync().ConfigureAwait(false);

            await writeGate.WaitAsync(token).ConfigureAwait(false);

            try
            {
                RagHash copy;

                lock (gate)
                {
                    copy = Copy();
                    phase = RagCorpusSyncPhase.Finished;
                }

                await repository.UpdateToAppliedAsync(copy, DateTime.UtcNow, token).ConfigureAwait(false);
            }
            finally
            {
                writeGate.Release();
            }

            sink?.Invoke(new RagCorpusSyncProgress(RagCorpusSyncPhase.Finished, 0, Counters()));
            Log();
        }

        public async Task FailedAsync(RagCorpusSyncFailure failure)
        {
            await StopTickerAsync().ConfigureAwait(false);

            await writeGate.WaitAsync(CancellationToken.None).ConfigureAwait(false);

            try
            {
                RagHash copy;

                lock (gate)
                {
                    copy = Copy();
                }

                await repository.UpdateToFailedAsync(copy, failure, DateTime.UtcNow, CancellationToken.None)
                    .ConfigureAwait(false);
            }
            finally
            {
                writeGate.Release();
            }
        }

        public void Log()
        {
            RagCorpusSyncPhase current;

            lock (gate)
            {
                current = phase;
            }

            var counters = Counters();

            say($"{current}; {counters.FilesRead} of {counters.FileCount} corpus files read; " +
                $"{counters.InsertedCount} of {counters.InsertPlannedCount} chunks inserted, " +
                $"{counters.UpdatedCount} of {counters.UpdatePlannedCount} updated, " +
                $"{counters.RemovedCount} of {counters.RemovePlannedCount} removed; " +
                $"{counters.PendingCount} chunks of {counters.ChunkCount} without a vector in the corpus.");
        }

        private RagHash Copy()
        {
            return new RagHash
            {
                Id = row.Id,
                Sha256 = row.Sha256,
                FileCount = row.FileCount,
                FilesRead = row.FilesRead,
                ChunkCount = row.ChunkCount,
                PendingCount = row.PendingCount,
                InsertPlannedCount = row.InsertPlannedCount,
                UpdatePlannedCount = row.UpdatePlannedCount,
                RemovePlannedCount = row.RemovePlannedCount,
                InsertedCount = row.InsertedCount,
                UpdatedCount = row.UpdatedCount,
                RemovedCount = row.RemovedCount,
                UnchangedCount = row.UnchangedCount
            };
        }
    }
}