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
using MessagePack;
using MessagePack.Resolvers;
using Svirfd.Index;
using Svirfd.Store;

namespace Svirfd.Feed
{
    /// <summary>A prefix table flattened for the wire: parallel arrays in Entries() order. IPv6 networks travel as two 64-bit halves.</summary>
    public sealed class Table4<T>
    {
        public uint[] Nets { get; set; } = [];
        public byte[] Lens { get; set; } = [];
        public T[] Values { get; set; } = [];
    }

    public sealed class Table6<T>
    {
        public ulong[] Hi { get; set; } = [];
        public ulong[] Lo { get; set; } = [];
        public byte[] Lens { get; set; } = [];
        public T[] Values { get; set; } = [];
    }

    /// <summary>The whole index as the feed carries it. Version is bumped when the shape changes; a replica refuses a newer one.</summary>
    public sealed class SnapshotDto
    {
        public int Version { get; set; } = FeedCodec.Version;

        /// <summary>The oldest reader that reads this file correctly: a format that only adds tables (3, 4) leaves it where it was, so an older client keeps working; a format that changes a table's shape raises it.</summary>
        public int MinReaderVersion { get; set; } = FeedCodec.MinReaderVersion;

        /// <summary>The attribution every consumer must carry, and where the data licence is. Travels with the data, not beside it.</summary>
        public string Attribution { get; set; } = "";

        public string LicenceUrl { get; set; } = "";
        public long LastSeq { get; set; }
        public DateTime LoadedAt { get; set; }
        public DateTime? RoutingAsOf { get; set; }
        public DateTime? RegistryAsOf { get; set; }
        public Table4<RouteInfo> Routes4 { get; set; } = new();
        public Table6<RouteInfo> Routes6 { get; set; } = new();
        public Table4<DelegationInfo> Delegations4 { get; set; } = new();
        public Table6<DelegationInfo> Delegations6 { get; set; } = new();
        public Table4<PtrInfo> Ptr4 { get; set; } = new();
        public Table6<PtrInfo> Ptr6 { get; set; } = new();
        public Table4<ListEntry[]> Lists4 { get; set; } = new();
        public Table6<ListEntry[]> Lists6 { get; set; } = new();
        public Table4<RoaInfo[]> Roas4 { get; set; } = new();
        public Table6<RoaInfo[]> Roas6 { get; set; } = new();
        public Table4<MeasuredInfo> Measured4 { get; set; } = new();
        public Table4<DensityInfo> Density4 { get; set; } = new();
        public Table4<ObservedInfo> Observed4 { get; set; } = new();
        public Table6<ObservedInfo> Observed6 { get; set; } = new();
        public Dictionary<long, AsnInfo> AsnNames { get; set; } = new();
        public Dictionary<long, ObservedAsnInfo> ObservedAsns { get; set; } = new();
        public Dictionary<string, CityInfo> CountryPrior { get; set; } = new();
        public Dictionary<string, VantageInfo> Vantages { get; set; } = new();

        /// <summary>Coordinates of the cities the geofeeds name (format 4), for the time zone of a city a feed places. Absent in older feeds.</summary>
        public Dictionary<string, double[]>? CityCoords { get; set; } = new();
    }

    /// <summary>One change batch as the feed carries it. A null value is a delete; a non-null full table replaces the whole table.</summary>
    public sealed class DeltaDto
    {
        public int Version { get; set; } = FeedCodec.Version;

        /// <summary>The oldest reader that reads this file correctly: a format that only adds tables (3, 4) leaves it where it was, so an older client keeps working; a format that changes a table's shape raises it.</summary>
        public int MinReaderVersion { get; set; } = FeedCodec.MinReaderVersion;

        public long FromSeq { get; set; }
        public long ToSeq { get; set; }

        /// <summary>Set when a full RIB or registry file landed inside this delta, so a follower's as-of dates move with the data.</summary>
        public DateTime? RoutingAsOf { get; set; }

        public DateTime? RegistryAsOf { get; set; }

        public Table4<RouteInfo?> Routes4 { get; set; } = new();
        public Table6<RouteInfo?> Routes6 { get; set; } = new();
        public Table4<DelegationInfo?> Delegations4 { get; set; } = new();
        public Table6<DelegationInfo?> Delegations6 { get; set; } = new();
        public Table4<PtrInfo?> Ptr4 { get; set; } = new();
        public Table6<PtrInfo?> Ptr6 { get; set; } = new();
        public Table4<ListEntry[]?> Lists4 { get; set; } = new();
        public Table6<ListEntry[]?> Lists6 { get; set; } = new();
        public Table4<MeasuredInfo?> Measured4 { get; set; } = new();
        public Table4<DensityInfo?> Density4 { get; set; } = new();
        public Dictionary<long, AsnInfo?> AsnNames { get; set; } = new();
        public Table4<RoaInfo[]>? Roas4 { get; set; }
        public Table6<RoaInfo[]>? Roas6 { get; set; }
        public Table4<ObservedInfo>? Observed4 { get; set; }
        public Table6<ObservedInfo>? Observed6 { get; set; }
        public Dictionary<long, ObservedAsnInfo>? ObservedAsns { get; set; }
        public Dictionary<string, VantageInfo>? Vantages { get; set; }
    }

    /// <summary>MessagePack with LZ4 block compression, contractless so the index's own records go on the wire unchanged.</summary>
    public static class FeedCodec
    {
        public const int
            Version = 4; // 2: PascalCase keys in the hub, country and probe records; 3: the Density4 table (ping density per block); 4: CityCoords (cities the geofeeds name)

        /// <summary>What a file written by this build says its oldest correct reader is: 2, since 3 and 4 only added tables the contractless reader skips when it does not know them.</summary>
        public const int MinReaderVersion = 2;

        public const string ContentType = "application/x-msgpack";

        public static readonly MessagePackSerializerOptions Options = MessagePackSerializerOptions.Standard
            .WithResolver(ContractlessStandardResolver.Instance)
            .WithCompression(MessagePackCompression.Lz4BlockArray);

        public static SnapshotDto ToDto(Snapshot s)
        {
            return new SnapshotDto
            {
                LastSeq = s.LastSeq, LoadedAt = s.LoadedAt, RoutingAsOf = s.RoutingAsOf, RegistryAsOf = s.RegistryAsOf,
                Routes4 = Flatten(s.Routes4), Routes6 = Flatten(s.Routes6),
                Delegations4 = Flatten(s.Delegations4), Delegations6 = Flatten(s.Delegations6),
                Ptr4 = Flatten(s.Ptr4), Ptr6 = Flatten(s.Ptr6),
                Lists4 = Flatten(s.Lists4), Lists6 = Flatten(s.Lists6),
                Roas4 = Flatten(s.Roas4), Roas6 = Flatten(s.Roas6),
                Measured4 = Flatten(s.Measured4), Density4 = Flatten(s.Density4), Observed4 = Flatten(s.Observed4),
                Observed6 = Flatten(s.Observed6),
                AsnNames = s.AsnNames, ObservedAsns = s.ObservedAsns, CountryPrior = s.CountryPrior,
                Vantages = s.Vantages,
                CityCoords = s.CityCoords.ToDictionary(kv => kv.Key, kv => new[] { kv.Value.Lat, kv.Value.Lon },
                    StringComparer.Ordinal)
            };
        }

        public static Snapshot FromDto(SnapshotDto d)
        {
            CheckVersion(d.Version, d.MinReaderVersion);
            return FromCheckedDto(d);
        }

        private static Snapshot FromCheckedDto(SnapshotDto d)
        {
            return new Snapshot
            {
                Routes4 = Table(d.Routes4), Routes6 = Table(d.Routes6),
                Delegations4 = Table(d.Delegations4), Delegations6 = Table(d.Delegations6),
                Ptr4 = Table(d.Ptr4), Ptr6 = Table(d.Ptr6),
                Lists4 = Table(d.Lists4), Lists6 = Table(d.Lists6),
                Roas4 = Table(d.Roas4), Roas6 = Table(d.Roas6),
                Measured4 = Table(d.Measured4), Density4 = Table(d.Density4), Observed4 = Table(d.Observed4),
                Observed6 = Table(d.Observed6),
                AsnNames = d.AsnNames, ObservedAsns = d.ObservedAsns, CountryPrior = d.CountryPrior,
                Vantages = d.Vantages,
                CityCoords = (d.CityCoords ?? new Dictionary<string, double[]>()).Where(kv => kv.Value is { Length: 2 })
                    .ToDictionary(kv => kv.Key, kv => (kv.Value[0], kv.Value[1]), StringComparer.Ordinal),
                LoadedAt = d.LoadedAt, LastSeq = d.LastSeq, RoutingAsOf = d.RoutingAsOf, RegistryAsOf = d.RegistryAsOf
            };
        }

        public static DeltaDto ToDto(SnapshotDelta x)
        {
            var d = new DeltaDto
            {
                FromSeq = x.FromSeq, ToSeq = x.ToSeq, RoutingAsOf = x.RoutingAsOf, RegistryAsOf = x.RegistryAsOf,
                Routes4 = Changes(x.Routes4), Routes6 = Changes(x.Routes6),
                Delegations4 = Changes(x.Delegations4), Delegations6 = Changes(x.Delegations6),
                Ptr4 = Changes(x.Ptr4), Ptr6 = Changes(x.Ptr6),
                Lists4 = Changes(x.Lists4), Lists6 = Changes(x.Lists6),
                Measured4 = Changes(x.Measured4), Density4 = Changes(x.Density4), AsnNames = x.AsnNames,
                Vantages = x.Vantages
            };
            if (x.Roas4 is not null && x.Roas6 is not null)
            {
                d.Roas4 = Flatten(x.Roas4);
                d.Roas6 = Flatten(x.Roas6);
            }

            if (x.Observed4 is null || x.Observed6 is null || x.ObservedAsns is null)
            {
                return d;
            }

            d.Observed4 = Flatten(x.Observed4);
            d.Observed6 = Flatten(x.Observed6);
            d.ObservedAsns = x.ObservedAsns;

            return d;
        }

        /// <summary>A file written by a newer format is refused here, so no consumer applies a delta it cannot read correctly.</summary>
        /// <summary>The oldest format still read: 1 wrote the hub, country and probe records with other key casing, which the contractless reader would decode as empty.</summary>
        public const int MinVersion = 2;

        public static void CheckVersion(int version, int minReaderVersion = MinVersion)
        {
            // A newer format is refused only when the writer says this reader cannot read it correctly (until 2026-11-08 any newer number
            // was refused, so every additive table forced a fleet-wide client upgrade).
            if (minReaderVersion > Version)
            {
                throw new InvalidOperationException(
                    $"Feed format {version} needs a reader of version {minReaderVersion} or later; this build reads {Version}. Upgrade.");
            }

            if (version < MinVersion)
            {
                throw new InvalidOperationException(
                    $"Feed format {version} is older than this build reads ({MinVersion} or later); fetch a fresh snapshot.");
            }
        }

        public static SnapshotDelta FromDto(DeltaDto d)
        {
            CheckVersion(d.Version, d.MinReaderVersion);
            var x = new SnapshotDelta
                { FromSeq = d.FromSeq, ToSeq = d.ToSeq, RoutingAsOf = d.RoutingAsOf, RegistryAsOf = d.RegistryAsOf };
            Unflatten(d.Routes4, x.Routes4);
            Unflatten(d.Routes6, x.Routes6);
            Unflatten(d.Delegations4, x.Delegations4);
            Unflatten(d.Delegations6, x.Delegations6);
            Unflatten(d.Ptr4, x.Ptr4);
            Unflatten(d.Ptr6, x.Ptr6);
            Unflatten(d.Lists4, x.Lists4);
            Unflatten(d.Lists6, x.Lists6);
            Unflatten(d.Measured4, x.Measured4);
            Unflatten(d.Density4, x.Density4);
            x.Vantages = d.Vantages;
            foreach (var (k, v) in d.AsnNames)
            {
                x.AsnNames[k] = v;
            }

            if (d.Roas4 is not null && d.Roas6 is not null)
            {
                x.Roas4 = Table(d.Roas4);
                x.Roas6 = Table(d.Roas6);
            }

            if (d.Observed4 is null || d.Observed6 is null)
            {
                return x;
            }

            x.Observed4 = Table(d.Observed4);
            x.Observed6 = Table(d.Observed6);
            x.ObservedAsns = d.ObservedAsns;

            return x;
        }

        private static Table4<T> Flatten<T>(PrefixTable<uint, T> t)
        {
            var nets = new uint[t.Count];
            var lens = new byte[t.Count];
            var values = new T[t.Count];
            var i = 0;
            foreach (var (net, len, value) in t.Entries())
            {
                nets[i] = net;
                lens[i] = (byte)len;
                values[i] = value;
                i++;
            }

            return new Table4<T> { Nets = nets, Lens = lens, Values = values };
        }

        private static Table6<T> Flatten<T>(PrefixTable<UInt128, T> t)
        {
            var hi = new ulong[t.Count];
            var lo = new ulong[t.Count];
            var lens = new byte[t.Count];
            var values = new T[t.Count];
            var i = 0;
            foreach (var (net, len, value) in t.Entries())
            {
                hi[i] = (ulong)(net >> 64);
                lo[i] = (ulong)net;
                lens[i] = (byte)len;
                values[i] = value;
                i++;
            }

            return new Table6<T> { Hi = hi, Lo = lo, Lens = lens, Values = values };
        }

        private static PrefixTable<uint, T> Table<T>(Table4<T> t)
        {
            return PrefixTable<uint, T>.FromEntries(32, t.Nets, t.Lens, t.Values);
        }

        private static PrefixTable<UInt128, T> Table<T>(Table6<T> t)
        {
            var nets = new UInt128[t.Hi.Length];
            for (var i = 0; i < nets.Length; i++)
            {
                nets[i] = new UInt128(t.Hi[i], t.Lo[i]);
            }

            return PrefixTable<UInt128, T>.FromEntries(128, nets, t.Lens, t.Values);
        }

        private static Table4<T?> Changes<T>(List<(uint Net, int Len, T? Value)> c)
        {
            var d = new Table4<T?> { Nets = new uint[c.Count], Lens = new byte[c.Count], Values = new T?[c.Count] };
            for (var i = 0; i < c.Count; i++)
            {
                d.Nets[i] = c[i].Net;
                d.Lens[i] = (byte)c[i].Len;
                d.Values[i] = c[i].Value;
            }

            return d;
        }

        private static Table6<T?> Changes<T>(List<(UInt128 Net, int Len, T? Value)> c)
        {
            var d = new Table6<T?>
            {
                Hi = new ulong[c.Count], Lo = new ulong[c.Count], Lens = new byte[c.Count], Values = new T?[c.Count]
            };
            for (var i = 0; i < c.Count; i++)
            {
                d.Hi[i] = (ulong)(c[i].Net >> 64);
                d.Lo[i] = (ulong)c[i].Net;
                d.Lens[i] = (byte)c[i].Len;
                d.Values[i] = c[i].Value;
            }

            return d;
        }

        private static void Unflatten<T>(Table4<T?> d, List<(uint Net, int Len, T? Value)> into)
        {
            into.AddRange(d.Nets.Select((net, i) => (net, (int)d.Lens[i], d.Values[i])));
        }

        private static void Unflatten<T>(Table6<T?> d, List<(UInt128 Net, int Len, T? Value)> into)
        {
            into.AddRange(d.Hi.Select((hi, i) => (new UInt128(hi, d.Lo[i]), (int)d.Lens[i], d.Values[i])));
        }
    }
}