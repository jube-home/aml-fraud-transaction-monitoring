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
using System.IO;
using System.Linq;
using System.Numerics;

namespace Svirfd.Index
{
    /// <summary>
    /// Longest-prefix-match table built from sorted arrays, one per prefix length, searched with binary search from the
    /// longest length down. Immutable: deltas produce a new table that shares the untouched per-length arrays.
    /// TAddr is uint for IPv4 and UInt128 for IPv6.
    /// </summary>
    public sealed class PrefixTable<TAddr, TValue> where TAddr : struct, IBinaryInteger<TAddr>, IUnsignedNumber<TAddr>
    {
        private readonly int addressBits;
        private readonly TAddr[][] networks;
        private readonly TValue[][] valueArrays;

        public int Count { get; }

        private PrefixTable(int bits, TAddr[][] nets, TValue[][] values)
        {
            addressBits = bits;
            networks = nets;
            valueArrays = values;
            Count = nets.Sum(a => a.Length);
        }

        public static PrefixTable<TAddr, TValue> Empty(int bits)
        {
            return new PrefixTable<TAddr, TValue>(bits,
                [.. Enumerable.Range(0, bits + 1).Select(_ => Array.Empty<TAddr>())],
                [.. Enumerable.Range(0, bits + 1).Select(_ => Array.Empty<TValue>())]);
        }

        public static PrefixTable<TAddr, TValue> Build(int bits, IEnumerable<(TAddr Net, int Len, TValue Value)> items)
        {
            var buckets = new SortedDictionary<TAddr, TValue>?[bits + 1];
            foreach (var (net, len, value) in items)
            {
                if (len < 0 || len > bits)
                {
                    continue;
                }

                (buckets[len] ??= new SortedDictionary<TAddr, TValue>())[Mask(net, len, bits)] = value;
            }

            var nets = new TAddr[bits + 1][];
            var values = new TValue[bits + 1][];
            for (var l = 0; l <= bits; l++)
            {
                nets[l] = buckets[l]?.Keys.ToArray() ?? [];
                values[l] = buckets[l]?.Values.ToArray() ?? [];
            }

            return new PrefixTable<TAddr, TValue>(bits, nets, values);
        }

        /// <summary>Applies upserts (Value != null) and deletes (Value == null). Only the affected per-length arrays are rebuilt.</summary>
        public PrefixTable<TAddr, TValue> With(IEnumerable<(TAddr Net, int Len, TValue? Value)> changes)
        {
            var byLen = changes.Where(c => c.Len >= 0 && c.Len <= addressBits).GroupBy(c => c.Len);
            var nets = (TAddr[][])networks.Clone();
            var values = (TValue[][])valueArrays.Clone();
            foreach (var g in byLen)
            {
                var map = new SortedDictionary<TAddr, TValue>();
                for (var i = 0; i < networks[g.Key].Length; i++)
                {
                    map[networks[g.Key][i]] = valueArrays[g.Key][i];
                }

                foreach (var (net, len, value) in g)
                {
                    var key = Mask(net, len, addressBits);
                    if (value is null)
                    {
                        map.Remove(key);
                    }
                    else
                    {
                        map[key] = value;
                    }
                }

                nets[g.Key] = [.. map.Keys];
                values[g.Key] = [.. map.Values];
            }

            return new PrefixTable<TAddr, TValue>(addressBits, nets, values);
        }

        /// <summary>Rebuilds a table from the arrays Entries() produced, in that order (grouped by length, sorted within a length). No re-sorting.</summary>
        public static PrefixTable<TAddr, TValue> FromEntries(int bits, TAddr[] nets, byte[] lens, TValue[] values)
        {
            var counts = new int[bits + 1];
            foreach (var l in lens)
            {
                if (l > bits)
                {
                    throw new InvalidDataException(
                        $"Prefix length {l} in a {bits}-bit table: the file is corrupt or from a format this build does not read.");
                }

                counts[l]++;
            }

            var netArrays = new TAddr[bits + 1][];
            var valueArrays = new TValue[bits + 1][];
            var fill = new int[bits + 1];
            for (var l = 0; l <= bits; l++)
            {
                netArrays[l] = counts[l] == 0 ? [] : new TAddr[counts[l]];
                valueArrays[l] = counts[l] == 0 ? [] : new TValue[counts[l]];
            }

            for (var i = 0; i < nets.Length; i++)
            {
                var l = lens[i];
                netArrays[l][fill[l]] = nets[i];
                valueArrays[l][fill[l]] = values[i];
                fill[l]++;
            }

            return new PrefixTable<TAddr, TValue>(bits, netArrays, valueArrays);
        }

        /// <summary>Every entry, shortest prefixes first. Used by the CSV export and the feed.</summary>
        public IEnumerable<(TAddr Net, int Len, TValue Value)> Entries()
        {
            for (var l = 0; l <= addressBits; l++)
            {
                for (var i = 0; i < networks[l].Length; i++)
                {
                    yield return (networks[l][i], l, valueArrays[l][i]);
                }
            }
        }

        /// <summary>Longest match.</summary>
        public bool TryLookup(TAddr addr, out TValue value, out int length)
        {
            for (var l = addressBits; l >= 0; l--)
            {
                var arr = networks[l];
                if (arr.Length == 0)
                {
                    continue;
                }

                var i = Array.BinarySearch(arr, Mask(addr, l, addressBits));
                if (i < 0)
                {
                    continue;
                }

                value = valueArrays[l][i];
                length = l;
                return true;
            }

            value = default!;
            length = -1;
            return false;
        }

        /// <summary>Every covering prefix, longest first.</summary>
        public IEnumerable<(TValue Value, int Length)> Covering(TAddr addr)
        {
            for (var l = addressBits; l >= 0; l--)
            {
                var arr = networks[l];
                if (arr.Length == 0)
                {
                    continue;
                }

                var i = Array.BinarySearch(arr, Mask(addr, l, addressBits));
                if (i >= 0)
                {
                    yield return (valueArrays[l][i], l);
                }
            }
        }

        private static TAddr Mask(TAddr addr, int len, int bits)
        {
            if (len <= 0)
            {
                return TAddr.Zero;
            }

            if (len >= bits)
            {
                return addr;
            }

            return addr & (TAddr.AllBitsSet << (bits - len));
        }
    }
}