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
using System.Linq;
using System.Threading.Tasks;
using Jube.Engine.Helpers;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.Engine.Queues;
using Jube.Test.Infrastructure;
using MessagePack;

namespace Jube.Test.Audit.Workers.Support
{
    internal static class WorkersTwoConsumers
    {
        private static RespMessageQueueConnection Connection(TestRespMessageQueueHost host,
            MessagePackSerializerOptions? serializer)
        {
            return serializer == null
                ? host.Connection
                : new RespMessageQueueConnection(host.CacheService.ConnectionHolder,
                    new RespMessageQueueOptions { SerializerOptions = serializer, MaximumLength = 1_000_000 },
                    TestLog.NoOp);
        }

        public static async Task<int> DrainOneMessageAsync<T>(RespMessageQueueName name, RespMessageQueueOwner owner,
            T message, int batchSize, Func<RespMessageQueueBatch<T>, CancellationToken, Task> work,
            MessagePackSerializerOptions? serializer = null)
        {
            await using var first = TestRespMessageQueueHost.Create();
            await using var second = TestRespMessageQueueHost.Create();
            var firstQueue = new RespMessageQueue<T>(name, Connection(first, serializer), () => [owner]);
            var secondQueue = new RespMessageQueue<T>(name, Connection(second, serializer), () => [owner]);
            await firstQueue.EnqueueAsync(owner, message, CancellationToken.None);
            var batchesWithWork = 0;

            using var stopping = new CancellationTokenSource();
            var runs = new[] { firstQueue, secondQueue }.Select(queue => RespMessageQueueRelay.RunAsync(queue,
                batchSize, CountingAsync, (_, _) => Task.CompletedTask, "WorkersTwoConsumers",
                TestLog.NoOp, stopping.Token,
                initialBackoff: TimeSpan.FromMilliseconds(50),
                maximumBackoff: TimeSpan.FromMilliseconds(200))).ToList();

            try
            {
                await QueueProbe.UntilAsync(async () =>
                    Volatile.Read(ref batchesWithWork) > 0 && await QueueProbe.SettledAsync(firstQueue, owner));
            }
            finally
            {
                await stopping.CancelAsync();
                // ReSharper disable once MethodSupportsCancellation
                await Task.WhenAll(runs).WaitAsync(TimeSpan.FromSeconds(60));
            }

            return batchesWithWork;

            Task CountingAsync(RespMessageQueueBatch<T> batch, CancellationToken token)
            {
                if (batch.Items.Count > 0)
                {
                    Interlocked.Increment(ref batchesWithWork);
                }

                return work(batch, token);
            }
        }
    }
}