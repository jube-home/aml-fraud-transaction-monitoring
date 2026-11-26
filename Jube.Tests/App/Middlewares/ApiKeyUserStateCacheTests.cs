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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Middlewares;
using Jube.Test.AskJooby;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.App.Middlewares
{
    [Collection("EvalExpressionRegistry")]
    [Trait("Category", "Unit")]
    public sealed class ApiKeyUserStateCacheTests
    {
        private static ApiKeyUserStateCache Cache(ManualTimeProvider time, string? seconds = null)
        {
            return new ApiKeyUserStateCache(
                TestDynamicEnvironment.Create(seconds == null
                    ? null
                    : new Dictionary<string, string> { { "ApiKeyUserStateCacheSeconds", seconds } }), time);
        }

        [Fact]
        public async Task ASecondRequestOfTheSameUserWithinTheWindowDoesNotReadTheDatabaseAsync()
        {
            var cache = Cache(new ManualTimeProvider());
            var reads = 0;

            Task<bool> ReadAsync()
            {
                reads++;

                return Task.FromResult(false);
            }

            (await cache.IsBlockedAsync("alice", ReadAsync)).Should().BeFalse();
            (await cache.IsBlockedAsync("alice", ReadAsync)).Should().BeFalse();
            (await cache.IsBlockedAsync("bob", ReadAsync)).Should().BeFalse();

            reads.Should().Be(2);
        }

        [Fact]
        public async Task TheStateIsReadAgainOnceTheWindowHasPassedSoABlockedUserIsRefusedAfterAtMostThatLongAsync()
        {
            var time = new ManualTimeProvider();
            var cache = Cache(time);
            var blocked = false;

            Task<bool> ReadAsync()
            {
                return Task.FromResult(blocked);
            }

            (await cache.IsBlockedAsync("alice", ReadAsync)).Should().BeFalse();

            blocked = true;
            time.Advance(TimeSpan.FromSeconds(ApiKeyUserStateCache.DefaultSeconds - 1));
            (await cache.IsBlockedAsync("alice", ReadAsync)).Should().BeFalse();

            time.Advance(TimeSpan.FromSeconds(2));
            (await cache.IsBlockedAsync("alice", ReadAsync)).Should().BeTrue();
        }

        [Fact]
        public async Task AFailedReadIsNotCachedAndTheNextRequestReadsAgainAsync()
        {
            var cache = Cache(new ManualTimeProvider());
            var reads = 0;

            Task<bool> FailsAsync()
            {
                reads++;

                throw new InvalidOperationException("database unavailable");
            }

            var act = async () => await cache.IsBlockedAsync("alice", FailsAsync);

            await act.Should().ThrowAsync<InvalidOperationException>();
            await act.Should().ThrowAsync<InvalidOperationException>();

            reads.Should().Be(2);
        }

        [Fact]
        public async Task AWindowOfZeroReadsTheDatabaseOnEveryRequestAsync()
        {
            var cache = Cache(new ManualTimeProvider(), "0");
            var reads = 0;

            Task<bool> ReadAsync()
            {
                reads++;

                return Task.FromResult(false);
            }

            await cache.IsBlockedAsync("alice", ReadAsync);
            await cache.IsBlockedAsync("alice", ReadAsync);

            reads.Should().Be(2);
        }

        [Theory]
        [InlineData(null, 5)]
        [InlineData("12", 12)]
        [InlineData("0", 0)]
        [InlineData("-3", 0)]
        [InlineData("9999", 60)]
        [InlineData("soon", 5)]
        public void TheWindowIsReadFromTheSettingAndKeptWithinItsBounds(string? setting, int expected)
        {
            Cache(new ManualTimeProvider(), setting).Seconds.Should().Be(expected);
        }
    }
}
