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

using Jube.BackgroundJobs.PlatformHold;

namespace Jube.Service.Query.JobAwait
{
    public static class JobAwaiter
    {
        public const int DefaultWaitSeconds = 120;
        public const int MaximumWaitSeconds = 150;

        private static readonly TimeSpan poll = TimeSpan.FromMilliseconds(500);

        public static TimeSpan Clamp(int waitSeconds)
        {
            return TimeSpan.FromSeconds(Math.Clamp(waitSeconds, 0, MaximumWaitSeconds));
        }

        public static Task<T> WaitAsync<T>(Func<CancellationToken, Task<T>> read, Func<T, bool> isTerminal,
            int waitSeconds, CancellationToken token = default)
        {
            return WaitAsync(read, isTerminal, Clamp(waitSeconds), poll, token);
        }

        internal static async Task<T> WaitAsync<T>(Func<CancellationToken, Task<T>> read, Func<T, bool> isTerminal,
            TimeSpan wait, TimeSpan interval, CancellationToken token = default)
        {
            var until = DateTime.UtcNow + wait;

            while (true)
            {
                await PlatformHoldGate.WaitAsync("JobAwaiter", token).ConfigureAwait(false);

                var current = await read(token).ConfigureAwait(false);

                if (isTerminal(current) || DateTime.UtcNow >= until)
                {
                    return current;
                }

                await Task.Delay(interval, token).ConfigureAwait(false);
            }
        }
    }
}
