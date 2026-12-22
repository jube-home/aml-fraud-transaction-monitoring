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
using System.Net;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Cache;
using Jube.Cache.Orchestrator;
using Jube.Data.Repository.Models;
using Jube.Test.Infrastructure;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Cache
{
    [Trait("Category", "Unit")]
    [Collection("JubeCache")]
    public sealed class CacheServiceTests
    {
        private static readonly EndPoint endPoint = new DnsEndPoint("resp-host", 6379);

        [Fact]
        public void HandleConnectionFailedIncrementsCounterCapturesEventAndLogsError()
        {
            RespConnectionEventCapture.DrainAll();
            var diagnostics = new RespConnectionDiagnosticsCounters();
            var log = new TestLog();
            var exception = new InvalidOperationException("boom");

            var args = new ConnectionFailedEventArgs(new object(), endPoint, ConnectionType.Interactive,
                ConnectionFailureType.SocketClosed, exception, "physical");

            CacheService.HandleConnectionFailed(diagnostics, log, args);

            diagnostics.TakeSnapshot().ConnectionFailedCount.Should().Be(1);

            var captured = RespConnectionEventCapture.DrainAll();
            captured.Should().ContainSingle();
            captured[0].EventType.Should().Be(RespConnectionEventType.ConnectionFailed);
            captured[0].EndPoint.Should().Be(endPoint.ToString());
            captured[0].ConnectionType.Should().Be(ConnectionType.Interactive);
            captured[0].FailureType.Should().Be(ConnectionFailureType.SocketClosed);
            captured[0].Exception.Should().Be(exception.ToString());

            log.Entries.Should().ContainSingle(e => e.Level == "ERROR" && e.Message.Contains("connection failed"));
        }

        [Fact]
        public void ConnectionFailedAndRestoredRaiseTheFailureSignal()
        {
            RespFailureSignal.TakeLatest();
            var failed = new DnsEndPoint("signal-failed", 6379);
            var restored = new DnsEndPoint("signal-restored", 6379);

            CacheService.HandleConnectionFailed(new RespConnectionDiagnosticsCounters(), new TestLog(),
                new ConnectionFailedEventArgs(new object(), failed, ConnectionType.Interactive,
                    ConnectionFailureType.SocketClosed, null!, "physical"));
            CacheService.HandleConnectionRestored(new RespConnectionDiagnosticsCounters(), new TestLog(),
                new ConnectionFailedEventArgs(new object(), restored, ConnectionType.Interactive,
                    ConnectionFailureType.None, null!, "physical"));

            RespFailureSignal.TakeLatest().Select(signal => signal.Endpoint).Should()
                .Contain([failed.ToString(), restored.ToString()]);
        }

        [Fact]
        public void HandleConnectionRestoredIncrementsCounterCapturesEventAndLogsWarning()
        {
            RespConnectionEventCapture.DrainAll();
            var diagnostics = new RespConnectionDiagnosticsCounters();
            var log = new TestLog();

            var args = new ConnectionFailedEventArgs(new object(), endPoint, ConnectionType.Subscription,
                ConnectionFailureType.None, null!, "physical");

            CacheService.HandleConnectionRestored(diagnostics, log, args);

            diagnostics.TakeSnapshot().ConnectionRestoredCount.Should().Be(1);

            var captured = RespConnectionEventCapture.DrainAll();
            captured.Should().ContainSingle();
            captured[0].EventType.Should().Be(RespConnectionEventType.ConnectionRestored);
            captured[0].ConnectionType.Should().Be(ConnectionType.Subscription);

            log.Entries.Should().ContainSingle(e => e.Level == "WARN" && e.Message.Contains("connection restored"));
        }

        [Fact]
        public void HandleErrorMessageIncrementsCounterCapturesEventAndLogsError()
        {
            RespConnectionEventCapture.DrainAll();
            var diagnostics = new RespConnectionDiagnosticsCounters();
            var log = new TestLog();
            var args = new RedisErrorEventArgs(new object(), endPoint, "ERR something went wrong");

            CacheService.HandleErrorMessage(diagnostics, log, args);

            diagnostics.TakeSnapshot().ErrorMessageCount.Should().Be(1);

            var captured = RespConnectionEventCapture.DrainAll();
            captured.Should().ContainSingle();
            captured[0].EventType.Should().Be(RespConnectionEventType.ErrorMessage);
            captured[0].Message.Should().Be("ERR something went wrong");

            log.Entries.Should().ContainSingle(e => e.Level == "ERROR" && e.Message.Contains("returned error message"));
        }

        [Fact]
        public void HandleInternalErrorIncrementsCounterCapturesEventAndLogsError()
        {
            RespConnectionEventCapture.DrainAll();
            var diagnostics = new RespConnectionDiagnosticsCounters();
            var log = new TestLog();
            var exception = new InvalidOperationException("internal boom");

            var args = new InternalErrorEventArgs(new object(), endPoint, ConnectionType.Interactive, exception,
                "ReadFromPipe");

            CacheService.HandleInternalError(diagnostics, log, args);

            diagnostics.TakeSnapshot().InternalErrorCount.Should().Be(1);

            var captured = RespConnectionEventCapture.DrainAll();
            captured.Should().ContainSingle();
            captured[0].EventType.Should().Be(RespConnectionEventType.InternalError);
            captured[0].Origin.Should().Be("ReadFromPipe");
            captured[0].Exception.Should().Be(exception.ToString());

            log.Entries.Should().ContainSingle(e => e.Level == "ERROR" && e.Message.Contains("internal error"));
        }

        [Fact]
        public void HandleConfigurationChangedIncrementsCounterCapturesEventAndLogsWarning()
        {
            RespConnectionEventCapture.DrainAll();
            var diagnostics = new RespConnectionDiagnosticsCounters();
            var log = new TestLog();
            var args = new EndPointEventArgs(new object(), endPoint);

            CacheService.HandleConfigurationChanged(diagnostics, log, args);

            diagnostics.TakeSnapshot().ConfigurationChangedCount.Should().Be(1);

            var captured = RespConnectionEventCapture.DrainAll();
            captured.Should().ContainSingle();
            captured[0].EventType.Should().Be(RespConnectionEventType.ConfigurationChanged);

            log.Entries.Should().ContainSingle(e => e.Level == "WARN" && e.Message.Contains("configuration changed"));
        }

        [Fact]
        public void HandleConfigurationChangedBroadcastIncrementsCounterCapturesEventAndLogsWarning()
        {
            RespConnectionEventCapture.DrainAll();
            var diagnostics = new RespConnectionDiagnosticsCounters();
            var log = new TestLog();
            var args = new EndPointEventArgs(new object(), endPoint);

            CacheService.HandleConfigurationChangedBroadcast(diagnostics, log, args);

            diagnostics.TakeSnapshot().ConfigurationChangedBroadcastCount.Should().Be(1);

            var captured = RespConnectionEventCapture.DrainAll();
            captured.Should().ContainSingle();
            captured[0].EventType.Should().Be(RespConnectionEventType.ConfigurationChangedBroadcast);

            log.Entries.Should()
                .ContainSingle(e => e.Level == "WARN" && e.Message.Contains("configuration change broadcast"));
        }

        [RespFact]
        public async Task TheRateLimitCounterStaysInTheRespServerAndExpiresEvenWhenHashesAreOffloadedToPostgresAsync()
        {
            var cache = new CacheService(Environment.GetEnvironmentVariable(RespFactAttribute.Variable)!,
                () => Environment.GetEnvironmentVariable("JubeTestConnectionString") ?? "unused",
                new System.Collections.Concurrent.ConcurrentDictionary<Guid,
                    TaskCompletionSource<Jube.Cache.Resp.Callback.Callback>>(), 3000, false,
                false, 50_000_000, false, false, false, true, TimeSpan.FromDays(1), false, TestLog.NoOp);

            var source = $"ZzTest{Guid.NewGuid():N}";
            var key = $"RateLimit:ZzOffload:{source}";

            try
            {
                var count = await cache.CacheRateLimitRepository.IncrementRateLimitCacheAsync("ZzOffload", source,
                    TimeSpan.FromDays(1));

                count.Should().Be(1);

                var live = cache.ConnectionMultiplexer.GetDatabase();

                (await live.HashGetAsync(key, "Count")).HasValue.Should().BeTrue(
                    "the counter belongs to the RESP server whatever the hash offload setting says");
                (await live.KeyTimeToLiveAsync(key)).Should().NotBeNull(
                    "a counter without an expiry blocks the caller for ever");
            }
            finally
            {
                await cache.ConnectionMultiplexer.GetDatabase().KeyDeleteAsync(key);
                await cache.ConnectionMultiplexer.DisposeAsync();
            }
        }
    }
}