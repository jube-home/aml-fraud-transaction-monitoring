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

using Jube.BackgroundJobs.PlatformHold.Models;

namespace Jube.BackgroundJobs.PlatformHold
{
    public static class PlatformHoldGate
    {
        private static readonly Lock sync = new();
        private static readonly PlatformHoldState state = new();
        private static int heldFlag;
        private static int invocationsInFlight;

        public static ValueTask WaitAsync(string name, CancellationToken token)
        {
            return Volatile.Read(ref heldFlag) == 0
                ? ValueTask.CompletedTask
                : new ValueTask(ParkAsync(name, false, token));
        }

        public static ValueTask WaitWithinRunAsync(string name, CancellationToken token)
        {
            return Volatile.Read(ref heldFlag) == 0
                ? ValueTask.CompletedTask
                : new ValueTask(ParkAsync(name, true, token));
        }

        public static event Action<bool>? Changed;

        public static void Set(bool held)
        {
            lock (sync)
            {
                if (held == state.Held)
                {
                    return;
                }

                state.Held = held;

                if (held)
                {
                    state.Release = PlatformHoldState.NewRelease();
                    Volatile.Write(ref heldFlag, 1);
                }
                else
                {
                    state.LastReleasedTicks = DateTime.UtcNow.Ticks;
                    Volatile.Write(ref heldFlag, 0);
                    state.Release.TrySetResult();
                }
            }

            RaiseChanged(held);
        }

        private static void RaiseChanged(bool held)
        {
            var handlers = Changed;

            if (handlers == null)
            {
                return;
            }

            foreach (var handler in handlers.GetInvocationList().Cast<Action<bool>>())
            {
                try
                {
                    handler(held);
                }
                // ReSharper disable once EmptyGeneralCatchClause
                // codeql[cs/empty-catch-block]
                catch (Exception exception) when (exception is not OutOfMemoryException)
                {
                }
            }
        }

        internal static void Reset()
        {
            lock (sync)
            {
                state.Held = false;
                state.LastReleasedTicks = 0;
                Volatile.Write(ref heldFlag, 0);
                Volatile.Write(ref invocationsInFlight, 0);
                state.Release.TrySetResult();
            }
        }

        public static bool IsHeld()
        {
            return Volatile.Read(ref heldFlag) != 0;
        }

        public static DateTime? LastReleasedUtc()
        {
            lock (sync)
            {
                return state.LastReleasedUtc();
            }
        }

        public static int ParkedUnder(string name)
        {
            lock (sync)
            {
                return state.ParkedUnder(name);
            }
        }

        public static void EnterInvoke()
        {
            Interlocked.Increment(ref invocationsInFlight);
        }

        public static void ExitInvoke()
        {
            Interlocked.Decrement(ref invocationsInFlight);
        }

        public static PlatformHoldSnapshot Snapshot()
        {
            lock (sync)
            {
                return new PlatformHoldSnapshot(state.Held, state.ParkedCount, state.ParkedNames(),
                    Volatile.Read(ref invocationsInFlight), state.LastReleasedUtc(), state.ParkedInRun);
            }
        }

        private static async Task ParkAsync(string name, bool withinRun, CancellationToken token)
        {
            while (true)
            {
                Task released;

                lock (sync)
                {
                    if (!state.Held)
                    {
                        return;
                    }

                    state.Park(name, withinRun);
                    released = state.Release.Task;
                }

                try
                {
                    await released.WaitAsync(token).ConfigureAwait(false);
                }
                finally
                {
                    lock (sync)
                    {
                        state.Unpark(name, withinRun);
                    }
                }
            }
        }
    }
}