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
using System.Globalization;
using System.IO;
using System.Linq;

namespace Svirfd
{
    /// <summary>
    /// The IANA time zone of a located address: its identifier (Asia/Tbilisi) and how it was reached. No offset is given: it changes with
    /// daylight saving and any consumer derives it from the identifier. The identifier is what a browser reports (Intl.DateTimeFormat().resolvedOptions().timeZone), so a visitor whose own zone differs
    /// from the zone of the address they connect from stands out.
    /// </summary>
    /// <param name="Id">IANA identifier.</param>
    /// <param name="Basis">"country" (the only zone the country has) or "nearestZone" (the zone of the country whose reference city is nearest the located place).</param>
    public sealed record TimezoneBlock(string Id, string Basis);

    /// <summary>
    /// Zone of a place from the tz database's own table (TimeZones.csv, from zone.tab, public domain): one reference point per zone and country.
    /// A country with one zone answers by itself; a country with several needs a located place, and the nearest zone point within that country
    /// is taken. A multi-zone country with no place gets no answer, since the most populous zone is a guess and not a finding. Near a zone
    /// border the nearest reference point can be the neighbour's, so the answer is the zone the place most likely belongs to, not a survey line.
    /// </summary>
    public static class TimeZones
    {
        private sealed record Point(double Lat, double Lon, string Zone);

        private static readonly Dictionary<string, Point[]> byCountry = Load();

        /// <summary>The zone for a country and, when known, the place's coordinates; null when it cannot be told.</summary>
        public static TimezoneBlock? Resolve(string? country, double? lat, double? lon)
        {
            if (country is null || !byCountry.TryGetValue(country.ToUpperInvariant(), out var zones))
            {
                return null;
            }

            if (zones.Length == 1)
            {
                return new TimezoneBlock(zones[0].Zone, "country");
            }

            if (lat is null || lon is null)
            {
                return null;
            }

            var best = zones.MinBy(z => Lookup.Haversine(lat.Value, lon.Value, z.Lat, z.Lon))!;
            return new TimezoneBlock(best.Zone, "nearestZone");
        }

        private static Dictionary<string, Point[]> Load()
        {
            using var stream = typeof(TimeZones).Assembly.GetManifestResourceStream("Svirfd.TimeZones.csv")
                               ?? throw new InvalidOperationException(
                                   "The embedded list Svirfd.TimeZones.csv is missing.");
            using var reader = new StreamReader(stream);
            var map = new Dictionary<string, List<Point>>(StringComparer.Ordinal);
            while (reader.ReadLine() is { } line)
            {
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }

                var p = line.Split(',');
                if (!map.TryGetValue(p[0], out var list))
                {
                    map[p[0]] = list = [];
                }

                list.Add(new Point(double.Parse(p[1], CultureInfo.InvariantCulture),
                    double.Parse(p[2], CultureInfo.InvariantCulture), p[3]));
            }

            return map.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray(), StringComparer.Ordinal);
        }
    }
}