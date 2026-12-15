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

namespace Jube.CaseRisk
{
    public static class ScoreBands
    {
        public const int Count = 4;

        public static IReadOnlyList<double> Cuts(IEnumerable<double> scores)
        {
            var ordered = scores.Where(double.IsFinite).OrderBy(s => s).ToList();

            if (ordered.Count < Count)
            {
                return [];
            }

            return
            [
                .. Enumerable.Range(1, Count - 1)
                    .Select(i => ordered[(int)Math.Floor((double)i * ordered.Count / Count)])
                    .Where(cut => cut > ordered[0])
                    .Distinct()
            ];
        }

        public static int BandOf(double score, IReadOnlyList<double> cuts) => cuts.Count(cut => score >= cut) + 1;
    }
}