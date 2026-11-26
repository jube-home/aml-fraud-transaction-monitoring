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
using Jube.Data.Context;
using Jube.Service.Query.ModelDrift;
using Jube.Service.Query.ModelDrift.Models;
using log4net;
using Microsoft.Extensions.Hosting;

namespace Jube.App.Code
{
    public sealed class ModelDriftJobs(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log, IBackgroundJobRegistry backgroundJobs)
        : HostedJobService(dynamicEnvironment, log, "ModelDriftJobs", backgroundJobs)
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!"True".Equals(JobEnvironment.AppSettings("EnableModelDriftMonitoring"),
                    StringComparison.OrdinalIgnoreCase))
            {
                return Task.CompletedTask;
            }

            var options = new ModelDriftOptions(
                (int)HostedServiceSettings.Number(JobEnvironment, JobLog, "ModelDriftRecentDays", 7),
                (int)HostedServiceSettings.Number(JobEnvironment, JobLog, "ModelDriftBaselineDays", 28),
                (int)HostedServiceSettings.Number(JobEnvironment, JobLog, "ModelDriftMinimumSamples", 200),
                (int)HostedServiceSettings.Number(JobEnvironment, JobLog, "ModelDriftMaximumSamples", 50000));

            return RunAsync("Check", null, "WaitModelDrift", 86400000, async (run, token) =>
            {
                await using var writer = DataConnectionDbContext.GetResilientDbContextDataConnection(
                    JobEnvironment.AppSettings("ConnectionString"), JobLog);

                var result = await ModelDriftJob.RunOnceAsync(writer, DateTime.UtcNow, options, token)
                    .ConfigureAwait(false);

                run.Items(result.Checked);

                if (result.Checked == 0)
                {
                    run.Skipped();
                }

                if (JobLog.IsInfoEnabled)
                {
                    JobLog.Info(
                        $"ModelDriftJobs: checked {result.Checked} scores, {result.Significant} significant, {result.Notified} notified.");
                }
            }, stoppingToken, TimeSpan.FromMinutes(5));
        }
    }
}
