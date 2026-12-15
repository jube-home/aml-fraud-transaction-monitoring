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
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.Helpers.RespMessageQueueSerialization;
using Jube.ResilientRespConnection;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using StackExchange.Redis;

namespace Jube.Test.Infrastructure
{
    public static class TestRespMessageQueues
    {
        private static readonly Lazy<ConnectionMultiplexer> multiplexer = new(() => ConnectionMultiplexer.Connect(
            Environment.GetEnvironmentVariable(RespFactAttribute.Variable) ??
            "localhost,defaultDatabase=1,syncTimeout=30000,asyncTimeout=30000"));

        private static readonly Lazy<RespMessageQueueConnection> connection = new(() => new RespMessageQueueConnection(
            new RespConnectionHolder(multiplexer.Value),
            new RespMessageQueueOptions
            {
                SerializerOptions = RespMessageQueueResolver.Options(true),
                MaximumLength = 1_000_000
            }, TestLog.NoOp));

        public static RespMessageQueueConnection Connection => connection.Value;

        public static IDatabase Database => multiplexer.Value.GetDatabase();

        public static RespMessageQueue<T> Queue<T>(RespMessageQueueName name, params RespMessageQueueOwner[] owners)
        {
            return new RespMessageQueue<T>(name, Connection, () => owners);
        }

        public static RespMessageQueue<T> BoundedQueue<T>(RespMessageQueueName name, int maximumLength,
            params RespMessageQueueOwner[] owners)
        {
            var bounded = new RespMessageQueueConnection(new RespConnectionHolder(multiplexer.Value),
                new RespMessageQueueOptions
                {
                    SerializerOptions = RespMessageQueueResolver.Options(true),
                    MaximumLength = maximumLength
                }, TestLog.NoOp);

            return new RespMessageQueue<T>(name, bounded, () => owners);
        }

        public static async Task<List<T>> TakeAllAsync<T>(RespMessageQueue<T> queue, RespMessageQueueOwner owner)
        {
            var batch = await queue.TryDequeueAsync(owner, 1000, CancellationToken.None);
            await queue.AckAsync(batch, CancellationToken.None);

            return [.. batch.Items];
        }

        public static RespMessageQueue<EntityAnalysisModelInstanceEntryPayload> Archive(
            params RespMessageQueueOwner[] owners)
        {
            return new RespMessageQueue<EntityAnalysisModelInstanceEntryPayload>(RespMessageQueueName.Archive,
                Connection, () => owners);
        }
    }
}