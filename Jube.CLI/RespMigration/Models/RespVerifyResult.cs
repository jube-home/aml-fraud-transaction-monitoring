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
    using System.Collections.Concurrent;

    public sealed class RespVerifyResult(int maxListed, StreamWriter? report)
    {
        private readonly ConcurrentDictionary<RespMismatchKind, long> byKind = new();
        private readonly List<RespMismatch> listed = [];
        private readonly Lock gate = new();
        private long expired;
        private long matched;

        public RespTypeCounter SourceTypes { get; } = new();

        public RespTypeCounter TargetTypes { get; } = new();

        public RespMultisetDigest SourceDigest { get; } = new();

        public RespMultisetDigest TargetDigest { get; } = new();

        public long Expired => Interlocked.Read(ref expired);

        public long Matched => Interlocked.Read(ref matched);

        public long MismatchTotal => byKind.Values.Sum();

        public bool Passed => MismatchTotal == 0;

        public IReadOnlyList<RespMismatch> Listed
        {
            get
            {
                lock (gate)
                {
                    return [.. listed];
                }
            }
        }

        public long Of(RespMismatchKind kind)
        {
            return byKind.GetValueOrDefault(kind);
        }

        public void CountExpired()
        {
            Interlocked.Increment(ref expired);
        }

        public void CountMatched()
        {
            Interlocked.Increment(ref matched);
        }

        public void Add(RespMismatchKind kind, string key, string detail)
        {
            byKind.AddOrUpdate(kind, 1, (_, current) => current + 1);

            var mismatch = new RespMismatch(kind, key, detail);

            lock (gate)
            {
                if (listed.Count < maxListed)
                {
                    listed.Add(mismatch);
                }

                report?.WriteLine($"{kind}\t{key}\t{detail}");
            }
        }
    }
}