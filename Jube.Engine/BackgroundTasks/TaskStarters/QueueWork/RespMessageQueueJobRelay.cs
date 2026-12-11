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

namespace Jube.Engine.BackgroundTasks.TaskStarters.QueueWork
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Helpers;
    using Jube.BackgroundJobs;
    using log4net;
    using RespMessageQueue;
    using RespMessageQueue.Models;

    public static class RespMessageQueueJobRelay
    {
        public static Task RunAsync<T>(RespMessageQueue<T> queue, int batchSize, BackgroundJob job,
            Func<RespMessageQueueBatch<T>, CancellationToken, Task> work,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, string name,
            ILog log, CancellationToken stopping)
        {
            return RespMessageQueueRelay.RunAsync(queue, batchSize,
                async (batch, token) =>
                {
                    using var run = job.Start();

                    try
                    {
                        await work(batch, token).ConfigureAwait(false);
                        run.Items(batch.Ids.Count);
                    }
                    catch (Exception ex)
                    {
                        run.Failed(ex);

                        throw;
                    }
                },
                static (_, _) => Task.CompletedTask, name, log,
                stopping, maximumBackoff: TimeSpan.FromSeconds(int.Parse(
                    dynamicEnvironment.AppSettings("RespMessageQueueBackoffMaximumSeconds"))));
        }
    }
}
