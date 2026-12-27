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

using Jube.LoadTest.Interfaces;
using Jube.LoadTest.Models;

namespace Jube.LoadTest
{
    public sealed class RateScheduler
    {
        private readonly ILoadClock clock;
        private readonly int maxBurst;
        private readonly int ratePerSecond;
        private readonly long totalRequests;

        public RateScheduler(ILoadClock clock, int ratePerSecond, long totalRequests, int maxBurst = 2)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(ratePerSecond, 1);
            ArgumentOutOfRangeException.ThrowIfNegative(totalRequests);
            ArgumentOutOfRangeException.ThrowIfLessThan(maxBurst, 1);

            this.clock = clock;
            this.ratePerSecond = ratePerSecond;
            this.totalRequests = totalRequests;
            this.maxBurst = maxBurst;
        }

        public long DueTicks(long index)
        {
            return (long)((decimal)index * clock.Frequency / ratePerSecond);
        }

        public async Task RunAsync(Func<ScheduledSend, ValueTask> dispatch, CancellationToken token)
        {
            long index = 0;
            var burst = 0;

            while (index < totalRequests)
            {
                token.ThrowIfCancellationRequested();

                var due = DueTicks(index);

                if (clock.Ticks < due)
                {
                    burst = 0;
                    await clock.DelayUntilAsync(due, token).ConfigureAwait(false);

                    continue;
                }

                if (burst >= maxBurst)
                {
                    burst = 0;
                    await Task.Yield();

                    continue;
                }

                burst++;
                await dispatch(new ScheduledSend(index, due)).ConfigureAwait(false);
                index++;
            }
        }
    }
}