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
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.DynamicEnvironment.Logging;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.PlatformHold;

namespace Jube.Engine.BackgroundTasks.TaskStarters
{
    public class ApplicationLogEntryStarter(Context.Context context)
    {
        private const int FlushIntervalMilliseconds = 60000;

        public async Task StartAsync()
        {
            var job = context.Services.BackgroundJobs.Register("ApplicationLogEntryTask");

            try
            {
                while (!context.Services.TaskCoordinator.CancellationToken.IsCancellationRequested)
                {
                    await PlatformHoldGate
                        .WaitAsync("ApplicationLogEntryTask", context.Services.TaskCoordinator.CancellationToken)
                        .ConfigureAwait(false);

                    {
                        using var run = job.Start();

                        try
                        {
                            await FlushAsync(run, context.Services.TaskCoordinator.CancellationToken)
                                .ConfigureAwait(false);
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            run.Failed(ex);

                            context.Services.Log.Error(
                                $"ApplicationLogEntryStarter: An error in application log entry flushing has been observed as {ex}.");
                        }
                    }

                    await Task.Delay(FlushIntervalMilliseconds, context.Services.TaskCoordinator.CancellationToken)
                        .ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException ex)
            {
                context.Services.Log.Info(
                    $"Graceful Cancellation ApplicationLogEntryStarter: has produced an error {ex}");
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                context.Services.Log.Error($"ApplicationLogEntryStarter: has produced an error {ex}");
            }
            finally
            {
                await FinalFlushAsync(job).ConfigureAwait(false);
            }
        }

        internal static readonly TimeSpan finalFlushTimeout = TimeSpan.FromSeconds(10);

        private async Task FinalFlushAsync(BackgroundJob job)
        {
            if (PlatformHoldShutdown.SkipsStoreWork("ApplicationLogEntryTask", context.Services.Log.Info))
            {
                return;
            }

            try
            {
                using var finalRun = job.Start();
                using var bound = new CancellationTokenSource(finalFlushTimeout);

                await FlushAsync(finalRun, bound.Token).WaitAsync(finalFlushTimeout, CancellationToken.None)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                context.Services.Log.Error(
                    $"ApplicationLogEntryStarter: The final flush on stopping has failed as {ex}.");
            }
        }

        internal static string Fit(string value, int limit)
        {
            if (value == null || value.Length <= limit)
            {
                return value;
            }

            return value[..(char.IsHighSurrogate(value[limit - 1]) ? limit - 1 : limit)];
        }

        private async Task FlushAsync(BackgroundJobRun run, CancellationToken token)
        {
            var drained = ApplicationLogCapture.DrainAll();

            if (drained.Count == 0)
            {
                run.Skipped();

                if (context.Services.Log.IsDebugEnabled)
                {
                    context.Services.Log.Debug("ApplicationLogEntryStarter: No captured log entries to flush.");
                }

                return;
            }

            var instance = Dns.GetHostName();
            var createdDate = DateTime.UtcNow;

            var models = drained.Select(record => new ApplicationLogEntry
            {
                OccurredDate = record.OccurredDate,
                Level = record.Level,
                LoggerName = Fit(record.LoggerName, ApplicationLogEntryRepository.LoggerNameLimit),
                ThreadContext = Fit(record.ThreadContext, ApplicationLogEntryRepository.ThreadContextLimit),
                Message = Fit(record.Message, ApplicationLogEntryRepository.MessageLimit),
                Exception = record.Exception,
                CreatedDate = createdDate,
                Instance = instance
            }).ToList();

            foreach (var record in drained)
            {
                context.Services.LogCounterRuleCache?.CheckAndIncrement(record.Message);
            }

            var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                context.Services.DynamicEnvironment.AppSettings("ConnectionString"), context.Services.Log);

            try
            {
                var repository = new ApplicationLogEntryRepository(dbContext);
                await repository.BulkCopyAsync(models, token).ConfigureAwait(false);
                run.Items(models.Count);

                if (context.Services.Log.IsDebugEnabled)
                {
                    context.Services.Log.Debug(
                        $"ApplicationLogEntryStarter: Bulk inserted {models.Count} captured log entries.");
                }
            }
            finally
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
        }
    }
}