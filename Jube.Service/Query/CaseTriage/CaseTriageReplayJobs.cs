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
using Jube.Service.Query.CaseTriage.Interfaces;
using log4net;

namespace Jube.Service.Query.CaseTriage
{
    public sealed class CaseTriageReplayJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ICaseTriageReplayAgent agent,
        ILog log,
        IBackgroundJobRegistry backgroundJobs)
    {
        public Task StartAsync(CancellationToken token)
        {
            var job = new CaseTriageReplayJob(
                new ConnectionStringSource(() => dynamicEnvironment.AppSettings("ConnectionString")),
                dynamicEnvironment, agent, log);
            var wait = TimeSpan.FromMilliseconds(
                DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, "WaitCaseTriageReplay", 30000));

            return BackgroundJobLoop.RunAsync(backgroundJobs.Register(JobWakeNames.CaseTriageReplay),
                TimeSpan.Zero, wait, async (run, cancellationToken) =>
                {
                    var ran = await job.RunPendingAsync(cancellationToken).ConfigureAwait(false);

                    run.Items(ran);

                    if (ran == 0)
                    {
                        run.Skipped();

                        return;
                    }

                    if (log.IsInfoEnabled)
                    {
                        log.Info($"CaseTriageReplayJobs: replays run {ran}.");
                    }
                }, log, null, token);
        }
    }
}
