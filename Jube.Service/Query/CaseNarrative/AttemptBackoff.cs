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

namespace Jube.Service.Query.CaseNarrative
{
    public sealed class AttemptBackoff(TimeSpan? period = null, int capacity = 10000, Func<DateTime>? clock = null)
    {
        private readonly ConcurrentDictionary<(int CaseId, string Hash), DateTime> entries = new();
        private readonly Func<DateTime> now = clock ?? (() => DateTime.UtcNow);
        private readonly TimeSpan window = period ?? TimeSpan.FromHours(24);

        public int Count => entries.Count;

        public bool IsBackedOff(int caseId, string? hash)
        {
            if (!entries.TryGetValue((caseId, hash ?? string.Empty), out var until))
            {
                return false;
            }

            if (until > now())
            {
                return true;
            }

            entries.TryRemove((caseId, hash ?? string.Empty), out _);

            return false;
        }

        public void RecordFailure(int caseId, string? hash)
        {
            if (entries.Count >= capacity)
            {
                Prune();
            }

            entries[(caseId, hash ?? string.Empty)] = now().Add(window);
        }

        public void Clear(int caseId, string? hash)
        {
            entries.TryRemove((caseId, hash ?? string.Empty), out _);
        }

        private void Prune()
        {
            var current = now();

            foreach (var entry in entries.Where(e => e.Value <= current).ToList())
            {
                entries.TryRemove(entry.Key, out _);
            }

            while (entries.Count >= capacity)
            {
                var oldest = entries.OrderBy(e => e.Value).Select(e => e.Key).Cast<(int, string)?>().FirstOrDefault();

                if (oldest is null || !entries.TryRemove(oldest.Value, out _))
                {
                    break;
                }
            }
        }
    }
}
