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

using Jube.ResilientRespConnection.Models;
using StackExchange.Redis;

namespace Jube.ResilientRespConnection
{
    public sealed class RespConnectionHolder
    {
        private readonly SemaphoreSlim gate = new(1, 1);
        private readonly List<RespSubscription> subscriptions = [];
        private RespConnection current;

        public RespConnectionHolder(RespConnection initial)
        {
            current = initial ?? throw new ArgumentNullException(nameof(initial));
        }

        public RespConnectionHolder(ConnectionMultiplexer multiplexer) : this(new RespConnection(multiplexer))
        {
        }

        public RespConnection Current => Volatile.Read(ref current);

        public IDatabase Database => Volatile.Read(ref current).Database;

        public int SubscriptionCount
        {
            get
            {
                gate.Wait();

                try
                {
                    return subscriptions.Count;
                }
                finally
                {
                    gate.Release();
                }
            }
        }

        public RespSubscription Subscribe(RedisChannel channel, Action<RedisChannel, RedisValue> handler)
        {
            gate.Wait();

            try
            {
                var subscription = new RespSubscription(this, channel, handler);
                Current.Multiplexer.GetSubscriber().Subscribe(channel, handler);
                subscriptions.Add(subscription);

                return subscription;
            }
            finally
            {
                gate.Release();
            }
        }

        public async Task<RespSubscription> SubscribeAsync(RedisChannel channel,
            Action<RedisChannel, RedisValue> handler)
        {
            await gate.WaitAsync().ConfigureAwait(false);

            try
            {
                var subscription = new RespSubscription(this, channel, handler);
                await Current.Multiplexer.GetSubscriber().SubscribeAsync(channel, handler).ConfigureAwait(false);
                subscriptions.Add(subscription);

                return subscription;
            }
            finally
            {
                gate.Release();
            }
        }

        public async Task<RespConnection> SwapAsync(RespConnection next)
        {
            ArgumentNullException.ThrowIfNull(next);

            await gate.WaitAsync().ConfigureAwait(false);

            try
            {
                var subscriber = next.Multiplexer.GetSubscriber();
                var subscribed = new List<RespSubscription>();

                try
                {
                    foreach (var subscription in subscriptions)
                    {
                        await subscriber.SubscribeAsync(subscription.Channel, subscription.Handler)
                            .ConfigureAwait(false);
                        subscribed.Add(subscription);
                    }
                }
                catch
                {
                    foreach (var subscription in subscribed)
                    {
                        try
                        {
                            await subscriber.UnsubscribeAsync(subscription.Channel, subscription.Handler)
                                .ConfigureAwait(false);
                        }
                        // ReSharper disable once EmptyGeneralCatchClause
                        // codeql[cs/empty-catch-block]
                        catch (Exception exception) when (exception is not OutOfMemoryException)
                        {
                        }
                    }

                    throw;
                }

                return Interlocked.Exchange(ref current, next);
            }
            finally
            {
                gate.Release();
            }
        }

        internal void Remove(RespSubscription subscription)
        {
            gate.Wait();

            try
            {
                if (!subscriptions.Remove(subscription))
                {
                    return;
                }

                try
                {
                    Current.Multiplexer.GetSubscriber().Unsubscribe(subscription.Channel, subscription.Handler);
                }
                // ReSharper disable once EmptyGeneralCatchClause
                // codeql[cs/empty-catch-block]
                catch (Exception exception) when (exception is not OutOfMemoryException)
                {
                }
            }
            finally
            {
                gate.Release();
            }
        }

        internal async Task RemoveAsync(RespSubscription subscription)
        {
            await gate.WaitAsync().ConfigureAwait(false);

            try
            {
                if (subscriptions.Remove(subscription))
                {
                    try
                    {
                        await Current.Multiplexer.GetSubscriber()
                            .UnsubscribeAsync(subscription.Channel, subscription.Handler).ConfigureAwait(false);
                    }
                    // ReSharper disable once EmptyGeneralCatchClause
                    // codeql[cs/empty-catch-block]
                    catch (Exception exception) when (exception is not OutOfMemoryException)
                    {
                    }
                }
            }
            finally
            {
                gate.Release();
            }
        }
    }
}