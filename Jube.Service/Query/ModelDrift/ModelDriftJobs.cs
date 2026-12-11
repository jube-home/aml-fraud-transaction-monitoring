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
using Jube.Service.Query.ModelDrift.Models;
using log4net;

namespace Jube.Service.Query.ModelDrift
{
    public sealed class ModelDriftJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs)
    {
        public Task StartAsync(CancellationToken token)
        {
            var options = new ModelDriftOptions(
                Number("ModelDriftRecentDays", 7),
                Number("ModelDriftBaselineDays", 28),
                Number("ModelDriftMinimumSamples", 200),
                Number("ModelDriftMaximumSamples", 50000));
            var wait = TimeSpan.FromMilliseconds(
                DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, "WaitModelDrift", 86400000));

            return BackgroundJobLoop.RunAsync(backgroundJobs.Register("ModelDriftJobs:Check"),
                TimeSpan.FromMinutes(5), wait, async (run, cancellationToken) =>
                {
                    await using var writer = DataConnectionDbContext.GetResilientDbContextDataConnection(
                        dynamicEnvironment.AppSettings("ConnectionString"), log);

                    var result = await ModelDriftJob.RunOnceAsync(writer, DateTime.UtcNow, options, cancellationToken)
                        .ConfigureAwait(false);

                    run.Items(result.Checked);

                    if (result.Checked == 0)
                    {
                        run.Skipped();
                    }

                    if (log.IsInfoEnabled)
                    {
                        log.Info(
                            $"ModelDriftJobs: checked {result.Checked} scores, {result.Significant} significant, {result.Notified} notified.");
                    }
                }, log, null, token);
        }

        private int Number(string name, int fallback)
        {
            return (int)DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, name, fallback);
        }
    }
}
