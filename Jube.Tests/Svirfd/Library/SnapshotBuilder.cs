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
using FluentAssertions;
using Svirfd.Index;
using Svirfd.Store;

namespace Jube.Test.Svirfd.Library
{
    internal sealed class SnapshotBuilder
    {
        public static readonly DateTime LoadedAt = new(2026, 10, 25, 12, 0, 0, DateTimeKind.Utc);

        public List<(string Cidr, RouteInfo Value)> Routes { get; } = [];
        public List<(string Cidr, DelegationInfo Value)> Delegations { get; } = [];
        public List<(string Cidr, PtrInfo Value)> Ptrs { get; } = [];
        public List<(string Cidr, ListEntry[] Value)> Lists { get; } = [];
        public List<(string Cidr, RoaInfo[] Value)> Roas { get; } = [];
        public Dictionary<long, AsnInfo> AsnNames { get; } = new();
        private Dictionary<string, CityInfo> CountryPrior { get; } = new();
        public Dictionary<string, (double Lat, double Lon)> CityCoords { get; } = new();

        private static PrefixTable<uint, T> Table4<T>(IEnumerable<(string Cidr, T Value)> items)
        {
            return PrefixTable<uint, T>.Build(32, items.Where(i => IsV4(i.Cidr)).Select(i =>
            {
                Addr.TryParseCidr(i.Cidr, out _, out var v4, out _, out var len).Should().BeTrue();

                return (v4, len, i.Value);
            }));
        }

        private static PrefixTable<UInt128, T> Table6<T>(IEnumerable<(string Cidr, T Value)> items)
        {
            return PrefixTable<UInt128, T>.Build(128, items.Where(i => !IsV4(i.Cidr)).Select(i =>
            {
                Addr.TryParseCidr(i.Cidr, out _, out _, out var v6, out var len).Should().BeTrue();

                return (v6, len, i.Value);
            }));
        }

        private static bool IsV4(string cidr)
        {
            return !cidr.Contains(':');
        }

        public Snapshot Build()
        {
            return new Snapshot
            {
                Routes4 = Table4(Routes), Routes6 = Table6(Routes),
                Delegations4 = Table4(Delegations), Delegations6 = Table6(Delegations),
                Ptr4 = Table4(Ptrs), Ptr6 = Table6(Ptrs),
                Lists4 = Table4(Lists), Lists6 = Table6(Lists),
                Roas4 = Table4(Roas), Roas6 = Table6(Roas),
                Measured4 = PrefixTable<uint, MeasuredInfo>.Empty(32),
                Observed4 = PrefixTable<uint, ObservedInfo>.Empty(32),
                Observed6 = PrefixTable<UInt128, ObservedInfo>.Empty(128),
                AsnNames = AsnNames, ObservedAsns = new Dictionary<long, ObservedAsnInfo>(),
                CountryPrior = CountryPrior, CityCoords = CityCoords,
                LoadedAt = LoadedAt, LastSeq = 10, RoutingAsOf = LoadedAt.AddHours(-1),
                RegistryAsOf = LoadedAt.AddDays(-1)
            };
        }

        public static RouteInfo Route(string prefix, long asn)
        {
            return new RouteInfo(prefix, [new OriginInfo(asn, 16, 3320, false)], LoadedAt.AddDays(-30), LoadedAt);
        }

        public static DelegationInfo Delegation(string range)
        {
            return new DelegationInfo(range, "ripencc", "PL", "allocated",
                new DateTime(2011, 12, 30, 0, 0, 0, DateTimeKind.Utc));
        }

        public static SnapshotBuilder Poland()
        {
            var b = new SnapshotBuilder();
            b.Routes.Add(("37.30.32.0/19", Route("37.30.32.0/19", 12912)));
            b.Delegations.Add(("37.30.0.0/15", Delegation("37.30.0.0/15")));
            b.AsnNames[12912] = new AsnInfo("TMPL T-Mobile Polska S.A.", "PL");
            b.AsnNames[3320] = new AsnInfo("DTAG Deutsche Telekom AG", "DE");
            b.CountryPrior["PL"] = new CityInfo("Warsaw", "PL", 52.23, 21.01);

            return b;
        }
    }
}