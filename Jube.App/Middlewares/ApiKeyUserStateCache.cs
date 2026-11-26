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

namespace Jube.App.Middlewares
{
    using System;
    using System.Collections.Concurrent;
    using System.Globalization;
    using System.Threading.Tasks;

    public sealed class ApiKeyUserStateCache(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        TimeProvider timeProvider = null)
    {
        public const int DefaultSeconds = 5;
        public const int MaximumSeconds = 60;
        private const int MaximumEntries = 10_000;

        private readonly ConcurrentDictionary<string, (bool Blocked, long ExpiresAt)> entries =
            new(StringComparer.Ordinal);

        private readonly TimeProvider time = timeProvider ?? TimeProvider.System;

        public int Seconds
        {
            get
            {
                return int.TryParse(dynamicEnvironment.AppSettings("ApiKeyUserStateCacheSeconds"),
                    NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds)
                    ? Math.Clamp(seconds, 0, MaximumSeconds)
                    : DefaultSeconds;
            }
        }

        public async Task<bool> IsBlockedAsync(string userName, Func<Task<bool>> read)
        {
            var seconds = Seconds;

            if (seconds == 0)
            {
                return await read().ConfigureAwait(false);
            }

            var now = time.GetTimestamp();

            if (entries.TryGetValue(userName, out var known) && known.ExpiresAt > now)
            {
                return known.Blocked;
            }

            var blocked = await read().ConfigureAwait(false);

            if (entries.Count >= MaximumEntries)
            {
                Evict(now);
            }

            entries[userName] = (blocked, now + seconds * time.TimestampFrequency);

            return blocked;
        }

        private void Evict(long now)
        {
            foreach (var entry in entries)
            {
                if (entry.Value.ExpiresAt <= now)
                {
                    entries.TryRemove(entry.Key, out _);
                }
            }

            if (entries.Count >= MaximumEntries)
            {
                entries.Clear();
            }
        }
    }
}
