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

using Jube.AskJooby.Settings.Interfaces;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.Data.Context;
using Jube.DynamicEnvironment;
using Jube.Service.Query.CaseNarrative.Interfaces;
using log4net;

namespace Jube.Service.Query.CaseNarrative
{
    public sealed class CaseNarrativeJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ICaseNarrativeAgent agent,
        ILog log,
        IBackgroundJobRegistry backgroundJobs,
        IAskJoobySettings? settings = null)
    {
        public Task StartAsync(CancellationToken token)
        {
            var job = new CaseNarrativeJob(
                new ConnectionStringSource(() => dynamicEnvironment.AppSettings("ConnectionString")),
                dynamicEnvironment, agent, log, settings: settings);
            var interval = TimeSpan.FromMilliseconds(
                DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, "WaitCaseNarratives", 3600000));
            var first = true;

            return BackgroundJobLoop.RunAsync(backgroundJobs.Register("CaseNarrativeJobs:Narratives"),
                TimeSpan.FromMinutes(2), interval, async (run, cancellationToken) =>
                {
                    if (first)
                    {
                        first = false;

                        if (await job.StartedWithinAsync(interval, cancellationToken).ConfigureAwait(false))
                        {
                            run.Skipped();

                            if (log.IsInfoEnabled)
                            {
                                log.Info(
                                    "CaseNarrativeJobs: a narrative was started within the last interval, so the cycle after start is stepped over.");
                            }

                            return;
                        }
                    }

                    var written = await job.RunNarrativesAsync(cancellationToken).ConfigureAwait(false);

                    run.Items(written);

                    if (written == 0)
                    {
                        run.Skipped();
                    }

                    if (log.IsInfoEnabled)
                    {
                        log.Info($"CaseNarrativeJobs: narratives written {written}.");
                    }
                }, log, null, token);
        }
    }
}
