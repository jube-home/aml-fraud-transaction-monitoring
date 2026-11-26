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

using Jube.BackgroundJobs.Interfaces;

using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Jube.Service.Query.CaseSimilarity;
using Jube.Service.Query.CaseSimilarity.Models;
using log4net;
using Microsoft.Extensions.Hosting;

namespace Jube.App.Code
{
    public sealed class CaseSimilarityJobs(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log, IBackgroundJobRegistry backgroundJobs)
        : HostedJobService(dynamicEnvironment, log, "CaseSimilarityJobs", backgroundJobs)
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!"True".Equals(JobEnvironment.AppSettings("EnableCaseSimilarity"),
                    StringComparison.OrdinalIgnoreCase))
            {
                return Task.CompletedTask;
            }

            var job = new CaseSimilarityJob(JobEnvironment.AppSettings("ConnectionString"), JobEnvironment,
                JobLog, new CaseSimilarityJobSettings
                {
                    RefreshAfter = TimeSpan.FromMinutes(Setting("CaseSimilarityRefreshMinutes", 30)),
                    WindowDays = (int)Setting("CaseSimilarityWindowDays", 90),
                    MaximumRows = (int)Setting("CaseSimilarityMaximumRows", 500),
                    MaximumCases = (int)Setting("CaseSimilarityMaximumCases", 500)
                });

            if (!job.HasHashingKey)
            {
                if (JobLog.IsWarnEnabled)
                {
                    JobLog.Warn("CaseSimilarityJobs: CaseSimilarityHashingKey is not set, so no similarity vector is built.");
                }

                return Task.CompletedTask;
            }

            return RunAsync("Sweep", null, "WaitCaseSimilarity", 60000, async (run, token) =>
            {
                var result = await job.RunOnceAsync(token).ConfigureAwait(false);

                run.Items(result.Checked);

                if (result.Checked == 0)
                {
                    run.Skipped();
                }

                if (result.Failed > 0)
                {
                    run.Failed(new InvalidOperationException($"{result.Failed} similarity vectors failed to build."));
                }

                if (JobLog.IsInfoEnabled && result.Checked > 0)
                {
                    JobLog.Info($"CaseSimilarityJobs: checked {result.Checked}, changed {result.Changed}, " +
                             $"failed {result.Failed}.");
                }
            }, stoppingToken);
        }

        private long Setting(string name, long fallback)
        {
            return HostedServiceSettings.Number(JobEnvironment, JobLog, name, fallback);
        }
    }
}
