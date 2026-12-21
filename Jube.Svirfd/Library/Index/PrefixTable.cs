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
            var b = new Builder(bits);
            foreach (var (net, len, value) in items)
            {
                b.Add(net, len, value);
            }

            return b.Build();
        }

        /// <summary>The value stored for exactly this prefix (not a longest match), if any.</summary>
        public bool TryGetExact(TAddr net, int len, out TValue value)
        {
            if (len >= 0 && len <= addressBits)
            {
                var i = Array.BinarySearch(networks[len], Mask(net, len, addressBits));
                if (i >= 0)
                {
                    value = valueArrays[len][i];
                    return true;
                }
            }

            value = default!;
            return false;
        }

        /// <summary>
        /// Collects rows straight into one growing pair of arrays per prefix length and sorts each once at the end, in place of a
        /// list of every row and a tree of every key. With a previous table and an equality test, a row the previous table holds
        /// unchanged is stored as that table's own object, so a reload next to the live index shares what did not change and the
        /// two together cost little more than one. A prefix given twice keeps the last value, as the tree did.
        /// </summary>
        public sealed class Builder
        {
            private readonly int bits;
            private readonly PrefixTable<TAddr, TValue>? previous;
            private readonly Func<TValue, TValue, bool>? same;
            private readonly TAddr[]?[] nets;
            private readonly TValue[]?[] values;
            private readonly int[] counts;
            private readonly bool[] unsorted;

            public int Reused { get; private set; }
            public int Added { get; private set; }

            public Builder(int bits, PrefixTable<TAddr, TValue>? previous = null,
                Func<TValue, TValue, bool>? same = null)
            {
                this.bits = bits;
                this.previous = same is null ? null : previous;
                this.same = same;
                nets = new TAddr[bits + 1][];
                values = new TValue[bits + 1][];
                counts = new int[bits + 1];
                unsorted = new bool[bits + 1];
            }

            public void Add(TAddr net, int len, TValue value)
            {
                if (len < 0 || len > bits)
                {
                    return;
                }

                var key = Mask(net, len, bits);
                if (previous is not null && previous.TryGetExact(key, len, out var old) && same!(old, value))
                {
                    value = old;
                    Reused++;
                }

                Added++;
                var n = counts[len];
                var k = nets[len];
                if (k is null || n == k.Length)
                {
                    // Sized from the previous table's length when there is one, so a reload does not grow by doubling and copy.
                    var capacity = k is null
                        ? Math.Max(16,
                            previous is null
                                ? 0
                                : previous.networks[len].Length + previous.networks[len].Length / 16 + 16)
                        : k.Length + k.Length / 2;
                    Array.Resize(ref nets[len], capacity);
                    Array.Resize(ref values[len], capacity);
                    k = nets[len];
                }

                if (n > 0 && key.CompareTo(k![n - 1]) < 0)
                {
                    unsorted[len] = true;
                }

                k![n] = key;
                values[len]![n] = value;
                counts[len] = n + 1;
            }

            /// <summary>Sorts, drops repeats and returns the table. Each length's working arrays are released as it is done.</summary>
            public PrefixTable<TAddr, TValue> Build()
            {
                var outNets = new TAddr[bits + 1][];
                var outValues = new TValue[bits + 1][];
                for (var l = 0; l <= bits; l++)
                {
                    var n = counts[l];
                    if (n == 0)
                    {
                        outNets[l] = [];
                        outValues[l] = [];
                        continue;
                    }

                    var k = nets[l]!;
                    var v = values[l]!;
                    if (unsorted[l])
                    {
                        // Equal keys keep their input order, so the last of a repeated prefix is the one that wins.
                        var order = new int[n];
                        for (var i = 0; i < n; i++)
                        {
                            order[i] = i;
                        }

                        Array.Sort(order, (a, b) =>
                        {
                            var c = k[a].CompareTo(k[b]);
                            return c != 0 ? c : a.CompareTo(b);
                        });
                        var sortedNets = new TAddr[n];
                        var sortedValues = new TValue[n];
                        for (var i = 0; i < n; i++)
                        {
                            sortedNets[i] = k[order[i]];
                            sortedValues[i] = v[order[i]];
                        }

                        k = sortedNets;
                        v = sortedValues;
                    }

                    // Repeats are adjacent now; keep the last of each run.
                    var w = 0;
                    for (var i = 0; i < n; i++)
                    {
                        if (i + 1 < n && k[i + 1] == k[i])
                        {
                            continue;
                        }

                        k[w] = k[i];
                        v[w] = v[i];
                        w++;
                    }

                    outNets[l] = w == k.Length ? k : [.. k.AsSpan(0, w)];
                    outValues[l] = w == v.Length ? v : [.. v.AsSpan(0, w)];
                    nets[l] = null;
                    values[l] = null;
                }

                return new PrefixTable<TAddr, TValue>(bits, outNets, outValues);
            }
        }

        /// <summary>Applies upserts (Value != null) and deletes (Value == null). Only the affected per-length arrays are rebuilt.</summary>
        public PrefixTable<TAddr, TValue> With(IEnumerable<(TAddr Net, int Len, TValue? Value)> changes)
        {
            var nets = (TAddr[][])networks.Clone();
            var values = (TValue[][])valueArrays.Clone();
            foreach (var g in changes.Where(c => c.Len >= 0 && c.Len <= addressBits).GroupBy(c => c.Len))
            {
                // The last change to a prefix wins; the masked keys, sorted, are merged into the old arrays in one pass.
                var latest = new Dictionary<TAddr, TValue?>();
                foreach (var (net, len, value) in g)
                {
                    latest[Mask(net, len, addressBits)] = value;
                }

                var keys = latest.Keys.ToArray();
                Array.Sort(keys);
                var oldNets = networks[g.Key];
                var oldValues = valueArrays[g.Key];
                var count = oldNets.Length;
                foreach (var key in keys)
                {
                    var found = Array.BinarySearch(oldNets, key) >= 0;
                    if (latest[key] is null)
                    {
                        count -= found ? 1 : 0;
                    }
                    else
                    {
                        count += found ? 0 : 1;
                    }
                }

                var newNets = new TAddr[count];
                var newValues = new TValue[count];
                int o = 0, c = 0;
                foreach (var key in keys)
                {
                    var from = o;
                    while (o < oldNets.Length && oldNets[o].CompareTo(key) < 0)
                    {
                        o++;
                    }

                    Array.Copy(oldNets, from, newNets, c, o - from);
                    Array.Copy(oldValues, from, newValues, c, o - from);
                    c += o - from;
                    var exists = o < oldNets.Length && oldNets[o] == key;
                    if (latest[key] is { } value)
                    {
                        newNets[c] = key;
                        newValues[c] = value;
                        c++;
                    }

                    if (exists)
                    {
                        o++;
                    }
                }

                Array.Copy(oldNets, o, newNets, c, oldNets.Length - o);
                Array.Copy(oldValues, o, newValues, c, oldNets.Length - o);
                nets[g.Key] = newNets;
                values[g.Key] = newValues;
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