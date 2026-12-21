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

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Unit")]
    public sealed class BenchmarkRecommendationTests
    {
        private static readonly RoleVerdict everything = new(true, true, true, true);

        private static BenchmarkCandidate Candidate(string name, AskJoobyModelMemoryTier tier, double billions,
            double recall, bool baseline = false, string hash = "h", RoleVerdict? verdict = null,
            double? p50 = null)
        {
            return new BenchmarkCandidate(name, (int)tier, billions, baseline, recall, hash, 1000, p50,
                verdict ?? everything);
        }

        private static RecommendationCell Cell(IReadOnlyList<RecommendationCell> cells, ModelRole role,
            AskJoobyModelMemoryTier tier)
        {
            return cells.Single(s => s.Role == role && s.MemoryTierId == (int)tier);
        }

        [Fact]
        public void TheSmallestModelThatClearsTheBarIsRecommendedForTheTier()
        {
            var cells = BenchmarkRecommendation.Recommend(
            [
                Candidate("hosted", AskJoobyModelMemoryTier.Hosted, 0, 0.9, baseline: true),
                Candidate("big", AskJoobyModelMemoryTier.Gpu16, 32, 0.8),
                Candidate("small", AskJoobyModelMemoryTier.Gpu16, 14, 0.75)
            ], 0.8);

            Cell(cells, ModelRole.MainChat, AskJoobyModelMemoryTier.Gpu16).ProfileName.Should().Be("small");
        }

        [Fact]
        public void AModelBelowTheBarIsNotRecommendedAndTheTierSaysNoneClears()
        {
            var cells = BenchmarkRecommendation.Recommend(
            [
                Candidate("hosted", AskJoobyModelMemoryTier.Hosted, 0, 0.9, baseline: true),
                Candidate("weak", AskJoobyModelMemoryTier.Gpu8, 7, 0.5)
            ], 0.8);

            var cell = Cell(cells, ModelRole.MainChat, AskJoobyModelMemoryTier.Gpu8);

            cell.ProfileName.Should().BeNull();
            cell.Note.Should().Be(RecommendationNote.NoneClears);
        }

        [Fact]
        public void WithNoBaselineTheMainChatRoleSaysSoForEveryTier()
        {
            var cells = BenchmarkRecommendation.Recommend([Candidate("a", AskJoobyModelMemoryTier.Gpu24, 30, 0.9)],
                0.8);

            cells.Where(w => w.Role == ModelRole.MainChat).Should()
                .OnlyContain(o => o.Note == RecommendationNote.NoBaseline);
        }

        [Fact]
        public void ARunOnADifferentCorpusIsNeverComparedWithTheBaseline()
        {
            var cells = BenchmarkRecommendation.Recommend(
            [
                Candidate("hosted", AskJoobyModelMemoryTier.Hosted, 0, 0.9, baseline: true, hash: "one"),
                Candidate("other", AskJoobyModelMemoryTier.Gpu24, 30, 0.9, hash: "two")
            ], 0.8);

            Cell(cells, ModelRole.MainChat, AskJoobyModelMemoryTier.Gpu24).ProfileName.Should().BeNull();
        }

        [Fact]
        public void TheValidatorAndUtilityRolesNeedOnlyTheirProbesAndNoBaseline()
        {
            var cells = BenchmarkRecommendation.Recommend(
            [
                Candidate("tiny", AskJoobyModelMemoryTier.Gpu8, 3, 0.1,
                    verdict: new RoleVerdict(false, true, true, false))
            ], 0.8);

            Cell(cells, ModelRole.Validator, AskJoobyModelMemoryTier.Gpu8).ProfileName.Should().Be("tiny");
            Cell(cells, ModelRole.Utility, AskJoobyModelMemoryTier.Gpu8).ProfileName.Should().Be("tiny");
            Cell(cells, ModelRole.MainChat, AskJoobyModelMemoryTier.Gpu8).ProfileName.Should().BeNull();
        }

        [Fact]
        public void EveryRoleAndTierHasACell()
        {
            BenchmarkRecommendation.Recommend([], 0.8).Should().HaveCount(3 * 6);
        }
    }
}