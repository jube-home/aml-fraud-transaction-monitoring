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

using System.Globalization;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Context;
using Jube.DynamicEnvironment;
using Jube.Rag.Reading;
using Jube.Service.Query.RagCorpusSync.Models;
using Jube.Service.Repository.AskJoobySetting;
using log4net;

namespace Jube.Service.Query.RagCorpusSync
{
    public sealed class RagCorpusSyncJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs)
    {
        public TimeSpan StartDelay { get; init; } = TimeSpan.FromSeconds(15);

        public bool Prepare()
        {
            if (!"True".Equals(AskJoobyStartupSettings.Read(dynamicEnvironment, "EnableAskJooby"),
                    StringComparison.OrdinalIgnoreCase))
            {
                log.Info("RagCorpusSyncJobs: the corpus sync was skipped because Ask Jooby is off.");

                return false;
            }

            backgroundJobs.Register("RagCorpusSyncJobs:Sync", TimeSpan.FromHours(2), true);

            return true;
        }

        public async Task StartAsync(CancellationToken token)
        {
            var job = backgroundJobs.Register("RagCorpusSyncJobs:Sync", TimeSpan.FromHours(2), true);

            await Task.Delay(StartDelay, token).ConfigureAwait(false);
            await PlatformHoldGate.WaitAsync(job.Name, token).ConfigureAwait(false);

            using var run = job.Start();

            try
            {
                await SyncAsync(run, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !token.IsCancellationRequested)
            {
                run.Failed(ex);
                log.Error("RagCorpusSyncJobs: the Sync run failed.", ex);
            }
        }

        private async Task SyncAsync(BackgroundJobRun run, CancellationToken token)
        {
            var summary = await Job().RunAsync(token).ConfigureAwait(false);

            if (summary.Outcome is RagCorpusSyncOutcome.InStep or RagCorpusSyncOutcome.LockNotAcquired)
            {
                run.Skipped();

                return;
            }

            run.Items(summary.Counters.InsertedCount + summary.Counters.UpdatedCount +
                      summary.Counters.RemovedCount);

            if (summary.Failure is not null)
            {
                run.Failed(new InvalidOperationException($"The RAG corpus sync failed: {summary.Failure}."));
            }
        }

        private RagCorpusSyncJob Job()
        {
            var defaults = new RagCorpusSyncOptions();

            var options = new RagCorpusSyncOptions(
                (int)DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, "RagCorpusSyncBatchSize",
                    defaults.BatchSize),
                (int)DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, "RagCorpusSyncPauseMilliseconds",
                    defaults.PauseMilliseconds),
                (int)DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, "RagCorpusSyncCommandTimeoutSeconds",
                    defaults.CommandTimeoutSeconds),
                double.TryParse(dynamicEnvironment.AppSettings("RagCorpusSyncMinimumRowRatio"), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out var ratio) && ratio >= 0
                    ? ratio
                    : defaults.MinimumRowRatio,
                "True".Equals(dynamicEnvironment.AppSettings("RagCorpusSyncForce"), StringComparison.OrdinalIgnoreCase),
                (int)DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, "RagCorpusSyncProgressSeconds",
                    defaults.ProgressSeconds));

            var directory = RagCorpusDirectoryLocator.Resolve(dynamicEnvironment.AppSettings("RagCorpusDirectory"),
                AppContext.BaseDirectory);

            return new RagCorpusSyncJob(
                new ConnectionStringSource(() => dynamicEnvironment.AppSettings("ConnectionString")), log, options,
                directory, Environment.MachineName);
        }
    }
}
