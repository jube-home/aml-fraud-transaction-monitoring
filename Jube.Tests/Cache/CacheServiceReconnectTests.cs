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
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Cache;
using Jube.Cache.Models;
using Jube.Cache.Resp.Callback;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Cache
{
    [Trait("Category", "Service")]
    [Collection("JubeCache")]
    public sealed class CacheServiceReconnectTests
    {
        private static readonly string server = Environment.GetEnvironmentVariable(RespFactAttribute.Variable)!;

        private static CacheService Create(TestLog log, Func<RespConnectSettings>? settings = null)
        {
            return new CacheService(server, () => "unused-postgres-connection-string",
                new ConcurrentDictionary<Guid, TaskCompletionSource<Callback>>(), 3000, false, false, 50_000_000,
                false, false, false, false, TimeSpan.FromDays(1), false, log, connectSettings: settings)
            {
                OldConnectionGrace = TimeSpan.Zero
            };
        }

        private static string Variant()
        {
            return server + ",name=ZzReconnect" + Guid.NewGuid().ToString("N");
        }

        [RespFact]
        public async Task ReconnectingToTheStringItAlreadyHasIsANoOpAsync()
        {
            var cache = Create(new TestLog());
            var before = cache.ConnectionHolder.Current;

            try
            {
                (await cache.ReconnectAsync(server)).Should().Be(RespReconnectOutcome.Unchanged);
                cache.ConnectionHolder.Current.Should().BeSameAs(before);
            }
            finally
            {
                await cache.DisposeAsync();
            }
        }

        [RespFact]
        public async Task AFailedConnectKeepsTheOldConnectionAndLogsNothingOfTheConnectionStringAsync()
        {
            var log = new TestLog();
            var cache = Create(log);
            var before = cache.ConnectionHolder.Current;
            const string unreachable =
                "secret-host.invalid:59998,password=secret-pass,connectTimeout=300,connectRetry=1";

            try
            {
                (await cache.ReconnectAsync(unreachable)).Should().Be(RespReconnectOutcome.Failed);

                cache.ConnectionHolder.Current.Should().BeSameAs(before);
                cache.ConnectionMultiplexer.IsConnected.Should().BeTrue();

                var error = log.Entries.Should().ContainSingle(e => e.Level == "ERROR").Which;
                error.Message.Should().NotContain("secret").And.NotContain("59998");

                (await cache.ReconnectAsync(unreachable)).Should().Be(RespReconnectOutcome.Failed,
                    "a failed target is not remembered as current, so a later attempt tries again");

                await cache.ResilientRespResilientRespDatabase.StringSetAsync("ZzReconnectKeep", "kept",
                    TimeSpan.FromMinutes(1));
                (await cache.ResilientRespResilientRespDatabase.StringGetAsync("ZzReconnectKeep")).ToString().Should()
                    .Be("kept");
            }
            finally
            {
                await cache.ConnectionMultiplexer.GetDatabase().KeyDeleteAsync("ZzReconnectKeep");
                await cache.DisposeAsync();
            }
        }

        [RespFact]
        public async Task ASuccessfulReconnectMovesTheDatabaseTheCallersHoldAndClosesTheOldMultiplexerAsync()
        {
            var cache = Create(new TestLog());
            var before = cache.ConnectionHolder.Current;
            var database = cache.ResilientRespResilientRespDatabase;

            try
            {
                (await cache.ReconnectAsync(Variant())).Should().Be(RespReconnectOutcome.Switched);

                cache.ConnectionHolder.Current.Should().NotBeSameAs(before);
                cache.ConnectionMultiplexer.Should().NotBeSameAs(before.Multiplexer);
                cache.ResilientRespResilientRespDatabase.Should().BeSameAs(database,
                    "the database object the repositories captured is the same one and follows the holder");
                before.Multiplexer.IsConnected.Should().BeFalse();

                await database.StringSetAsync("ZzReconnectMoved", "moved", TimeSpan.FromMinutes(1));
                (await cache.ConnectionMultiplexer.GetDatabase().StringGetAsync("ZzReconnectMoved")).ToString().Should()
                    .Be("moved", "the captured database now reads and writes through the new multiplexer");
            }
            finally
            {
                await cache.ConnectionMultiplexer.GetDatabase().KeyDeleteAsync("ZzReconnectMoved");
                await cache.DisposeAsync();
            }
        }

        [RespFact]
        public async Task TwoConcurrentReconnectsToTheSameStringSwitchOnceAsync()
        {
            var cache = Create(new TestLog());
            var target = Variant();

            try
            {
                var outcomes = await Task.WhenAll(Enumerable.Range(0, 6)
                    .Select(_ => Task.Run(() => cache.ReconnectAsync(target))));

                outcomes.Count(c => c == RespReconnectOutcome.Switched).Should().Be(1);
                outcomes.Count(c => c == RespReconnectOutcome.Unchanged).Should().Be(5);
            }
            finally
            {
                await cache.DisposeAsync();
            }
        }

        [RespFact]
        public async Task ConcurrentReconnectsToDifferentStringsAreSerialisedAndEachSwitchesAsync()
        {
            var cache = Create(new TestLog());

            try
            {
                var outcomes = await Task.WhenAll(Enumerable.Range(0, 4)
                    .Select(_ => Task.Run(() => cache.ReconnectAsync(Variant()))));

                outcomes.Should().OnlyContain(c => c == RespReconnectOutcome.Switched);
                cache.ConnectionMultiplexer.IsConnected.Should().BeTrue();
            }
            finally
            {
                await cache.DisposeAsync();
            }
        }

        [RespFact]
        public async Task EachReconnectReadsTheConnectTimeSettingsAgainAsync()
        {
            var reads = 0;
            var cache = Create(new TestLog(), () =>
            {
                Interlocked.Increment(ref reads);

                return new RespConnectSettings();
            });

            try
            {
                await cache.ReconnectAsync(Variant());
                await cache.ReconnectAsync(Variant());

                reads.Should().Be(2);
            }
            finally
            {
                await cache.DisposeAsync();
            }
        }

        [RespFact]
        public async Task ReconnectingToNothingIsRefusedAsync()
        {
            var cache = Create(new TestLog());

            try
            {
                var reconnect = async () => await cache.ReconnectAsync(string.Empty);

                await reconnect.Should().ThrowAsync<ArgumentException>();
            }
            finally
            {
                await cache.DisposeAsync();
            }
        }
    }
}