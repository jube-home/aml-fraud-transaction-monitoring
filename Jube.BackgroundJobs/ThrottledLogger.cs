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
    using log4net;

    public static class ThrottledLogger
    {
        private static readonly ConcurrentDictionary<string, (DateTime LastWritten, long Suppressed)> state = new();

        public static bool Warn(ILog log, string key, TimeSpan interval, string message)
        {
            return Warn(log, key, interval, message, DateTime.UtcNow);
        }

        internal static bool Warn(ILog log, string key, TimeSpan interval, string message, DateTime now)
        {
            var write = false;
            long suppressed = 0;

            state.AddOrUpdate(key, _ =>
            {
                write = true;

                return (now, 0);
            }, (_, previous) =>
            {
                if (now - previous.LastWritten < interval)
                {
                    return (previous.LastWritten, previous.Suppressed + 1);
                }

                write = true;
                suppressed = previous.Suppressed;

                return (now, 0);
            });

            if (!write || !log.IsWarnEnabled)
            {
                return write;
            }

            log.Warn(suppressed > 0
                ? $"{message} ({suppressed} similar line(s) suppressed in the last {interval.TotalSeconds:0} s.)"
                : message);

            return true;
        }

        internal static void Reset(string key)
        {
            state.TryRemove(key, out _);
        }
    }
}
