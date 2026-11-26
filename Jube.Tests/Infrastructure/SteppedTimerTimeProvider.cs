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
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Jube.Test.Infrastructure
{
    public sealed class SteppedTimerTimeProvider : TimeProvider
    {
        private readonly object gate = new();
        private readonly List<SteppedTimer> timers = new();
        private long ticks;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public TimeSpan Elapsed
        {
            get
            {
                lock (gate)
                {
                    return TimeSpan.FromTicks(ticks);
                }
            }
        }

        public override long GetTimestamp()
        {
            lock (gate)
            {
                return ticks;
            }
        }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new SteppedTimer(this, callback, state);

            lock (gate)
            {
                timers.Add(timer);
            }

            timer.Change(dueTime, period);

            return timer;
        }

        public void Advance(TimeSpan by)
        {
            List<SteppedTimer> due;

            lock (gate)
            {
                ticks += by.Ticks;
                due = timers.Where(t => t.IsDue(ticks)).ToList();
            }

            foreach (var timer in due)
            {
                timer.Fire();
            }
        }

        internal long Now()
        {
            lock (gate)
            {
                return ticks;
            }
        }

        internal void Remove(SteppedTimer timer)
        {
            lock (gate)
            {
                timers.Remove(timer);
            }
        }
    }
}
