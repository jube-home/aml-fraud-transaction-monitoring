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

using System.Collections.Concurrent;

namespace Jube.BackgroundJobs.PlatformHold
{
    public static class PlatformHoldShutdown
    {
        private static readonly ConcurrentDictionary<string, byte> reported = new(StringComparer.Ordinal);

        private static readonly Lock tokenLock = new();
        private static CancellationToken stopping = CancellationToken.None;

        public static CancellationToken Stopping
        {
            get
            {
                lock (tokenLock)
                {
                    return stopping;
                }
            }
        }

        public static void Bind(CancellationToken token)
        {
            lock (tokenLock)
            {
                stopping = token;
            }
        }

        public static bool SkipsStoreWork(string component, Action<string>? log = null)
        {
            if (!PlatformHoldGate.IsHeld())
            {
                return false;
            }

            if (!reported.TryAdd(component, 0))
            {
                return true;
            }

            try
            {
                log?.Invoke(
                    $"{component}: the drain on stop was skipped because the platform is held and the store may be away. What is in memory is lost.");
            }
            // ReSharper disable once EmptyGeneralCatchClause
            // codeql[cs/empty-catch-block]
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
            }

            return true;
        }

        internal static void Reset()
        {
            reported.Clear();
            Bind(CancellationToken.None);
        }
    }
}