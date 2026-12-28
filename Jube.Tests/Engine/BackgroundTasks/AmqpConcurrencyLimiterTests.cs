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
using Jube.Engine.BackgroundTasks.TaskStarters;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Engine.BackgroundTasks
{
    [Trait("Category", "Unit")]
    public sealed class AmqpConcurrencyLimiterTests
    {
        [Fact]
        public async Task NoMoreThanTheLimitRunAtOnceAndEveryMessageStillRunsAsync()
        {
            using var limiter = new AmqpConcurrencyLimiter(3);
            var running = 0;
            var highest = 0;
            var completed = 0;

            // ReSharper disable once AccessToDisposedClosure
            var work = Enumerable.Range(0, 20).Select(_ => Task.Run(() => limiter.RunAsync(async () =>
            {
                var now = Interlocked.Increment(ref running);

                int seen;

                while ((seen = Volatile.Read(ref highest)) < now &&
                       Interlocked.CompareExchange(ref highest, now, seen) != seen)
                // codeql[cs/empty-block]
                {
                }

                await Task.Delay(20);
                Interlocked.Decrement(ref running);
                Interlocked.Increment(ref completed);
            }, CancellationToken.None))).ToList();

            await Task.WhenAll(work);

            highest.Should().BeLessThanOrEqualTo(3);
            highest.Should().BeGreaterThan(1, "the limit allows concurrency, it does not serialise");
            completed.Should().Be(20, "messages above the bound wait for a slot, none are dropped");
        }

        [Fact]
        public async Task TheSlotIsReleasedWhenTheWorkThrowsAsync()
        {
            using var limiter = new AmqpConcurrencyLimiter(1);

            // ReSharper disable once AccessToDisposedClosure
            var failing = async () => await limiter.RunAsync(() => throw new InvalidOperationException("boom"),
                CancellationToken.None);

            await failing.Should().ThrowAsync<InvalidOperationException>();

            var ran = false;

            await limiter.RunAsync(() =>
            {
                ran = true;

                return Task.CompletedTask;
            }, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(30));

            ran.Should().BeTrue("a throwing message must not leak its slot");
        }

        [Fact]
        public async Task AMessageWaitingForASlotIsDroppedQuietlyWhenTheHostStopsAsync()
        {
            using var limiter = new AmqpConcurrencyLimiter(1);
            using var stop = new CancellationTokenSource();
            var release = new TaskCompletionSource();
            var held = limiter.RunAsync(() => release.Task.WaitAsync(CancellationToken.None), CancellationToken.None);
            var ran = false;

            var waiting = limiter.RunAsync(() =>
            {
                ran = true;

                return Task.CompletedTask;
            }, stop.Token);

            await stop.CancelAsync();
            // ReSharper disable once MethodSupportsCancellation
            await waiting.WaitAsync(TimeSpan.FromSeconds(30));
            release.SetResult();
            await held;

            ran.Should().BeFalse();
        }

        [Theory]
        [InlineData("50", 50)]
        [InlineData("1", 1)]
        [InlineData("0", AmqpConcurrencyLimiter.DefaultLimit)]
        [InlineData("-4", AmqpConcurrencyLimiter.DefaultLimit)]
        [InlineData("many", AmqpConcurrencyLimiter.DefaultLimit)]
        [InlineData(null, AmqpConcurrencyLimiter.DefaultLimit)]
        public void TheLimitComesFromAmqpPrefetchAndAnUnusableValueFallsBackWithAWarn(string? setting, int expected)
        {
            var log = new TestLog();

            using var limiter = AmqpConcurrencyLimiter.FromSetting(setting!, log);

            limiter.Limit.Should().Be(expected);

            var usable = int.TryParse(setting, out var parsed) && parsed > 0;

            log.Entries.Any(e => e.Level == "WARN" && e.Message.Contains("AmqpPrefetch")).Should().Be(!usable);
        }
    }
}