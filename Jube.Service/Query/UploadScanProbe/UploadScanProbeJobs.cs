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
using Jube.DynamicEnvironment;
using Jube.UploadScan;
using log4net;

namespace Jube.Service.Query.UploadScanProbe
{
    public sealed class UploadScanProbeJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs)
    {
        public Task StartAsync(CancellationToken token)
        {
            var wait = TimeSpan.FromMilliseconds(Math.Max(1000, DynamicEnvironmentNumber.NonNegative(
                dynamicEnvironment, log, "WaitUploadScanProbe", 60000)));
            var writer = new UploadScanEventWriter(() => dynamicEnvironment.AppSettings("ConnectionString"), log);
            var probe = new Jube.UploadScan.UploadScanProbe(new UploadScanSettingsReader(dynamicEnvironment).Read,
                UploadScanners.For, writer, log,
                LogManager.GetLogger(typeof(UploadScanProbeJobs).Assembly, "Jube.Audit"));

            return RunAsync(probe, wait, token);
        }

        internal Task RunAsync(Jube.UploadScan.UploadScanProbe probe, TimeSpan wait, CancellationToken token)
        {
            return BackgroundJobLoop.RunAsync(backgroundJobs.Register(JobWakeNames.UploadScanProbe),
                TimeSpan.FromSeconds(10), wait, async (run, cancellationToken) =>
                {
                    if (!string.Equals(dynamicEnvironment.AppSettings("EnableUploadScanProbe"), "True",
                            StringComparison.OrdinalIgnoreCase)
                        || await probe.RunAsync(cancellationToken).ConfigureAwait(false) is null)
                    {
                        run.Skipped();

                        return;
                    }

                    run.Items(1);
                }, log, null, token);
        }
    }
}
