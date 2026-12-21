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
using FluentAssertions;
using Jube.ResilientRespConnection;
using Jube.Test.Infrastructure;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.ResilientRespConnection
{
    [Trait("Category", "Service")]
    public sealed class RespConnectionHolderSubscriptionTests
    {
        private static ConnectionMultiplexer Connect()
        {
            return ConnectionMultiplexer.Connect(Environment.GetEnvironmentVariable(RespFactAttribute.Variable)!);
        }

        [RespFact]
        public async Task ASubscriptionTakenBeforeASwapKeepsDeliveringOnTheNewConnectionAsync()
        {
            await using var first = Connect();
            await using var second = Connect();
            await using var publisher = Connect();

            var holder = new RespConnectionHolder(first);
            var channel = RedisChannel.Pattern($"ZzHolder:{Guid.NewGuid():N}:*");
            var received = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

#pragma warning disable VSTHRD103
            await using var subscription =
                // ReSharper disable once MethodHasAsyncOverload
                holder.Subscribe(channel, (_, value) => received.TrySetResult(value.ToString()));
#pragma warning restore VSTHRD103

            await holder.SwapAsync(new Jube.ResilientRespConnection.Models.RespConnection(second));
            // ReSharper disable once DisposeOnUsingVariable
            await first.DisposeAsync();

            var literal = RedisChannel.Literal(channel.ToString().Replace("*", "x"));
            await publisher.GetSubscriber().PublishAsync(literal, "after-swap");

            (await received.Task.WaitAsync(TimeSpan.FromSeconds(30))).Should().Be("after-swap");
            holder.SubscriptionCount.Should().Be(1);
        }

        [RespFact]
        public async Task ADisposedSubscriptionIsNotCarriedAcrossASwapAsync()
        {
            await using var first = Connect();
            await using var second = Connect();

            var holder = new RespConnectionHolder(first);
            var subscription = await holder.SubscribeAsync(RedisChannel.Pattern($"ZzHolder:{Guid.NewGuid():N}:*"),
                (_, _) => { });

            holder.SubscriptionCount.Should().Be(1);

            await subscription.DisposeAsync();
            await holder.SwapAsync(new Jube.ResilientRespConnection.Models.RespConnection(second));

            holder.SubscriptionCount.Should().Be(0);
        }

        [RespFact]
        public async Task ASwapOntoAnUnreachableConnectionIsRefusedAndTheOldOneKeepsItsSubscriptionsAsync()
        {
            await using var first = Connect();
            await using var dead = await ConnectionMultiplexer.ConnectAsync(
                "127.0.0.1:59999,abortConnect=false,connectTimeout=100,connectRetry=0,syncTimeout=300");

            var holder = new RespConnectionHolder(first);
            var channel = RedisChannel.Pattern($"ZzHolder:{Guid.NewGuid():N}:*");

            await using var subscription = await holder.SubscribeAsync(channel, (_, _) => { });

            // ReSharper disable once AccessToDisposedClosure
            var swap = async () => await holder.SwapAsync(new Jube.ResilientRespConnection.Models.RespConnection(dead));

            await swap.Should().ThrowAsync<Exception>();
            holder.Current.Multiplexer.Should().BeSameAs(first);
            holder.SubscriptionCount.Should().Be(1);
        }
    }
}