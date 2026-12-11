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
using System.Threading.Tasks;
using Jube.Engine.Helpers.RespMessageQueueSerialization;
using Jube.ResilientRespConnection;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using StackExchange.Redis;

namespace Jube.Test.Infrastructure
{
    public sealed class UnreachableRespMessageQueues : IAsyncDisposable
    {
        private readonly ConnectionMultiplexer multiplexer;
        private readonly RespMessageQueueConnection connection;

        public UnreachableRespMessageQueues()
        {
            multiplexer = ConnectionMultiplexer.Connect(
                "127.0.0.1:1,abortConnect=false,connectTimeout=250,syncTimeout=500,asyncTimeout=500");
            connection = new RespMessageQueueConnection(new RespConnectionHolder(multiplexer),
                new RespMessageQueueOptions { SerializerOptions = RespMessageQueueResolver.Options(true) },
                TestLog.NoOp);
        }

        public RespMessageQueue<T> Queue<T>(RespMessageQueueName name)
        {
            return new RespMessageQueue<T>(name, connection, () => []);
        }

        public async ValueTask DisposeAsync()
        {
            connection.Dispose();
            await multiplexer.DisposeAsync().ConfigureAwait(false);
        }
    }
}
