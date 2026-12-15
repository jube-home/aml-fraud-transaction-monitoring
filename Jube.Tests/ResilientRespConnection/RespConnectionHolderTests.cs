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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.ResilientRespConnection;
using Jube.ResilientRespConnection.Models;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.ResilientRespConnection
{
    [Trait("Category", "Unit")]
    public sealed class RespConnectionHolderTests
    {
        private static ConnectionMultiplexer Inert()
        {
            return ConnectionMultiplexer.Connect(
                "127.0.0.1:59999,abortConnect=false,connectTimeout=100,connectRetry=0");
        }

        [Fact]
        public void TheHolderStartsOnTheConnectionItWasGiven()
        {
            var multiplexer = Inert();
            var holder = new RespConnectionHolder(multiplexer);

            holder.Current.Multiplexer.Should().BeSameAs(multiplexer);
            holder.Database.Multiplexer.Should().BeSameAs(multiplexer);
            holder.SubscriptionCount.Should().Be(0);
        }

        [Fact]
        public void AHolderRefusesANullConnection()
        {
            var create = () => new RespConnectionHolder((RespConnection)null!);

            create.Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public async Task ASwapIsVisibleToReadersAndReturnsThePreviousConnectionAsync()
        {
            var first = new RespConnection(Inert());
            var second = new RespConnection(Inert());
            var holder = new RespConnectionHolder(first);

            var previous = await holder.SwapAsync(second);

            previous.Should().BeSameAs(first);
            holder.Current.Should().BeSameAs(second);
            holder.Database.Should().BeSameAs(second.Database);
        }

        [Fact]
        public async Task ASwapToNothingIsRefusedAndTheCurrentConnectionKeptAsync()
        {
            var first = new RespConnection(Inert());
            var holder = new RespConnectionHolder(first);

            var swap = async () => await holder.SwapAsync(null!);

            await swap.Should().ThrowAsync<ArgumentNullException>();
            holder.Current.Should().BeSameAs(first);
        }

        [Fact]
        public async Task ReadersDuringManySwapsAlwaysSeeAWholeConnectionAsync()
        {
            var connections = new[] { new RespConnection(Inert()), new RespConnection(Inert()) };
            var holder = new RespConnectionHolder(connections[0]);
            var torn = 0;
            var stop = false;

            var readers = Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
            {
                // ReSharper disable once AccessToModifiedClosure
                while (!Volatile.Read(ref stop))
                {
                    var seen = holder.Current;

                    if (!ReferenceEquals(seen.Database.Multiplexer, seen.Multiplexer)
                        || !connections.Contains(seen))
                    {
                        Interlocked.Increment(ref torn);
                    }

                    if (!ReferenceEquals(holder.Database.Multiplexer, connections[0].Multiplexer)
                        && !ReferenceEquals(holder.Database.Multiplexer, connections[1].Multiplexer))
                    {
                        Interlocked.Increment(ref torn);
                    }
                }
            })).ToList();

            for (var i = 0; i < 1000; i++)
            {
                await holder.SwapAsync(connections[(i + 1) % 2]);
            }

            Volatile.Write(ref stop, true);
            await Task.WhenAll(readers);

            torn.Should().Be(0);
        }

        [Fact]
        public async Task ConcurrentSwapsLeaveExactlyOneOfTheConnectionsCurrentAsync()
        {
            var connections = Enumerable.Range(0, 8).Select(_ => new RespConnection(Inert())).ToList();
            var holder = new RespConnectionHolder(connections[0]);

            var previous = await Task.WhenAll(connections.Skip(1).Select(c => Task.Run(() => holder.SwapAsync(c))));

            connections.Should().Contain(holder.Current);
            previous.Distinct().Should()
                .HaveCount(previous.Length, "each swap hands back a different previous connection");
        }

        [Fact]
        public void AConnectionBuiltWithASentinelKeepsItsServiceName()
        {
            var master = Inert();
            var sentinel = Inert();
            var connection = new RespConnection(master, sentinel, "mymaster");

            connection.SentinelMultiplexer.Should().BeSameAs(sentinel);
            connection.SentinelServiceName.Should().Be("mymaster");
            new RespConnection(master).SentinelMultiplexer.Should().BeNull();
        }
    }
}