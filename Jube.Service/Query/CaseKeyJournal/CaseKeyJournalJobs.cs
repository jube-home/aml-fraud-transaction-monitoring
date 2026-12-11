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
using Jube.DynamicEnvironment;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.CaseKeyJournal
{
    public sealed class CaseKeyJournalJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IStringLocalizerFactory localizers,
        IServiceChangeBus serviceChangeBus,
        IBackgroundJobRegistry backgroundJobs)
    {
        public Task StartPeersAsync(CancellationToken token)
        {
            var wait = TimeSpan.FromMilliseconds(DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log,
                "WaitCaseKeyJournalPeers", 86400000));

            return BackgroundJobLoop.RunAsync(backgroundJobs.Register("CaseKeyJournalJobs:Peers"),
                TimeSpan.FromSeconds(30), wait, PeersAsync, log, null, token);
        }

        public Task StartTagJobsAsync(CancellationToken token)
        {
            var wait = TimeSpan.FromMilliseconds(DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log,
                "WaitCaseKeyJournalTagJobs", 2000));

            return BackgroundJobLoop.RunAsync(backgroundJobs.Register(JobWakeNames.CaseKeyJournalTagJobs),
                TimeSpan.FromSeconds(5), wait, TagJobsAsync, log, null, token);
        }

        private async Task PeersAsync(BackgroundJobRun run, CancellationToken token)
        {
            var wait = TimeSpan.FromMilliseconds(Setting("WaitCaseKeyJournalPeers"));
            var job = new CaseKeyJournalPeerJob(dynamicEnvironment.AppSettings("ConnectionString"), log,
                (int)Setting("CaseKeyJournalPeerWindowDays"), (int)Setting("CaseKeyJournalPeerMaximumRows"),
                wait / 2);

            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            run.Items(result.Rebuilt);

            if (log.IsInfoEnabled)
            {
                log.Info($"CaseKeyJournalJobs: peers rebuilt {result.Rebuilt}, fresh {result.Fresh}, " +
                         $"distributions {result.Distributions}.");
            }
        }

        private async Task TagJobsAsync(BackgroundJobRun run, CancellationToken token)
        {
            var runner = new CaseKeyJournalTagJobRunner(dynamicEnvironment, log, localizers, serviceChangeBus);

            while (true)
            {
                await PlatformHoldGate.WaitWithinRunAsync(JobWakeNames.CaseKeyJournalTagJobs, token)
                    .ConfigureAwait(false);

                if (!await runner.RunNextAsync(token).ConfigureAwait(false))
                {
                    break;
                }

                run.Items(1);
                token.ThrowIfCancellationRequested();
            }

            if (run.ItemCount == 0)
            {
                run.Skipped();
            }
        }

        private long Setting(string name)
        {
            return long.Parse(dynamicEnvironment.AppSettings(name), NumberStyles.Integer,
                CultureInfo.InvariantCulture);
        }
    }
}
