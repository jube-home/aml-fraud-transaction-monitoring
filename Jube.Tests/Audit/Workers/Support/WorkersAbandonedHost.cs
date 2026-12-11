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

using System;
using System.Threading;
using System.Threading.Tasks;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.Engine.Queues;
using Jube.Test.Infrastructure;

namespace Jube.Test.Audit.Workers.Support
{
    internal static class WorkersAbandonedHost
    {
        public static async Task RedeliverAsync<T>(RespMessageQueueName name, RespMessageQueueOwner owner, T message,
            Func<RespMessageQueueBatch<T>, CancellationToken, Task> work)
        {
            await using var second = TestRespMessageQueueHost.Create();
            var secondQueue = new RespMessageQueue<T>(name, second.Connection, () => [owner]);

            var first = TestRespMessageQueueHost.Create(heartbeatInterval: TimeSpan.FromHours(1),
                heartbeatExpiry: TimeSpan.FromSeconds(1));

            try
            {
                var firstQueue = new RespMessageQueue<T>(name, first.Connection, () => [owner]);
                await firstQueue.EnqueueAsync(owner, message, CancellationToken.None);
                var batch = await firstQueue.TryDequeueAsync(owner, 100, CancellationToken.None);
                await work(batch, CancellationToken.None);
            }
            finally
            {
                await first.AbandonAsync();
            }

            await QueueProbe.UntilAsync(async () =>
            {
                await second.Connection.SweepAsync();

                return await secondQueue.CountAsync(owner, CancellationToken.None) == 1;
            });

            await QueueProbe.RunUntilAsync(secondQueue, 100, work, () => QueueProbe.SettledAsync(secondQueue, owner));
        }
    }
}
