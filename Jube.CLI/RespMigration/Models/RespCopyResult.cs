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

namespace Jube.CLI.RespMigration.Models
{
    public sealed class RespCopyResult
    {
        private const int MaxListed = 1000;
        private readonly List<string> failures = [];
        private readonly Lock gate = new();
        private readonly List<string> unsupported = [];
        private long alreadyPresent;
        private long expired;
        private long failed;
        private long scanned;
        private long unsupportedCount;
        private long withTimeToLive;

        public RespTypeCounter Copied { get; } = new();

        public long Scanned => Interlocked.Read(ref scanned);

        public long Expired => Interlocked.Read(ref expired);

        public long AlreadyPresent => Interlocked.Read(ref alreadyPresent);

        public long Failed => Interlocked.Read(ref failed);

        public long UnsupportedCount => Interlocked.Read(ref unsupportedCount);

        public long WithTimeToLive => Interlocked.Read(ref withTimeToLive);

        public IReadOnlyList<string> Failures
        {
            get
            {
                lock (gate)
                {
                    return [.. failures];
                }
            }
        }

        public IReadOnlyList<string> Unsupported
        {
            get
            {
                lock (gate)
                {
                    return [.. unsupported];
                }
            }
        }

        public bool Succeeded => Failed == 0 && UnsupportedCount == 0;

        public void CountScanned()
        {
            Interlocked.Increment(ref scanned);
        }

        public void CountExpired()
        {
            Interlocked.Increment(ref expired);
        }

        public void CountAlreadyPresent()
        {
            Interlocked.Increment(ref alreadyPresent);
        }

        public void CountTimeToLive()
        {
            Interlocked.Increment(ref withTimeToLive);
        }

        public void AddUnsupported(string key, string type)
        {
            Interlocked.Increment(ref unsupportedCount);

            lock (gate)
            {
                if (unsupported.Count < MaxListed)
                {
                    unsupported.Add($"{key} (type {type})");
                }
            }
        }

        public void AddFailure(string key, string reason)
        {
            Interlocked.Increment(ref failed);

            lock (gate)
            {
                if (failures.Count < MaxListed)
                {
                    failures.Add($"{key}: {reason}");
                }
            }
        }
    }
}