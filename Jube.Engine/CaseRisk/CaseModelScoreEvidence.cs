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
namespace Jube.Engine.CaseRisk
{
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Jube.CaseRisk;
    using Jube.CaseRisk.Models;
    using Models;

    public static class CaseModelScoreEvidence
    {
        public const string Family = "ModelScore";

        public static Dictionary<(short, string), ScoreBandHistory> History(
            IEnumerable<(IReadOnlyList<CaseScore> Scores, bool Confirmed)> closedCases)
        {
            return closedCases
                .SelectMany(c => c.Scores.Select(s => (Key: (s.SourceId, s.Name), s.Value, c.Confirmed)))
                .GroupBy(x => x.Key)
                .ToDictionary(g => g.Key, g =>
                {
                    var cuts = ScoreBands.Cuts(g.Select(x => x.Value));
                    var bands = Enumerable.Range(1, cuts.Count + 1)
                        .Select(band =>
                        {
                            var inBand = g.Where(x => ScoreBands.BandOf(x.Value, cuts) == band).ToList();

                            return (inBand.Count, inBand.Count(x => x.Confirmed));
                        })
                        .ToList();

                    return new ScoreBandHistory(cuts, bands);
                });
        }

        public static List<EvidenceItem> Build(IReadOnlyList<CaseScore> scores,
            IReadOnlyDictionary<(short, string), ScoreBandHistory> history)
        {
            var items = new List<EvidenceItem>();

            foreach (var score in scores)
            {
                if (!history.TryGetValue((score.SourceId, score.Name), out var seen) || seen.Cuts.Count == 0)
                {
                    continue;
                }

                var band = ScoreBands.BandOf(score.Value, seen.Cuts);
                var (closed, confirmed) = seen.Bands[band - 1];

                if (closed == 0)
                {
                    continue;
                }

                items.Add(new EvidenceItem(Family,
                    string.Format(CultureInfo.InvariantCulture, "{0} {1:0.####}: band {2} of {3}", score.Name,
                        score.Value, band, seen.Cuts.Count + 1),
                    "Closed cases whose creating transaction scored in the same band", Family, confirmed, closed));
            }

            return items;
        }
    }
}
