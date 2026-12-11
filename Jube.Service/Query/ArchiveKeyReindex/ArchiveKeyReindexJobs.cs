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

using System.Net;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.Data.Context;
using Jube.DynamicEnvironment;
using Jube.Service.Query.ArchiveKeyReindex.Models;
using log4net;

namespace Jube.Service.Query.ArchiveKeyReindex
{
    public sealed class ArchiveKeyReindexJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs)
    {
        public Task StartAsync(CancellationToken token)
        {
            var connectionString =
                new ConnectionStringSource(() => dynamicEnvironment.AppSettings("ConnectionString"));
            var claimedBy = Dns.GetHostName();
            var wait = TimeSpan.FromMilliseconds(
                DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, "WaitArchiveKeyReindex", 30000));

            return BackgroundJobLoop.RunAsync(backgroundJobs.Register(JobWakeNames.ArchiveKeyReindex),
                TimeSpan.FromSeconds(10), wait, async (run, cancellationToken) =>
                {
                    var summary = await new ArchiveKeyReindexJob(connectionString, log, Options())
                        .RunCycleAsync(claimedBy, cancellationToken).ConfigureAwait(false);

                    if (summary.Walk.MoreToWalk)
                    {
                        JobWakeSignal.Signal(JobWakeNames.ArchiveKeyReindex);
                    }

                    if (summary is { Items: 0, Walk.MoreToWalk: false })
                    {
                        run.Skipped();

                        return;
                    }

                    run.Items(summary.Items);
                }, log, null, token);
        }

        private ArchiveKeyReindexOptions Options()
        {
            var defaults = new ArchiveKeyReindexOptions();

            return new ArchiveKeyReindexOptions(
                Number("ArchiveKeyReindexBatchSize", defaults.BatchSize),
                Number("ArchiveKeyReindexPauseMilliseconds", defaults.PauseMilliseconds),
                Number("ArchiveKeyReindexSettleSeconds", defaults.SettleSeconds),
                Number("ArchiveKeyReindexCycleSeconds", defaults.CycleSeconds),
                Number("ArchiveKeyReindexCommandTimeoutSeconds", defaults.CommandTimeoutSeconds));
        }

        private int Number(string name, int fallback)
        {
            return (int)DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log, name, fallback);
        }
    }
}
