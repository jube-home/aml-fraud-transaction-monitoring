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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Observability;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.BackgroundJobs.Models;
using log4net;

namespace Jube.Engine.Observability
{
    public static class JobAndSqlCounterFlush
    {
        public const int ConsecutiveFailureWarnThreshold = 3;

        private static readonly TimeSpan endedWarnInterval = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan stuckWarnInterval = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan failingWarnInterval = TimeSpan.FromMinutes(5);

        public static async Task<int> FlushBackgroundJobsAsync(DbContext dbContext, string instance,
            DateTime createdDate, ILog log, IBackgroundJobRegistry backgroundJobs, CancellationToken token)
        {
            var samples = backgroundJobs.All.Select(job => job.Sample()).ToList();

            if (samples.Count == 0)
            {
                return 0;
            }

            foreach (var sample in samples)
            {
                Warn(log, instance, sample, backgroundJobs.Options);

                var tags = new TagList
                {
                    { "sampler", "Job:" + sample.Name },
                    { "outcome", sample.Failures > 0 ? "error" : sample.Runs == 0 ? "skipped" : "ok" }
                };
                EngineDiagnostics.SamplerCount.Add(sample.Runs, tags);
            }

            var models = samples.Select(sample => new BackgroundJobPerformanceCounter
            {
                Instance = instance,
                Job = sample.Name,
                CreatedDate = createdDate,
                Alive = sample.Alive ? 1 : 0,
                Workers = sample.Workers,
                Runs = sample.Runs,
                Failures = sample.Failures,
                Skipped = sample.Skipped,
                Items = sample.Items,
                TotalMilliseconds = sample.TotalMilliseconds,
                MaximumMilliseconds = sample.MaximumMilliseconds,
                RunningMilliseconds = sample.RunningMilliseconds,
                ConsecutiveFailures = sample.ConsecutiveFailures,
                LastStartedDate = sample.LastStartedDate,
                LastCompletedDate = sample.LastCompletedDate,
                LastFailedDate = sample.LastFailedDate,
                LastError = sample.LastError
            }).ToList();

            var repository = new BackgroundJobPerformanceCounterRepository(dbContext);
            await repository.BulkCopyAsync(models, token).ConfigureAwait(false);

            return models.Count;
        }

        public static async Task<int> FlushDynamicSqlAsync(DbContext dbContext, string instance, DateTime createdDate,
            CancellationToken token)
        {
            var samples = DynamicSqlPerformanceCounters.Drain();

            if (samples.Count == 0)
            {
                return 0;
            }

            var models = samples.Select(sample => new DynamicSqlPerformanceCounter
            {
                Instance = instance,
                Consumer = sample.Consumer,
                CreatedDate = createdDate,
                Executions = sample.Executions,
                Failures = sample.Failures,
                Timeouts = sample.Timeouts,
                Cancellations = sample.Cancellations,
                RowLimitHits = sample.RowLimitHits,
                Rows = sample.Rows,
                TotalMilliseconds = sample.TotalMilliseconds,
                MaximumMilliseconds = sample.MaximumMilliseconds
            }).ToList();

            var repository = new DynamicSqlPerformanceCounterRepository(dbContext);
            await repository.BulkCopyAsync(models, token).ConfigureAwait(false);

            return models.Count;
        }

        public static void Warn(ILog log, string instance, BackgroundJobSample sample, BackgroundJobOptions options)
        {
            if (!log.IsWarnEnabled)
            {
                return;
            }

            var error = sample.LastError ?? "none";

            if (sample.EndedUnexpectedly && !sample.OneShot)
            {
                ThrottledLogger.Warn(log, "BackgroundJob.Ended:" + sample.Name, endedWarnInterval,
                    $"Background job {sample.Name} on instance {instance} has ended unexpectedly and will not be restarted " +
                    $"({sample.Workers} worker(s) still running). Last error: {error}");
            }

            var threshold = sample.RunningWarnAfter ?? options.DefaultRunningWarnAfter;

            if (sample.RunningMilliseconds >= threshold.TotalMilliseconds)
            {
                ThrottledLogger.Warn(log, "BackgroundJob.Stuck:" + sample.Name, stuckWarnInterval,
                    $"Background job {sample.Name} on instance {instance} has been running one cycle for " +
                    $"{TimeSpan.FromMilliseconds(sample.RunningMilliseconds).TotalSeconds:0} s, over its threshold of " +
                    $"{threshold.TotalSeconds:0} s, so it looks stuck. Last error: {error}");
            }

            if (sample.ConsecutiveFailures >= ConsecutiveFailureWarnThreshold)
            {
                ThrottledLogger.Warn(log, "BackgroundJob.Failing:" + sample.Name, failingWarnInterval,
                    $"Background job {sample.Name} on instance {instance} has failed {sample.ConsecutiveFailures} runs in a row" +
                    $", the last at {(sample.LastFailedDate.HasValue ? sample.LastFailedDate.Value.ToString("u") : "an unknown time")}" +
                    $". Last error: {error}");
            }
        }
    }
}
