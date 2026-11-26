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
using Jube.Service.Query.CaseTriage;
using Jube.Service.Query.CaseTriage.Interfaces;
using log4net;
using Microsoft.Extensions.Hosting;

namespace Jube.App.Code
{
    public sealed class CaseTriageReplayJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ICaseTriageReplayAgent agent,
        ILog log,
        IBackgroundJobRegistry backgroundJobs) : HostedJobService(dynamicEnvironment, log, "CaseTriageReplayJobs", backgroundJobs)
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!"True".Equals(JobEnvironment.AppSettings("EnableCaseTriageReplay"),
                    StringComparison.OrdinalIgnoreCase))
            {
                return Task.CompletedTask;
            }

            var job = new CaseTriageReplayJob(JobEnvironment.AppSettings("ConnectionString"), JobEnvironment,
                agent, JobLog);

            return RunAsync("Replay", null, "WaitCaseTriageReplay", 30000, async (run, token) =>
            {
                var ran = await job.RunPendingAsync(token).ConfigureAwait(false);

                run.Items(ran);

                if (ran == 0)
                {
                    run.Skipped();
                }

                if (ran > 0 && JobLog.IsInfoEnabled)
                {
                    JobLog.Info($"CaseTriageReplayJobs: replays run {ran}.");
                }
            }, stoppingToken, TimeSpan.Zero);
        }
    }
}
