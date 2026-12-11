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
    /// <summary>One facility of a provider, with the page the provider published it on.</summary>
    public sealed record DataCentre(
        string Provider,
        string Site,
        string Country,
        double Lat,
        double Lon,
        string Source);

    /// <summary>
    /// The data centres of the big providers (DataCentres.csv, curated by hand from the providers' own pages) and the AS numbers that
    /// are theirs (DataCentreAsns.csv). A traceroute that reached a block of such a provider can only say how far the block is from a
    /// probe; the provider's facilities say where it can be. The block is snapped to the nearest facility inside that bound, so the
    /// record names the data centre, not the probe city nearest it. The npm port holds the same files as generated tables.
    /// </summary>
    public static class DataCentres
    {
        public static readonly IReadOnlyList<DataCentre> Sites = LoadSites();

        public static readonly IReadOnlyDictionary<long, string> ProviderOfAsn = LoadAsns();

        /// <summary>
        /// The provider's facility nearest to (<paramref name="lat"/>, <paramref name="lon"/>) among those within
        /// <paramref name="boundKm"/> of it, or null when it has none there (a facility not on the list, which the measured place then stands for).
        /// </summary>
        public static DataCentre? Nearest(string? provider, double lat, double lon, double boundKm)
        {
            if (provider is null)
            {
                return null;
            }

            DataCentre? best = null;
            var bestKm = double.MaxValue;
            foreach (var d in Sites)
            {
                if (!string.Equals(d.Provider, provider, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var km = Lookup.Haversine(lat, lon, d.Lat, d.Lon);
                if (!(km <= boundKm && km < bestKm))
                {
                    continue;
                }

                best = d;
                bestKm = km;
            }

            return best;
        }

        /// <summary>
        /// The provider's facility in a country nearest to a point (the country's default city), or null when it has none there. The
        /// guess for a block known to be the provider's, with nothing to say which of its sites: a facility it has, in the country the
        /// registry gives, near where most people are.
        /// </summary>
        public static DataCentre? NearestIn(string? provider, string country, double lat, double lon)
        {
            return provider is null
                ? null
                : Sites.Where(d => string.Equals(d.Provider, provider, StringComparison.OrdinalIgnoreCase) &&
                                   string.Equals(d.Country, country, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(d => Lookup.Haversine(lat, lon, d.Lat, d.Lon)).FirstOrDefault();
        }

        /// <summary>
        /// The provider's facility that every probe's round trip allows (the intersection of the probes' discs), nearest the point given
        /// (the trilaterated estimate, else the fastest probe); how many facilities fit is returned so the record can say whether it was the
        /// only one. Null when no facility fits all of them, in which case the nearest-to-one-probe rule stands. With
        /// <paramref name="country"/> only that country's facilities are considered.
        /// </summary>
        public static (DataCentre Site, int Fitting)? Locate(string? provider,
            IReadOnlyList<(double Lat, double Lon, double RttMs)> probes, double? nearLat, double? nearLon,
            string? country = null)
        {
            if (provider is null || probes.Count == 0)
            {
                return null;
            }

            var fitting = Sites.Where(d => string.Equals(d.Provider, provider, StringComparison.OrdinalIgnoreCase) &&
                                           (country is null || string.Equals(d.Country, country,
                                               StringComparison.OrdinalIgnoreCase)) &&
                                           Store.Trilateration.Excess(d.Lat, d.Lon, probes) <= 0).ToList();
            if (fitting.Count == 0)
            {
                return null;
            }

            var fastest = probes.MinBy(p => p.RttMs);
            var (alat, alon) = (nearLat ?? fastest.Lat, nearLon ?? fastest.Lon);
            return (fitting.MinBy(d => Lookup.Haversine(alat, alon, d.Lat, d.Lon))!, fitting.Count);
        }

        private static IEnumerable<string[]> Rows(string resource)
        {
            using var stream = typeof(DataCentres).Assembly.GetManifestResourceStream(resource)
                               ?? throw new InvalidOperationException($"The embedded list {resource} is missing.");
            using var reader = new StreamReader(stream);
            var header = true;
            while (reader.ReadLine() is { } line)
            {
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }

                if (header)
                {
                    header = false;
                    continue;
                }

                yield return Split(line);
            }
        }

        internal static string[] Split(string line)
        {
            var fields = new List<string>();
            var cur = new System.Text.StringBuilder();
            var quoted = false;
            foreach (var ch in line)
            {
                switch (ch)
                {
                    case '"':
                        quoted = !quoted;
                        break;
                    case ',' when !quoted:
                        fields.Add(cur.ToString().Trim());
                        cur.Clear();
                        break;
                    default:
                        cur.Append(ch);
                        break;
                }
            }

            fields.Add(cur.ToString().Trim());
            return [.. fields];
        }

        private static List<DataCentre> LoadSites()
        {
            return
            [
                .. Rows("Svirfd.DataCentres.csv")
                    .Where(f => f.Length >= 5)
                    .Select(f => new DataCentre(f[0], f[1], f[2].ToUpperInvariant(),
                        double.Parse(f[3], CultureInfo.InvariantCulture),
                        double.Parse(f[4], CultureInfo.InvariantCulture),
                        f.Length > 5 ? f[5] : ""))
            ];
        }

        private static Dictionary<long, string> LoadAsns()
        {
            return Rows("Svirfd.DataCentreAsns.csv").Where(f => f.Length >= 2 && long.TryParse(f[0], out _))
                .ToDictionary(f => long.Parse(f[0], CultureInfo.InvariantCulture), f => f[1]);
        }
    }
}