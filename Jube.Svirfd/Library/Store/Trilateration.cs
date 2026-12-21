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

namespace Svirfd.Store
{
    /// <summary>
    /// Where several probes' round trips agree a block can be. A round trip is an upper bound on distance and never a lower
    /// one (light in fibre covers about 100 km per millisecond of round trip; real paths only add to it), so each probe draws a
    /// disc the block must lie inside, not a circle it must lie on. The feasible region is the intersection of the discs; the
    /// estimate is the point deepest inside it and the radius is how far that region extends from the point. With probes all
    /// on one side the region collapses to the tightest disc and the estimate is no better than the nearest probe, which is
    /// the honest answer: the radius says so. Constraint-based geolocation (Gueye et al., 2006), kept to its physical reading.
    /// </summary>
    public static class Trilateration
    {
        public const double KmPerMs = 100;

        /// <summary>The traceroute provider snaps a probe to the nearest data-centre city within this distance, so every disc grows by it.</summary>
        public const double SnapKm = 30;

        /// <summary>An estimate whose region reaches farther than this from its point is not published: it narrows nothing.</summary>
        public const int MaxUsefulRadiusKm = 3000;

        private const int Grid = 81;

        /// <summary>
        /// The probes of a measurement that bound the block: those whose trace reached the block itself, with coordinates and a positive
        /// round trip. A round trip to a router short of the block bounds the router, and its disc can exclude where the block really is.
        /// </summary>
        public static List<(double Lat, double Lon, double RttMs)> Bounds(MeasuredInfo? measured)
        {
            return measured is null
                ? []
                : measured.Cities.Where(c => c is { Reached: true, Lat: not null, Lon: not null, Rtt: > 0 })
                    .Select(c => (c.Lat!.Value, c.Lon!.Value, c.Rtt)).ToList();
        }

        /// <summary>
        /// How far a point lies outside the worst probe's disc, in kilometres: 0 or less when every probe's round trip allows the block to be
        /// there. The disc is what a round trip allows (<see cref="Lookup.RadiusKm"/>, with its 25 km floor) plus the probe snap and any slack
        /// the point's own uncertainty adds. Negative infinity with no probes, since nothing then rules the point out.
        /// </summary>
        public static double Excess(double lat, double lon,
            IReadOnlyList<(double Lat, double Lon, double RttMs)> probes,
            double slackKm = 0)
        {
            return probes
                .Select(p =>
                    Lookup.Haversine(lat, lon, p.Lat, p.Lon) -
                    (Lookup.RadiusKm(p.RttMs, 25) + Lookup.ProbeSnapKm + slackKm))
                .Prepend(double.NegativeInfinity)
                .Max();
        }

        /// <summary>
        /// The estimate from at least two probes with coordinates and a positive round trip, or null when there are fewer or the
        /// discs do not meet (a probe's position is wrong by more than the physics allows).
        /// </summary>
        public static (double Lat, double Lon, int RadiusKm)? Solve(
            IReadOnlyList<(double Lat, double Lon, double RttMs)> probes)
        {
            var discs = probes.Where(p => p.RttMs > 0 && !double.IsNaN(p.Lat) && !double.IsNaN(p.Lon))
                .Select(p => (p.Lat, p.Lon, R: p.RttMs * KmPerMs + SnapKm)).ToList();
            if (discs.Count < 2)
            {
                return null;
            }

            // A local flat frame around the tightest disc, in kilometres: within a few hundred km the error is far below the
            // resolution the round trips give, and it keeps the search to arithmetic. Longitude differences wrap at the
            // antimeridian, so probes at 179.9E and -179.9E are 20 km apart, not 40,000.
            var tight = discs.MinBy(d => d.R);
            var cosLat = Math.Cos(tight.Lat * Math.PI / 180);
            const double kmPerDegLat = 110.57;
            var kmPerDegLon = 111.32 * Math.Max(0.05, cosLat);

            var centres = discs.Select(d =>
                (X: Wrap(d.Lon - tight.Lon) * kmPerDegLon, Y: (d.Lat - tight.Lat) * kmPerDegLat, d.R)).ToList();

            // The region lies inside the tightest disc's bounding square by definition. When the coarse grid misses a thin
            // overlap, zoom in on its best point a few times before concluding that the discs do not meet.
            var result = Search(0, 0, tight.R);
            for (var zoom = 0; zoom < 4 && result.F > 0; zoom++)
            {
                result = Search(result.X, result.Y, result.Cell * 2);
            }

            if (result.F > 0)
            {
                return null; // the discs do not meet: a probe is not where the provider says it is
            }

            var reach = 0.0;
            foreach (var (x, y) in result.Feasible)
            {
                var d = Math.Sqrt((x - result.X) * (x - result.X) + (y - result.Y) * (y - result.Y));
                if (d > reach)
                {
                    reach = d;
                }
            }

            var radius = (int)Math.Ceiling(reach + result.Cell / 2);
            return (tight.Lat + result.Y / kmPerDegLat, Wrap(tight.Lon + result.X / kmPerDegLon), Math.Max(10, radius));

            static double Wrap(double deg)
            {
                return deg > 180 ? deg - 360 : deg < -180 ? deg + 360 : deg;
            }

            double Worst(double x, double y)
            {
                var worst = double.NegativeInfinity;
                foreach (var (cx, cy, r) in centres)
                {
                    var excess = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
                    if (excess > worst)
                    {
                        worst = excess;
                    }
                }

                return worst;
            }

            // Grid search over a square: the best point, every point inside all the discs, and the cell size.
            (double X, double Y, double F, List<(double X, double Y)> Feasible, double Cell) Search(double cx,
                double cy,
                double half)
            {
                var cell = 2 * half / (Grid - 1);
                var best = (X: cx, Y: cy, F: double.PositiveInfinity);
                var feasible = new List<(double X, double Y)>();
                for (var i = 0; i < Grid; i++)
                {
                    var x = cx - half + i * cell;
                    for (var j = 0; j < Grid; j++)
                    {
                        var y = cy - half + j * cell;
                        var f = Worst(x, y);
                        if (f < best.F)
                        {
                            best = (x, y, f);
                        }

                        if (f <= 0)
                        {
                            feasible.Add((x, y));
                        }
                    }
                }

                return (best.X, best.Y, best.F, feasible, cell);
            }
        }
    }
}