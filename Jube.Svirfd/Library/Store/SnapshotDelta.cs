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
using Svirfd.Index;

namespace Svirfd.Store
{
    /// <summary>
    /// One batch of changes to the in-memory index, from change-log sequence FromSeq (the snapshot it applies to) to ToSeq.
    /// Upserts carry a value, deletes carry null. Tables that the pipeline rebuilds whole (ROAs, observed prefixes) travel as
    /// full replacements. The loader builds one from Postgres; a replica receives the same thing over the feed.
    /// </summary>
    public sealed class SnapshotDelta
    {
        public long FromSeq { get; init; }
        public long ToSeq { get; init; }
        public List<(uint Net, int Len, RouteInfo? Value)> Routes4 { get; } = [];
        public List<(UInt128 Net, int Len, RouteInfo? Value)> Routes6 { get; } = [];
        public List<(uint Net, int Len, DelegationInfo? Value)> Delegations4 { get; } = [];
        public List<(UInt128 Net, int Len, DelegationInfo? Value)> Delegations6 { get; } = [];
        public List<(uint Net, int Len, PtrInfo? Value)> Ptr4 { get; } = [];
        public List<(UInt128 Net, int Len, PtrInfo? Value)> Ptr6 { get; } = [];
        public List<(uint Net, int Len, ListEntry[]? Value)> Lists4 { get; } = [];
        public List<(UInt128 Net, int Len, ListEntry[]? Value)> Lists6 { get; } = [];
        public List<(uint Net, int Len, MeasuredInfo? Value)> Measured4 { get; } = [];
        public List<(uint Net, int Len, DensityInfo? Value)> Density4 { get; } = [];
        public Dictionary<long, AsnInfo?> AsnNames { get; } = new();
        public PrefixTable<uint, RoaInfo[]>? Roas4 { get; set; }
        public PrefixTable<UInt128, RoaInfo[]>? Roas6 { get; set; }
        public PrefixTable<uint, ObservedInfo>? Observed4 { get; set; }
        public PrefixTable<UInt128, ObservedInfo>? Observed6 { get; set; }
        public Dictionary<long, ObservedAsnInfo>? ObservedAsns { get; set; }

        /// <summary>The ping vantages, replaced whole whenever a density row changes (there are only ever a handful).</summary>
        public Dictionary<string, VantageInfo>? Vantages { get; set; }

        /// <summary>The newest routing snapshot and registry file behind the data, when either moved inside this delta.</summary>
        public DateTime? RoutingAsOf { get; set; }

        public DateTime? RegistryAsOf { get; set; }

        public int Count => Routes4.Count + Routes6.Count + Delegations4.Count + Delegations6.Count + Ptr4.Count +
                            Ptr6.Count +
                            Lists4.Count + Lists6.Count + Measured4.Count + Density4.Count + AsnNames.Count;

        /// <summary>No keyed change and no table replaced: applying it would change nothing.</summary>
        public bool IsEmpty => Count == 0 && Roas4 is null && Roas6 is null && Observed4 is null && Observed6 is null &&
                               ObservedAsns is null && Vantages is null &&
                               RoutingAsOf is null && RegistryAsOf is null;

        /// <summary>
        /// Several contiguous deltas folded into one, the later change to a key winning and the latest full-table replacement
        /// standing. The result applies to the first delta's FromSeq and yields the last one's ToSeq, exactly as applying them
        /// in turn would.
        /// </summary>
        public static SnapshotDelta Merge(IReadOnlyList<SnapshotDelta> deltas)
        {
            if (deltas.Count == 0)
            {
                throw new ArgumentException("Nothing to merge.", nameof(deltas));
            }

            var m = new SnapshotDelta { FromSeq = deltas[0].FromSeq, ToSeq = deltas[^1].ToSeq };
            var r4 = new Dictionary<(uint, int), RouteInfo?>();
            var r6 = new Dictionary<(UInt128, int), RouteInfo?>();
            var d4 = new Dictionary<(uint, int), DelegationInfo?>();
            var d6 = new Dictionary<(UInt128, int), DelegationInfo?>();
            var p4 = new Dictionary<(uint, int), PtrInfo?>();
            var p6 = new Dictionary<(UInt128, int), PtrInfo?>();
            var l4 = new Dictionary<(uint, int), ListEntry[]?>();
            var l6 = new Dictionary<(UInt128, int), ListEntry[]?>();
            var m4 = new Dictionary<(uint, int), MeasuredInfo?>();
            var n4 = new Dictionary<(uint, int), DensityInfo?>();
            foreach (var d in deltas)
            {
                foreach (var (n, l, v) in d.Routes4)
                {
                    r4[(n, l)] = v;
                }

                foreach (var (n, l, v) in d.Routes6)
                {
                    r6[(n, l)] = v;
                }

                foreach (var (n, l, v) in d.Delegations4)
                {
                    d4[(n, l)] = v;
                }

                foreach (var (n, l, v) in d.Delegations6)
                {
                    d6[(n, l)] = v;
                }

                foreach (var (n, l, v) in d.Ptr4)
                {
                    p4[(n, l)] = v;
                }

                foreach (var (n, l, v) in d.Ptr6)
                {
                    p6[(n, l)] = v;
                }

                foreach (var (n, l, v) in d.Lists4)
                {
                    l4[(n, l)] = v;
                }

                foreach (var (n, l, v) in d.Lists6)
                {
                    l6[(n, l)] = v;
                }

                foreach (var (n, l, v) in d.Measured4)
                {
                    m4[(n, l)] = v;
                }

                foreach (var (n, l, v) in d.Density4)
                {
                    n4[(n, l)] = v;
                }

                foreach (var (a, v) in d.AsnNames)
                {
                    m.AsnNames[a] = v;
                }

                m.Roas4 = d.Roas4 ?? m.Roas4;
                m.Roas6 = d.Roas6 ?? m.Roas6;
                m.Observed4 = d.Observed4 ?? m.Observed4;
                m.Observed6 = d.Observed6 ?? m.Observed6;
                m.ObservedAsns = d.ObservedAsns ?? m.ObservedAsns;
                m.Vantages = d.Vantages ?? m.Vantages;
                m.RoutingAsOf = d.RoutingAsOf ?? m.RoutingAsOf;
                m.RegistryAsOf = d.RegistryAsOf ?? m.RegistryAsOf;
            }

            m.Routes4.AddRange(r4.Select(x => (x.Key.Item1, x.Key.Item2, x.Value)));
            m.Routes6.AddRange(r6.Select(x => (x.Key.Item1, x.Key.Item2, x.Value)));
            m.Delegations4.AddRange(d4.Select(x => (x.Key.Item1, x.Key.Item2, x.Value)));
            m.Delegations6.AddRange(d6.Select(x => (x.Key.Item1, x.Key.Item2, x.Value)));
            m.Ptr4.AddRange(p4.Select(x => (x.Key.Item1, x.Key.Item2, x.Value)));
            m.Ptr6.AddRange(p6.Select(x => (x.Key.Item1, x.Key.Item2, x.Value)));
            m.Lists4.AddRange(l4.Select(x => (x.Key.Item1, x.Key.Item2, x.Value)));
            m.Lists6.AddRange(l6.Select(x => (x.Key.Item1, x.Key.Item2, x.Value)));
            m.Measured4.AddRange(m4.Select(x => (x.Key.Item1, x.Key.Item2, x.Value)));
            m.Density4.AddRange(n4.Select(x => (x.Key.Item1, x.Key.Item2, x.Value)));
            return m;
        }

        /// <summary>The next snapshot: untouched tables are shared, changed ones are copied per prefix length.</summary>
        public Snapshot Apply(Snapshot current)
        {
            var asn = AsnNames.Count > 0 ? MergedAsnNames() : current.AsnNames;

            return new Snapshot
            {
                AddressType =
                    current.AddressType, // counted per full snapshot; IndexStore.Set rebuilds it when it is a day old
                Routes4 = Routes4.Count > 0 ? current.Routes4.With(Routes4) : current.Routes4,
                Routes6 = Routes6.Count > 0 ? current.Routes6.With(Routes6) : current.Routes6,
                Delegations4 = Delegations4.Count > 0 ? current.Delegations4.With(Delegations4) : current.Delegations4,
                Delegations6 = Delegations6.Count > 0 ? current.Delegations6.With(Delegations6) : current.Delegations6,
                Ptr4 = Ptr4.Count > 0 ? current.Ptr4.With(Ptr4) : current.Ptr4,
                Ptr6 = Ptr6.Count > 0 ? current.Ptr6.With(Ptr6) : current.Ptr6,
                Lists4 = Lists4.Count > 0 ? current.Lists4.With(Lists4) : current.Lists4,
                Lists6 = Lists6.Count > 0 ? current.Lists6.With(Lists6) : current.Lists6,
                Measured4 = Measured4.Count > 0 ? current.Measured4.With(Measured4) : current.Measured4,
                Density4 = Density4.Count > 0 ? current.Density4.With(Density4) : current.Density4,
                AsnNames = asn,
                Roas4 = Roas4 ?? current.Roas4,
                Roas6 = Roas6 ?? current.Roas6,
                Observed4 = Observed4 ?? current.Observed4,
                Observed6 = Observed6 ?? current.Observed6,
                ObservedAsns = ObservedAsns ?? current.ObservedAsns,
                Vantages = Vantages ?? current.Vantages,
                CountryPrior = current.CountryPrior,
                CityCoords = current.CityCoords,
                ListProvidersCarried = Lists4.Count == 0 && Lists6.Count == 0 ? current.ListProviders : null,
                LoadedAt = current.LoadedAt,
                LastSeq = ToSeq,
                RoutingAsOf = RoutingAsOf ?? current.RoutingAsOf,
                RegistryAsOf = RegistryAsOf ?? current.RegistryAsOf
            };

            Dictionary<long, AsnInfo> MergedAsnNames()
            {
                var merged = new Dictionary<long, AsnInfo>(current.AsnNames);
                foreach (var (a, info) in AsnNames)
                {
                    if (info is null)
                    {
                        merged.Remove(a);
                    }
                    else
                    {
                        merged[a] = info;
                    }
                }

                return merged;
            }
        }
    }
}