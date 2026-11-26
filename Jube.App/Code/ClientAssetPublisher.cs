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
using System.Threading;
using System.Threading.Tasks;
using Jube.BackgroundJobs;
using log4net;
using Microsoft.Extensions.Hosting;

namespace Jube.App.Code
{
    public sealed class ClientAssetPublisher(ClientAssetStore store, ClientAssetCompressor compressor, ILog log, IBackgroundJobRegistry backgroundJobs) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            var publishJob = backgroundJobs.Register("ClientAssetPublisher:Publish", oneShot: true);
            var compressJob = backgroundJobs.Register("ClientAssetPublisher:Compress", oneShot: true);

            _ = Task.Run(async () =>
            {
                publishJob.Started();
                using var run = publishJob.Start();
                Exception ended = null;

                try
                {
                    await store.PublishAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    ended = ex;
                    run.Failed(ex);

                    if (log.IsWarnEnabled)
                    {
                        log.Warn("Client assets: could not publish to the shared inventory.", ex);
                    }
                }
                finally
                {
                    publishJob.Ended(ended);
                }
            }, CancellationToken.None);

            _ = Task.Run(async () =>
            {
                compressJob.Started();
                using var run = compressJob.Start();
                Exception ended = null;

                try
                {
                    await compressor.CompressAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    ended = ex;
                    run.Failed(ex);

                    if (log.IsWarnEnabled)
                    {
                        log.Warn("Client assets: could not precompress.", ex);
                    }
                }
                finally
                {
                    compressJob.Ended(ended);
                }
            }, CancellationToken.None);

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
