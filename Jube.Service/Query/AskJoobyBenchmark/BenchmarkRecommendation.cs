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
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Models;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public static class BenchmarkRecommendation
    {
        public static IReadOnlyList<RecommendationCell> Recommend(IReadOnlyList<BenchmarkCandidate> candidates,
            double passRateBar)
        {
            var baseline = candidates.Where(w => w.Baseline && w.ToolRecall is not null)
                .OrderByDescending(o => o.ToolRecall).FirstOrDefault();
            var tiers = Enum.GetValues<AskJoobyModelMemoryTier>().Select(s => (int)s).ToList();
            var cells = new List<RecommendationCell>();

            foreach (var role in Enum.GetValues<ModelRole>())
            {
                foreach (var tier in tiers)
                {
                    cells.Add(Cell(candidates, baseline, role, tier, passRateBar));
                }
            }

            return cells;
        }

        private static RecommendationCell Cell(IReadOnlyList<BenchmarkCandidate> candidates,
            BenchmarkCandidate? baseline, ModelRole role, int tier, double passRateBar)
        {
            if (role == ModelRole.MainChat && baseline is null)
            {
                return new RecommendationCell(role, tier, null, RecommendationNote.NoBaseline, null);
            }

            var clearing = candidates.Where(w => w.MemoryTierId == tier && Clears(w, baseline, role, passRateBar))
                .OrderBy(o => o.ParameterBillions is null ? 1 : 0).ThenBy(o => o.ParameterBillions)
                .ThenBy(o => o.MeanTokensPerAsk).ThenBy(o => o.ProfileName, StringComparer.Ordinal)
                .FirstOrDefault();

            return clearing is null
                ? new RecommendationCell(role, tier, null, RecommendationNote.NoneClears, null)
                : new RecommendationCell(role, tier, clearing.ProfileName, RecommendationNote.None,
                    tier == (int)AskJoobyModelMemoryTier.CpuOnly ? clearing.DurationP50Ms : null);
        }

        private static bool Clears(BenchmarkCandidate candidate, BenchmarkCandidate? baseline, ModelRole role,
            double passRateBar)
        {
            if (candidate.Verdict is null)
            {
                return false;
            }

            switch (role)
            {
                case ModelRole.Validator:
                    return candidate.Verdict.Validator;
                case ModelRole.Utility:
                    return candidate.Verdict.Utility;
                default:
                    return candidate.Verdict.MainChat && baseline?.ToolRecall is { } reference
                                                       && candidate.ToolRecall is { } rate
                                                       && string.Equals(candidate.CorpusHash, baseline.CorpusHash,
                                                           StringComparison.Ordinal)
                                                       && rate >= reference * passRateBar;
            }
        }
    }
}
