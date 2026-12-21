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
using System.Linq;
using System.Net.Sockets;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Middlewares;
using Jube.Service.Invoke.Models;
using Jube.Test.AskJooby;
using Jube.Test.Infrastructure;
using Npgsql;
using Xunit;

namespace Jube.Test.App.Middlewares
{
    [Collection("EvalExpressionRegistry")]
    [Trait("Category", "Unit")]
    public sealed class ApiKeyUserStateCacheTests
    {
        private static InvokeUserState Allowed(params int[] permissions)
        {
            return new InvokeUserState(false, true, new HashSet<int>(permissions), [7]);
        }

        private static InvokeUserState Blocked()
        {
            return new InvokeUserState(true, false, new HashSet<int>(), []);
        }

        private static ApiKeyUserStateCache Cache(ManualTimeProvider time, Func<string, Task<InvokeUserState>> loader,
            string? seconds = null, TestLog? log = null)
        {
            return new ApiKeyUserStateCache(
                TestDynamicEnvironment.Create(seconds == null
                    ? null
                    : new Dictionary<string, string> { { "ApiKeyUserStateCacheSeconds", seconds } }),
                log ?? TestLog.NoOp, null, time, loader);
        }

        private static Task<InvokeUserState> UnreachableAsync(string _)
        {
            throw new SocketException((int)SocketError.ConnectionRefused);
        }

        [Fact]
        public async Task ASecondRequestOfTheSameUserWithinTheWindowDoesNotReadTheDatabaseAsync()
        {
            var reads = 0;

            var cache = Cache(new ManualTimeProvider(), _ =>
            {
                reads++;

                return Task.FromResult(Allowed());
            });

            await cache.GetAsync("alice");
            await cache.GetAsync("alice");
            await cache.GetAsync("bob");

            reads.Should().Be(2);
        }

        [Fact]
        public async Task TheStateIsReadAgainOnceTheWindowHasPassedAsync()
        {
            var time = new ManualTimeProvider();
            var blocked = false;
            // ReSharper disable once AccessToModifiedClosure
            var cache = Cache(time, _ => Task.FromResult(blocked ? Blocked() : Allowed()));

            (await cache.GetAsync("alice")).Blocked.Should().BeFalse();

            blocked = true;
            time.Advance(TimeSpan.FromSeconds(ApiKeyUserStateCache.DefaultSeconds - 1));
            (await cache.GetAsync("alice")).Blocked.Should().BeFalse();

            time.Advance(TimeSpan.FromSeconds(2));
            (await cache.GetAsync("alice")).Blocked.Should().BeTrue();
        }

        [Fact]
        public async Task AChangeAnnouncedForAUserIsReadAtOnceWithoutWaitingForTheWindowAsync()
        {
            var blocked = false;
            // ReSharper disable once AccessToModifiedClosure
            var cache = Cache(new ManualTimeProvider(), _ => Task.FromResult(blocked ? Blocked() : Allowed()));

            (await cache.GetAsync("alice")).Blocked.Should().BeFalse();

            blocked = true;
            (await cache.GetAsync("alice")).Blocked.Should().BeFalse();

            cache.Invalidate("alice");
            (await cache.GetAsync("alice")).Blocked.Should().BeTrue();
        }

        [Fact]
        public async Task AChangeAnnouncedForOneUserLeavesTheOthersHeldAsync()
        {
            var reads = new List<string>();

            var cache = Cache(new ManualTimeProvider(), name =>
            {
                reads.Add(name);

                return Task.FromResult(Allowed());
            });

            await cache.GetAsync("alice");
            await cache.GetAsync("bob");
            cache.Invalidate("alice");
            await cache.GetAsync("alice");
            await cache.GetAsync("bob");

            reads.Should().Equal("alice", "bob", "alice");
        }

        [Fact]
        public async Task AChangeAnnouncedForNoUserInParticularReadsEveryUserAgainAsync()
        {
            var reads = 0;

            var cache = Cache(new ManualTimeProvider(), _ =>
            {
                reads++;

                return Task.FromResult(Allowed());
            });

            await cache.GetAsync("alice");
            await cache.GetAsync("bob");
            cache.Invalidate(null);
            await cache.GetAsync("alice");
            await cache.GetAsync("bob");

            reads.Should().Be(4);
        }

        [Fact]
        public Task AUserNotHeldIsRefusedWhenTheDatabaseIsUnreachableAsync()
        {
            var cache = Cache(new ManualTimeProvider(), UnreachableAsync);

            var act = async () => await cache.GetAsync("alice");

            return act.Should().ThrowAsync<SocketException>();
        }

        [Fact]
        public async Task AUserWhoseChangeWasAnnouncedIsRefusedWhenTheDatabaseIsUnreachableAsync()
        {
            var reachable = true;

            var cache = Cache(new ManualTimeProvider(),
                // ReSharper disable once AccessToModifiedClosure
                name => reachable ? Task.FromResult(Allowed()) : UnreachableAsync(name));

            await cache.GetAsync("alice");
            reachable = false;
            cache.Invalidate("alice");

            var act = async () => await cache.GetAsync("alice");

            await act.Should().ThrowAsync<SocketException>();
        }

        [Fact]
        public async Task AnExpiredStateIsServedWhileTheDatabaseIsUnreachableAndNotReadAgainUntilTheNextWindowAsync()
        {
            var time = new ManualTimeProvider();
            var reachable = true;
            var reads = 0;

            var cache = Cache(time, name =>
            {
                reads++;

                // ReSharper disable once AccessToModifiedClosure
                return reachable ? Task.FromResult(Blocked()) : UnreachableAsync(name);
            });

            (await cache.GetAsync("alice")).Blocked.Should().BeTrue();

            reachable = false;
            time.Advance(TimeSpan.FromSeconds(ApiKeyUserStateCache.DefaultSeconds + 1));

            (await cache.GetAsync("alice")).Blocked.Should().BeTrue();
            (await cache.GetAsync("alice")).Blocked.Should().BeTrue();
            reads.Should().Be(2);

            reachable = true;
            time.Advance(TimeSpan.FromSeconds(ApiKeyUserStateCache.DefaultSeconds + 1));
            await cache.GetAsync("alice");
            reads.Should().Be(3);
        }

        [Fact]
        public async Task AnExpiredStateIsNotServedWhenTheCallerAsksForItNotToBeAsync()
        {
            var time = new ManualTimeProvider();
            var reachable = true;

            // ReSharper disable once AccessToModifiedClosure
            var cache = Cache(time, name => reachable ? Task.FromResult(Allowed()) : UnreachableAsync(name));

            await cache.GetAsync("alice", false);
            reachable = false;
            (await cache.GetAsync("alice", false)).Blocked.Should().BeFalse();

            time.Advance(TimeSpan.FromSeconds(ApiKeyUserStateCache.DefaultSeconds + 1));

            var act = async () => await cache.GetAsync("alice", false);

            await act.Should().ThrowAsync<SocketException>();
            (await cache.GetAsync("alice")).Blocked.Should().BeFalse();
            await act.Should().ThrowAsync<SocketException>("what was served after it expired is not served elsewhere");
        }

        [Fact]
        public async Task TheDatabaseBeingUnreachableIsWarnedOnceInAWhileAsync()
        {
            var time = new ManualTimeProvider();
            var reachable = true;
            var log = new TestLog();

            // ReSharper disable once AccessToModifiedClosure
            var cache = Cache(time, name => reachable ? Task.FromResult(Allowed()) : UnreachableAsync(name), null, log);

            await cache.GetAsync("alice");
            await cache.GetAsync("bob");
            reachable = false;

            for (var i = 0; i < 3; i++)
            {
                time.Advance(TimeSpan.FromSeconds(ApiKeyUserStateCache.DefaultSeconds + 1));
                await cache.GetAsync("alice");
                await cache.GetAsync("bob");
            }

            log.Entries.Count(c => c.Level == "WARN").Should().Be(3);
        }

        [Fact]
        public async Task AConnectionAcquisitionTimeoutIsNotAnsweredWithTheStateHeldAsync()
        {
            var time = new ManualTimeProvider();
            var exhausted = false;

            // ReSharper disable once AccessToModifiedClosure
            var cache = Cache(time, _ => exhausted
                ? throw new NpgsqlException("The connection pool has been exhausted.", new TimeoutException())
                : Task.FromResult(Allowed()));

            await cache.GetAsync("alice");
            exhausted = true;
            time.Advance(TimeSpan.FromSeconds(ApiKeyUserStateCache.DefaultSeconds + 1));

            var act = async () => await cache.GetAsync("alice");

            await act.Should().ThrowAsync<NpgsqlException>();
        }

        [Fact]
        public async Task AnErrorThatIsNotUnavailabilityIsNotAnsweredWithTheStateHeldAsync()
        {
            var time = new ManualTimeProvider();
            var broken = false;

            // ReSharper disable once AccessToModifiedClosure
            var cache = Cache(time, _ => broken
                ? throw new InvalidOperationException("defect")
                : Task.FromResult(Allowed()));

            await cache.GetAsync("alice");
            broken = true;
            time.Advance(TimeSpan.FromSeconds(ApiKeyUserStateCache.DefaultSeconds + 1));

            var act = async () => await cache.GetAsync("alice");

            await act.Should().ThrowAsync<InvalidOperationException>();
        }

        [Fact]
        public async Task AWindowOfZeroReadsTheDatabaseOnEveryRequestAndNeverServesWhatIsHeldAsync()
        {
            var reads = 0;

            var cache = Cache(new ManualTimeProvider(), _ =>
            {
                reads++;

                return Task.FromResult(Allowed());
            }, "0");

            await cache.GetAsync("alice");
            await cache.GetAsync("alice");

            reads.Should().Be(2);
        }

        [Fact]
        public Task AWindowOfZeroRefusesWhenTheDatabaseIsUnreachableAsync()
        {
            var cache = Cache(new ManualTimeProvider(), UnreachableAsync, "0");

            var act = async () => await cache.GetAsync("alice");

            return act.Should().ThrowAsync<SocketException>();
        }

        [Theory]
        [InlineData(null, 60)]
        [InlineData("12", 12)]
        [InlineData("0", 0)]
        [InlineData("-3", 0)]
        [InlineData("99999", 3600)]
        [InlineData("soon", 60)]
        public void TheWindowIsReadFromTheSettingAndKeptWithinItsBounds(string? setting, int expected)
        {
            Cache(new ManualTimeProvider(), _ => Task.FromResult(Allowed()), setting).Seconds.Should().Be(expected);
        }
    }
}