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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.LoadTest;
using Xunit;

namespace Jube.Test.LoadTest
{
    [Trait("Category", "Unit")]
    public sealed class RateSchedulerTests
    {
        private const int Rate = 300;
        private const int Seconds = 30;
        private const long NanosecondsPerSecond = 1_000_000_000;

        [Fact]
        public async Task ThreeHundredASecondDispatchesNineThousandInThirtySecondsAsync()
        {
            var clock = new ManualLoadClock();
            var dispatchTicks = new List<long>();
            var scheduler = new RateScheduler(clock, Rate, (long)Rate * Seconds);

            await scheduler.RunAsync(_ =>
            {
                dispatchTicks.Add(clock.Ticks);

                return ValueTask.CompletedTask;
            }, CancellationToken.None);

            dispatchTicks.Count.Should().BeInRange(Rate * Seconds - 9, Rate * Seconds + 9);

            for (var second = 0; second < Seconds; second++)
            {
                var inSecond = dispatchTicks.Count(t => t / NanosecondsPerSecond == second);

                inSecond.Should().BeInRange(Rate - 1, Rate + 1, $"second {second} is a whole second of the schedule");
            }
        }

        [Fact]
        public async Task AnOversleepingTimerDoesNotLoseOrBunchRequestsAsync()
        {
            var clock = new ManualLoadClock(1_000_000);
            var lagTicks = new List<long>();
            var scheduler = new RateScheduler(clock, Rate, (long)Rate * Seconds);

            await scheduler.RunAsync(scheduled =>
            {
                lagTicks.Add(clock.Ticks - scheduled.DueTicks);

                return ValueTask.CompletedTask;
            }, CancellationToken.None);

            lagTicks.Count.Should().Be(Rate * Seconds);
            lagTicks.Min().Should().BeGreaterOrEqualTo(0, "a request is never sent before it is due");
            lagTicks.Max().Should()
                .BeLessOrEqualTo(1_000_000, "a late timer is one millisecond late, not cumulatively");
        }

        [Fact]
        public async Task AStallIsCaughtUpAndTheWholeScheduleStillRunsAsync()
        {
            var clock = new ManualLoadClock();
            var indexes = new List<long>();
            var scheduler = new RateScheduler(clock, Rate, (long)Rate * Seconds);

            await scheduler.RunAsync(scheduled =>
            {
                indexes.Add(scheduled.Index);

                if (scheduled.Index == 1000)
                {
                    clock.Ticks += 500_000_000;
                }

                return ValueTask.CompletedTask;
            }, CancellationToken.None);

            indexes.Should().Equal(Enumerable.Range(0, Rate * Seconds).Select(i => (long)i));
        }

        [Fact]
        public async Task ACancelledRunDispatchesNothingAsync()
        {
            var clock = new ManualLoadClock();
            using var cancellation = new CancellationTokenSource();
            await cancellation.CancelAsync();
            var token = cancellation.Token;
            var count = 0;
            var scheduler = new RateScheduler(clock, Rate, (long)Rate * Seconds);

            var run = async () => await scheduler.RunAsync(_ =>
            {
                count++;

                return ValueTask.CompletedTask;
            }, token);

            await run.Should().ThrowAsync<OperationCanceledException>();
            count.Should().Be(0);
        }

        [Fact]
        public void TheDueTimeOfRequestNIsNOverTheRate()
        {
            var scheduler = new RateScheduler(new ManualLoadClock(), Rate, 1);

            scheduler.DueTicks(0).Should().Be(0);
            scheduler.DueTicks(300).Should().Be(NanosecondsPerSecond);
            scheduler.DueTicks(54_000 - 1).Should().BeLessThan(180 * NanosecondsPerSecond);
        }
    }
}