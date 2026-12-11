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

using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.Data.Context;
using Jube.DynamicEnvironment;
using Jube.Service.Query.CaseSimilarity.Models;
using log4net;

namespace Jube.Service.Query.CaseSimilarity
{
    public sealed class CaseSimilarityJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs)
    {
        public bool Prepare()
        {
            if (Job().HasHashingKey)
            {
                return true;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn("CaseSimilarityJobs: CaseSimilarityHashingKey is not set, so no similarity vector is built.");
            }

            return false;
        }

        public Task StartAsync(CancellationToken token)
        {
            var job = Job();
            var wait = TimeSpan.FromMilliseconds(
                DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, "WaitCaseSimilarity", 60000));

            return BackgroundJobLoop.RunAsync(backgroundJobs.Register("CaseSimilarityJobs:Sweep"),
                TimeSpan.FromSeconds(30), wait, async (run, cancellationToken) =>
                {
                    var result = await job.RunOnceAsync(cancellationToken).ConfigureAwait(false);

                    run.Items(result.Checked);

                    if (result.Checked == 0)
                    {
                        run.Skipped();
                    }

                    if (result.Failed > 0)
                    {
                        run.Failed(new InvalidOperationException(
                            $"{result.Failed} similarity vectors failed to build."));
                    }

                    if (log.IsInfoEnabled && result.Checked > 0)
                    {
                        log.Info($"CaseSimilarityJobs: checked {result.Checked}, changed {result.Changed}, " +
                                 $"failed {result.Failed}.");
                    }
                }, log, null, token);
        }

        private CaseSimilarityJob Job()
        {
            return new CaseSimilarityJob(
                new ConnectionStringSource(() => dynamicEnvironment.AppSettings("ConnectionString")),
                dynamicEnvironment, log, new CaseSimilarityJobSettings
                {
                    RefreshAfter = TimeSpan.FromMinutes(Setting("CaseSimilarityRefreshMinutes", 30)),
                    WindowDays = (int)Setting("CaseSimilarityWindowDays", 90),
                    MaximumRows = (int)Setting("CaseSimilarityMaximumRows", 500),
                    MaximumCases = (int)Setting("CaseSimilarityMaximumCases", 500)
                });
        }

        private long Setting(string name, long fallback)
        {
            return DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, name, fallback);
        }
    }
}
