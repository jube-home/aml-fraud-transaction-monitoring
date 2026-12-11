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

using StackExchange.Redis;

namespace Jube.ResilientRespConnection
{
    public sealed class RespSubscription : IDisposable, IAsyncDisposable
    {
        private readonly RespConnectionHolder holder;
        private int disposed;

        internal RespSubscription(RespConnectionHolder holder, RedisChannel channel,
            Action<RedisChannel, RedisValue> handler)
        {
            this.holder = holder;
            Channel = channel;
            Handler = handler;
        }

        public RedisChannel Channel { get; }
        public Action<RedisChannel, RedisValue> Handler { get; }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) == 1)
            {
                return;
            }

            holder.Remove(this);
        }

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref disposed, 1) == 1)
            {
                return;
            }

            await holder.RemoveAsync(this).ConfigureAwait(false);
        }
    }
}
