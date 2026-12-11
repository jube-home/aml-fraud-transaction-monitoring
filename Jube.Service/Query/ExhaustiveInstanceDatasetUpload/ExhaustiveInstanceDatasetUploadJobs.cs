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
using Jube.BackgroundJobs.PlatformHold;
using Jube.DynamicEnvironment;
using Jube.Service.Repository.ExhaustiveInstanceDataset;
using log4net;

namespace Jube.Service.Query.ExhaustiveInstanceDatasetUpload
{
    public sealed class ExhaustiveInstanceDatasetUploadJobs(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs)
    {
        public Task StartAsync(CancellationToken token)
        {
            var claimedBy = Dns.GetHostName();
            var wait = TimeSpan.FromMilliseconds(DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log,
                "WaitExhaustiveInstanceDatasetUploadJobs", 2000));

            return BackgroundJobLoop.RunAsync(backgroundJobs.Register(JobWakeNames.ExhaustiveInstanceDatasetUpload),
                TimeSpan.FromSeconds(10), wait, async (run, cancellationToken) =>
                {
                    var job = new ExhaustiveInstanceDatasetUploadJob(
                        dynamicEnvironment.AppSettings("ConnectionString"), log,
                        DatasetLimitsFactory.FromEnvironment(dynamicEnvironment));

                    var read = 0;

                    while (true)
                    {
                        await PlatformHoldGate
                            .WaitWithinRunAsync(JobWakeNames.ExhaustiveInstanceDatasetUpload, cancellationToken)
                            .ConfigureAwait(false);

                        if (!await job.RunNextAsync(claimedBy, cancellationToken).ConfigureAwait(false))
                        {
                            break;
                        }

                        read++;
                    }

                    if (read == 0)
                    {
                        run.Skipped();

                        return;
                    }

                    run.Items(read);
                }, log, null, token);
        }
    }
}
