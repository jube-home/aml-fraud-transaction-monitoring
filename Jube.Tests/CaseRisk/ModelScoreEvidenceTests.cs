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
using Jube.CaseRisk;
using Jube.CaseRisk.Models;
using Jube.Dto.Options;
using Jube.Engine.CaseRisk;
using Jube.Engine.CaseRisk.Models;
using Jube.Service.Query.ModelGovernance;
using Xunit;

namespace Jube.Test.CaseRisk
{
    [Trait("Category", "Unit")]
    public class ModelScoreEvidenceTests
    {
        [Fact]
        public void ReadsEveryKindOfScoreFromTheCreatingTransaction()
        {
            var scores = CaseScoreReader.Read(
                "{\"exhaustiveAdaptation\":{\"A\":0.1},\"advancedAnalyticsAdaptation\":{\"B\":0.2}," +
                "\"httpAdaptation\":{\"C\":{\"value\":0.3},\"D\":{\"value\":\"x\"}}," +
                "\"responseElevation\":{\"value\":4}}");

            scores.Select(s => (s.SourceId, s.Name, s.Value)).Should().Equal(
                (1, "A", 0.1), (2, "B", 0.2), (3, "C", 0.3),
                (4, "Response elevation", 4d));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("not json")]
        [InlineData("{}")]
        public void ACaseWithNoScoresReadsAsNone(string? json)
        {
            CaseScoreReader.Read(json).Should().BeEmpty();
        }

        [Fact]
        public void BandsDivideTheScoresIntoQuartersAndOneRepeatedValueHasNoCuts()
        {
            var cuts = ScoreBands.Cuts([1, 2, 3, 4, 5, 6, 7, 8]);

            cuts.Should().Equal(3, 5, 7);
            ScoreBands.BandOf(1, cuts).Should().Be(1);
            ScoreBands.BandOf(5, cuts).Should().Be(3);
            ScoreBands.BandOf(99, cuts).Should().Be(4);
            ScoreBands.Cuts([2, 2, 2, 2, 2]).Should().BeEmpty();
        }

        [Fact]
        public void EvidenceCountsTheClosedCasesOfTheSameBandInOneOverlapGroup()
        {
            var history = CaseModelScoreEvidence.History(Enumerable.Range(1, 8).Select(i =>
                ((IReadOnlyList<CaseScore>)new[] { new CaseScore(1, "A", i), new CaseScore(2, "B", i) }, i > 6)));

            var evidence = CaseModelScoreEvidence.Build([new CaseScore(1, "A", 8), new CaseScore(2, "B", 1)], history);

            evidence.Should().HaveCount(2);
            evidence[0].Closed.Should().Be(2);
            evidence[0].Confirmed.Should().Be(2);
            evidence[1].Confirmed.Should().Be(0);
            evidence.Should().OnlyContain(e => e.DependenceGroup == CaseModelScoreEvidence.Family);

            var assessment = LikelihoodCalculator.Compute(0.08, 8, evidence, new CaseRiskSettings());

            assessment.Contributions.Count(c => c.SharesInputs).Should().Be(1);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("not json")]
        [InlineData("{}")]
        [InlineData("{\"activation\":[]}")]
        public void ACaseWithNoActivationsReadsAsNoFiredRules(string? json)
        {
            CaseScoreReader.ReadFiredRules(json).Should().BeEmpty();
        }

        [Fact]
        public void TheFiredRulesAreTheNamesOfTheActivationsOfTheCreatingTransaction()
        {
            CaseScoreReader.ReadFiredRules("{\"activation\":{\"A\":{\"visible\":true},\"B\":{}}}")
                .Should().Equal("A", "B");
        }

        [Fact]
        public void SignificantDriftSinceTheStatementTriggersAReviewUntilANewStatement()
        {
            var now = new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc);

            ModelGovernanceService.ReviewStatus(true, null, now, now.AddDays(-5), now.AddDays(-1))
                .Should().Be(ModelReviewStatus.ReviewTriggered);
            ModelGovernanceService.ReviewStatus(true, null, now, now, now.AddDays(-1))
                .Should().Be(ModelReviewStatus.Current);
            ModelGovernanceService.ReviewStatus(true, now.AddDays(-1), now, now.AddDays(-5), now.AddDays(-1))
                .Should().Be(ModelReviewStatus.Overdue);
            ModelGovernanceService.ReviewStatus(false, null, now, null, now)
                .Should().Be(ModelReviewStatus.NotRecorded);
        }
    }
}
