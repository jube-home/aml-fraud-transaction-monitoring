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

using System;
using System.Collections.Generic;
using System.Linq;

namespace Svirfd.AddressType
{
    /// <summary>
    /// For each origin AS number, how many of its PTR blocks read as each class. Immutable and compact (sorted keys and four ints
    /// each), only for operators with at least one counted block, and it holds nothing of the snapshot it was counted from.
    /// </summary>
    public sealed class OperatorMix
    {
        public static readonly OperatorMix Empty = new([], []);

        private readonly long[] asns;
        private readonly int[] counts;

        private OperatorMix(long[] asns, int[] counts)
        {
            this.asns = asns;
            this.counts = counts;
        }

        public int Operators => asns.Length;

        /// <summary>Counted blocks over all operators.</summary>
        public long Blocks => counts.Sum(c => (long)c);

        /// <summary>Bytes the arrays hold.</summary>
        public long Bytes => asns.Length * 8L + counts.Length * 4L;

        public OperatorCounts Of(long asn)
        {
            var i = Array.BinarySearch(asns, asn);
            return i < 0
                ? default
                : new OperatorCounts(counts[i * 4], counts[i * 4 + 1], counts[i * 4 + 2], counts[i * 4 + 3]);
        }

        /// <summary>Counts blocks, then freezes them in key order, so the same blocks always give the same mix.</summary>
        public sealed class Builder
        {
            private readonly Dictionary<long, int[]> byAsn = new();

            public void Add(long asn, AddressClass c)
            {
                if (!byAsn.TryGetValue(asn, out var row))
                {
                    row = new int[AddressClasses.Count];
                    byAsn[asn] = row;
                }

                row[(int)c]++;
            }

            public OperatorMix Build()
            {
                var keys = byAsn.Keys.Order().ToArray();
                var flat = new int[keys.Length * 4];
                for (var i = 0; i < keys.Length; i++)
                {
                    byAsn[keys[i]].CopyTo(flat, i * 4);
                }

                return new OperatorMix(keys, flat);
            }
        }
    }
}