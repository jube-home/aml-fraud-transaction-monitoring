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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using Svirfd.AddressType;
using Svirfd.Index;

namespace Svirfd.Store
{
    /// <summary>
    /// One copy of each repeated string. The index holds millions of records whose registry, status, country, provider,
    /// category and similar fields take a few thousand distinct values between them; without this every record deserialised
    /// from the feed or read from Postgres carries its own copy, about a fifth of the heap (790 MB to 636 MB, measured
    /// 2026-10-29). Only fields with a small, closed set of values go through here, so the pool stays small and lives for
    /// the process; it is applied in the record constructors so the Postgres loader, the feed and the deltas all share it.
    /// </summary>
    public static class Interned
    {
        private static readonly ConcurrentDictionary<string, string> pool = new();

        public static int Count => pool.Count;

        /// <summary>
        /// The shared copy of a string; null stays null.
        /// </summary>
        [return: NotNullIfNotNull(nameof(s))]
        public static string? Of(string? s)
        {
            return s is null ? null : pool.GetOrAdd(s, s);
        }
    }

    public sealed record OriginInfo(long Asn, int Peers, long? Upstream, bool Streaming);

    public sealed record RouteInfo(string Prefix, OriginInfo[] Origins, DateTime FirstSeen, DateTime LastSeen);

    // The records below declare every positional property by hand, in parameter order, on purpose. Declaring only the
    // interned ones makes the compiler emit those first and the rest after, which reorders the record in the API's JSON
    // and in the MessagePack feed (nine golden files caught it). The declarations look redundant to the analyser and are
    // not: they pin the member order. The scope is these four records only.
    // ReSharper disable RedundantExplicitPositionalPropertyDeclaration
    /// <remarks>
    /// Every property is declared, in parameter order: an explicitly declared property is emitted before the synthesised
    /// ones, so declaring only the interned ones would reorder the record's JSON and MessagePack fields.
    /// </remarks>
    public sealed record DelegationInfo(
        string Range,
        string Registry,
        string? Country,
        string Status,
        DateTime? Allocated)
    {
        public string Range { get; init; } = Range;
        public string Registry { get; init; } = Interned.Of(Registry);
        public string? Country { get; init; } = Interned.Of(Country);
        public string Status { get; init; } = Interned.Of(Status);
        public DateTime? Allocated { get; init; } = Allocated;
    }

    /// <summary>
    /// An AS number's registered name and country, and, when most of the networks that use it as their upstream sit in one country,
    /// that country (<paramref name="Domestic"/>): a block announced through such a carrier is most likely used there.
    /// </summary>
    public sealed record AsnInfo(string Name, string? Country, string? Domestic = null)
    {
        public string Name { get; init; } = Name;
        public string? Country { get; init; } = Interned.Of(Country);
        public string? Domestic { get; init; } = Interned.Of(Domestic);
    }

    public sealed record ObservedCountry(string Country, int Routers, double MinRtt);

    public sealed record HubInfo(
        string City,
        string? Country,
        double Lat,
        double Lon,
        int Routers,
        double MinRtt,
        double Weight = 0,
        bool Named = false);

    public sealed record ObservedInfo(
        string Prefix,
        ObservedCountry[] Countries,
        int HopAddresses,
        int Probes,
        bool Anycast,
        string? RegistryCountry,
        bool Contradiction,
        HubInfo? Hub,
        int? HubRadiusKm,
        bool HubNamed = false);

    public sealed record ObservedAsnInfo(
        ObservedCountry[] Countries,
        HubInfo[] Hubs,
        int HopAddresses,
        int Probes,
        bool Anycast);

    /// <summary>
    /// The reverse DNS sample for a block: the hostname of one sampled address, the network type the classifier read from it
    /// and, when the operator's naming carries a place (an airport code or a city name, read the way router names are) that
    /// lies in the block's registry country, that place. Several addresses are sampled per block: the type is the majority
    /// and the place is kept only when every named sample agrees. The place fields are absent from feeds written before
    /// 2026-10-29 and read as null.
    /// </summary>
    public sealed record PtrInfo(
        string HostName,
        string? NetworkType,
        string SampledFrom,
        string? City = null,
        string? CityCountry = null,
        double? Lat = null,
        double? Lon = null,
        int NamedSamples = 0,
        DateTime? SampledAt = null,
        string? NameCountry = null,
        string? CityKind = null,
        byte TypeVotes = 0,
        byte TypeSamples = 0)
    {
        public string HostName { get; init; } = HostName;
        public string? NetworkType { get; init; } = Interned.Of(NetworkType);
        public string SampledFrom { get; init; } = SampledFrom; // an address: unique per block, never pooled
        public string? City { get; init; } = Interned.Of(City);
        public string? CityCountry { get; init; } = Interned.Of(CityCountry);
        public double? Lat { get; init; } = Lat;
        public double? Lon { get; init; } = Lon;

        /// <summary>The country the block's sampled names state about themselves (a ".dk" label, an institution's ".edu"), when every sample that states one agrees; null otherwise.</summary>
        public string? NameCountry { get; init; } = Interned.Of(NameCountry);

        /// <summary>How many of the block's samples carried that place: one is one operator label, two or more agreeing are a pattern.</summary>
        public int NamedSamples { get; init; } = NamedSamples;

        /// <summary>When the newest sample of the block was read; a reverse name is evidence about the day it was read.</summary>
        public DateTime? SampledAt { get; init; } = SampledAt;

        /// <summary>
        /// How the place was arrived at: null when it was read from the name itself (an airport code or a city name), "label" when the
        /// name's site label is one no table reads and blocks carrying it were measured there (the pipeline's label lane). Absent from
        /// feeds written before 2026-11-21 and read as null.
        /// </summary>
        public string? CityKind { get; init; } = Interned.Of(CityKind);

        /// <summary>How many of the block's samples read as the type above (the majority). 0 when unknown: feeds written before 2026-12-16 and blocks with no readable sample, which count as full agreement.</summary>
        public byte TypeVotes { get; init; } = TypeVotes;

        /// <summary>How many samples the block had, capped at 255. 0 when unknown, as above. The address-type score takes the hostname's weight in proportion to TypeVotes over TypeSamples.</summary>
        public byte TypeSamples { get; init; } = TypeSamples;
    }

    public sealed record ListEntry(
        string Cidr,
        string List,
        string Provider,
        string Category,
        string? Region,
        string? Service)
    {
        public string Cidr { get; init; } = Cidr;
        public string List { get; init; } = Interned.Of(List);
        public string Provider { get; init; } = Interned.Of(Provider);
        public string Category { get; init; } = Interned.Of(Category);
        public string? Region { get; init; } = Interned.Of(Region);
        public string? Service { get; init; } = Interned.Of(Service);
    }

    // ReSharper restore RedundantExplicitPositionalPropertyDeclaration

    public sealed record RoaInfo(string Prefix, int PrefixLength, int MaxLength, long Asn);

    /// <summary>
    /// A place on the grid. RadiusKm is set on the country prior only: the distance from this city within which 80% of the population
    /// of the country's listed cities lie, the reach of the default point; 0 where unknown (feeds written before 2026-10-29).
    /// </summary>
    public sealed record CityInfo(string City, string Country, double Lat, double Lon, int RadiusKm = 0);

    public sealed record MeasuredCity(
        string? City,
        string? Country,
        double Rtt,
        bool Reached,
        int Depth = 0,
        string? LastHop = null,
        long? LastHopAsn = null,
        double? Lat = null,
        double? Lon = null);

    /// <summary>
    /// Where the probes' round trips, each read as the farthest the block can be, overlap: the point deepest inside that
    /// region, how far the region reaches from it, how many probes drew it, and the nearest grid city as a label. A separate
    /// reading from the measured city, stated beside it and never in its place (Trilateration).
    /// </summary>
    public sealed record MeasuredEstimate(
        double Lat,
        double Lon,
        int RadiusKm,
        int Probes,
        string? City,
        string? Country,
        EstimateCity[]? Cities = null);

    /// <summary>A city inside every probe's disc, the biggest first: the places the block can be, weighted by how many people live there.</summary>
    public sealed record EstimateCity(string City, string Country, double Lat, double Lon, long Population);

    public sealed record MeasuredInfo(
        string Prefix,
        string? City,
        string? Country,
        double? Lat,
        double? Lon,
        double RttMs,
        int Probes,
        bool Responding,
        MeasuredCity[] Cities,
        DateTime MeasuredAt,
        string Method,
        bool EdgeOnly,
        int Depth,
        MeasuredEstimate? Estimate = null);

    /// <summary>
    /// Ping density of one block, sampled from a single fixed vantage: how many of the addresses tried answered an ICMP echo,
    /// the initial TTLs their replies implied (64 Linux and phones, 128 Windows, 255 network gear and BSD), and the fastest
    /// round trip, which bounds how far the block can be from the vantage. Aggregates only; which addresses answered is never kept.
    /// The TTL counts are null when the reply's TTL was not visible (the sampler had no raw socket).
    /// </summary>
    public sealed record DensityInfo(
        string Prefix,
        int Sampled,
        int Answered,
        int? Ttl64,
        int? Ttl128,
        int? Ttl255,
        int? TtlOther,
        double? MinRttMs,
        double? MedianRttMs,
        string Vantage,
        DateTime SampledAt);

    /// <summary>A fixed point the pipeline pings from: its site code, a place name and coordinates, so a round trip bounds a distance.</summary>
    public sealed record VantageInfo(string Site, string Location, double Lat, double Lon);

    /// <summary>Everything the API serves, as one immutable object swapped atomically on load or delta.</summary>
    public sealed class Snapshot
    {
        public required PrefixTable<uint, RouteInfo> Routes4 { get; init; }
        public required PrefixTable<UInt128, RouteInfo> Routes6 { get; init; }
        public required PrefixTable<uint, DelegationInfo> Delegations4 { get; init; }
        public required PrefixTable<UInt128, DelegationInfo> Delegations6 { get; init; }
        public required PrefixTable<uint, PtrInfo> Ptr4 { get; init; }
        public required PrefixTable<UInt128, PtrInfo> Ptr6 { get; init; }
        public required Dictionary<long, ObservedAsnInfo> ObservedAsns { get; init; }
        public required PrefixTable<uint, ListEntry[]> Lists4 { get; init; }
        public required PrefixTable<UInt128, ListEntry[]> Lists6 { get; init; }
        public required PrefixTable<uint, RoaInfo[]> Roas4 { get; init; }
        public required PrefixTable<UInt128, RoaInfo[]> Roas6 { get; init; }
        public required Dictionary<string, CityInfo> CountryPrior { get; init; }

        /// <summary>Coordinates of the settlements of 50,000 or more people, keyed "CC|lower-case name" (the most populous when a name repeats): where a city a geofeed names is, for the time zone.</summary>
        public Dictionary<string, (double Lat, double Lon)> CityCoords { get; init; } = new();

        public required PrefixTable<uint, MeasuredInfo> Measured4 { get; init; }
        public PrefixTable<uint, DensityInfo> Density4 { get; init; } = PrefixTable<uint, DensityInfo>.Empty(32);
        public Dictionary<string, VantageInfo> Vantages { get; init; } = new();
        public required Dictionary<long, AsnInfo> AsnNames { get; init; }
        public required PrefixTable<uint, ObservedInfo> Observed4 { get; init; }
        public required PrefixTable<UInt128, ObservedInfo> Observed6 { get; init; }

        /// <summary>
        /// The providers behind the VPN, Tor and relay lists this index holds, sorted: what a "not on a list" answer was checked
        /// against. Computed on first use and carried across deltas that leave the lists alone.
        /// </summary>
        public string[] ListProviders => listProviders ??= ComputeListProviders();

        private string[]? listProviders;

        internal string[]? ListProvidersCarried
        {
            init => listProviders = value;
        }

        /// <summary>
        /// The distinct providers of the vpn, tor and relay lists, sorted: what a "not on a list" answer was checked against.
        /// </summary>
        private string[] ComputeListProviders()
        {
            var providers = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (_, _, entries) in Lists4.Entries())
            {
                foreach (var e in entries)
                {
                    if (e.Category is "vpn" or "tor" or "relay")
                    {
                        providers.Add(e.Provider);
                    }
                }
            }

            foreach (var (_, _, entries) in Lists6.Entries())
            {
                foreach (var e in entries)
                {
                    if (e.Category is "vpn" or "tor" or "relay")
                    {
                        providers.Add(e.Provider);
                    }
                }
            }

            return [.. providers.Order(StringComparer.Ordinal)];
        }

        /// <summary>
        /// What the address-type score needs besides one block's own facts, counted once per full snapshot (see IndexStore.Set) and carried
        /// across deltas. It holds nothing of this snapshot. Null until a store has installed the snapshot: a lookup then scores without a mix.
        /// </summary>
        public AddressTypeModel? AddressType
        {
            get => Volatile.Read(ref field);
            internal set => Volatile.Write(ref field, value);
        }

        public required DateTime LoadedAt { get; init; }
        public required long LastSeq { get; init; }
        public required DateTime? RoutingAsOf { get; init; }
        public required DateTime? RegistryAsOf { get; init; }
    }
}