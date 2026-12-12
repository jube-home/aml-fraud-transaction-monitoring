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

namespace Jube.BackgroundJobs
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using Models;

    public static class JobWakeSignal
    {
        private static readonly ConcurrentDictionary<string, JobWakeState> states = new(StringComparer.Ordinal);

        public static void Signal(string name)
        {
            states.GetOrAdd(name, _ => new JobWakeState()).Signal();
        }

        public static async Task<bool> WaitAsync(string name, TimeSpan delay, CancellationToken token)
        {
            var state = states.GetOrAdd(name, _ => new JobWakeState());
            var signalled = state.EnterAsync();

            if (signalled is null)
            {
                token.ThrowIfCancellationRequested();

                return true;
            }

            using var stopDelay = CancellationTokenSource.CreateLinkedTokenSource(token);
            var elapsed = Task.Delay(delay, stopDelay.Token);

            if (await Task.WhenAny(signalled, elapsed).ConfigureAwait(false) == signalled)
            {
                await stopDelay.CancelAsync().ConfigureAwait(false);
                state.Clear();
                token.ThrowIfCancellationRequested();

                return true;
            }

            await elapsed.ConfigureAwait(false);

            return false;
        }
    }
}