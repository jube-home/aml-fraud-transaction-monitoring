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
using Jube.Service.Query.CaseKeyJournal;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Jube.BackgroundJobs;
using Microsoft.Extensions.Localization;

namespace Jube.App.Code
{
    public sealed class CaseKeyJournalJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IStringLocalizerFactory localizers,
        IServiceChangeBus serviceChangeBus,
        IBackgroundJobRegistry backgroundJobs) : HostedJobService(dynamicEnvironment, log, "CaseKeyJournalJobs", backgroundJobs)
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            return Task.WhenAll(
                RunAsync("Peers", "EnableCaseKeyJournalPeers", "WaitCaseKeyJournalPeers", 86400000, PeersAsync,
                    stoppingToken),
                RunAsync("TagJobs", "EnableCaseKeyJournalTagJobs", "WaitCaseKeyJournalTagJobs", 2000, TagJobsAsync,
                    stoppingToken, TimeSpan.FromSeconds(5)));
        }

        private async Task PeersAsync(BackgroundJobRun run, CancellationToken token)
        {
            var wait = TimeSpan.FromMilliseconds(Setting("WaitCaseKeyJournalPeers"));
            var job = new CaseKeyJournalPeerJob(JobEnvironment.AppSettings("ConnectionString"), JobLog,
                (int)Setting("CaseKeyJournalPeerWindowDays"), (int)Setting("CaseKeyJournalPeerMaximumRows"),
                wait / 2);

            var result = await job.RunOnceAsync(token).ConfigureAwait(false);

            run.Items(result.Rebuilt);

            if (JobLog.IsInfoEnabled)
            {
                JobLog.Info($"CaseKeyJournalJobs: peers rebuilt {result.Rebuilt}, fresh {result.Fresh}, " +
                         $"distributions {result.Distributions}.");
            }
        }

        private async Task TagJobsAsync(BackgroundJobRun run, CancellationToken token)
        {
            var runner = new CaseKeyJournalTagJobRunner(JobEnvironment, JobLog, localizers, serviceChangeBus);

            while (await runner.RunNextAsync(token).ConfigureAwait(false))
            {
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
            return long.Parse(JobEnvironment.AppSettings(name), NumberStyles.Integer,
                CultureInfo.InvariantCulture);
        }
    }
}
