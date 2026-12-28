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
using Jube.Cache.Orchestrator.Models;
using StackExchange.Redis;

namespace Jube.Cache.Orchestrator
{
    public static class RespFailureSignal
    {
        private static readonly ConcurrentDictionary<string, RespFailureSignalRecord> latest = new();
        private static readonly SemaphoreSlim signal = new(0, 1);

        public static void Raise(string endpoint, ConnectionType? connectionType, ConnectionFailureType? failureType,
            DateTime occurredDate)
        {
            latest[endpoint ?? string.Empty] =
                new RespFailureSignalRecord(endpoint, connectionType, failureType, occurredDate);

            try
            {
                if (signal.CurrentCount == 0)
                {
                    signal.Release();
                }
            }
            // codeql[cs/empty-catch-block]
            catch (SemaphoreFullException)
            {
            }
        }

        public static Task<bool> WaitAsync(TimeSpan timeout, CancellationToken token)
        {
            return signal.WaitAsync(timeout, token);
        }

        public static IReadOnlyList<RespFailureSignalRecord> TakeLatest()
        {
            var taken = new List<RespFailureSignalRecord>();

            foreach (var key in latest.Keys)
            {
                if (latest.TryRemove(key, out var record))
                {
                    taken.Add(record);
                }
            }

            return taken;
        }
    }
}