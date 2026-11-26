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
using Jube.Service.Query.CaseNarrative;
using Jube.Service.Query.CaseNarrative.Interfaces;
using Jube.TaskCancellation;
using Jube.AskJooby.Settings.Interfaces;
using log4net;

namespace Jube.App.Code
{
    public sealed class CaseNarrativeJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ICaseNarrativeAgent agent,
        ILog log,
        IBackgroundJobRegistry backgroundJobs,
        IAskJoobySettings settings = null) : HostedJobService(dynamicEnvironment, log, "CaseNarrativeJobs", backgroundJobs)
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!"True".Equals(JobEnvironment.AppSettings("EnableCaseNarratives"),
                    StringComparison.OrdinalIgnoreCase))
            {
                return Task.CompletedTask;
            }

            var job = new CaseNarrativeJob(JobEnvironment.AppSettings("ConnectionString"), JobEnvironment,
                agent, JobLog, settings: settings);

            return Task.WhenAll(
                RunAsync("Narratives", null, "WaitCaseNarratives", 3600000, async (run, token) =>
                {
                    var written = await job.RunNarrativesAsync(token).ConfigureAwait(false);

                    run.Items(written);

                    if (written == 0)
                    {
                        run.Skipped();
                    }

                    if (JobLog.IsInfoEnabled)
                    {
                        JobLog.Info($"CaseNarrativeJobs: narratives written {written}.");
                    }
                }, stoppingToken, TimeSpan.FromMinutes(2)));
        }
    }
}
