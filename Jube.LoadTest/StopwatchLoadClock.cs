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

using System.Diagnostics;
using Jube.LoadTest.Interfaces;

namespace Jube.LoadTest
{
    public sealed class StopwatchLoadClock : ILoadClock
    {
        private readonly Stopwatch stopwatch = Stopwatch.StartNew();

        public long Ticks => stopwatch.ElapsedTicks;

        public long Frequency => Stopwatch.Frequency;

        public async Task DelayUntilAsync(long dueTicks, CancellationToken token)
        {
            var remainingTicks = dueTicks - Ticks;

            if (remainingTicks <= 0)
            {
                return;
            }

            var remaining = TimeSpan.FromSeconds((double)remainingTicks / Frequency);

            await Task.Delay(remaining, token).ConfigureAwait(false);
        }
    }
}