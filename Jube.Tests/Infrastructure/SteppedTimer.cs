/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Jube.Test.Infrastructure
{
    internal sealed class SteppedTimer : ITimer
    {
        private readonly SteppedTimerTimeProvider provider;
        private readonly TimerCallback callback;
        private readonly object? state;
        private long dueAt = long.MaxValue;

        public SteppedTimer(SteppedTimerTimeProvider provider, TimerCallback callback, object? state)
        {
            this.provider = provider;
            this.callback = callback;
            this.state = state;
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            dueAt = dueTime == Timeout.InfiniteTimeSpan ? long.MaxValue : provider.Now() + dueTime.Ticks;

            return true;
        }

        public bool IsDue(long now)
        {
            return dueAt <= now;
        }

        public void Fire()
        {
            dueAt = long.MaxValue;
            callback(state);
        }

        public void Dispose()
        {
            dueAt = long.MaxValue;
            provider.Remove(this);
        }

        public ValueTask DisposeAsync()
        {
            Dispose();

            return ValueTask.CompletedTask;
        }
    }
}
