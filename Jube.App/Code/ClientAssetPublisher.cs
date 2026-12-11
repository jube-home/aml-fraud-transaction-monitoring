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
using Jube.BackgroundJobs.PlatformHold;
using log4net;

namespace Jube.App.Code
{
    public sealed class ClientAssetPublisher(
        ClientAssetStore store,
        ClientAssetCompressor compressor,
        ILog log,
        IBackgroundJobRegistry backgroundJobs)
    {
        public bool Prepare()
        {
            backgroundJobs.Register("ClientAssetPublisher:Publish", oneShot: true);
            backgroundJobs.Register("ClientAssetPublisher:Compress", oneShot: true);

            return true;
        }

        public async Task StartPublishAsync(CancellationToken token)
        {
            var job = backgroundJobs.Register("ClientAssetPublisher:Publish", oneShot: true);

            using var run = job.Start();

            try
            {
                await PlatformHoldGate.WaitWithinRunAsync("ClientAssetPublisher:Publish", token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                run.Skipped();

                throw;
            }

            try
            {
                await store.PublishAsync().WaitAsync(token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !token.IsCancellationRequested)
            {
                run.Failed(ex);

                if (log.IsWarnEnabled)
                {
                    log.Warn("Client assets: could not publish to the shared inventory.", ex);
                }
            }
        }

        public async Task StartCompressAsync(CancellationToken token)
        {
            var job = backgroundJobs.Register("ClientAssetPublisher:Compress", oneShot: true);

            using var run = job.Start();

            try
            {
                await compressor.CompressAsync().WaitAsync(token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !token.IsCancellationRequested)
            {
                run.Failed(ex);

                if (log.IsWarnEnabled)
                {
                    log.Warn("Client assets: could not precompress.", ex);
                }
            }
        }
    }
}
