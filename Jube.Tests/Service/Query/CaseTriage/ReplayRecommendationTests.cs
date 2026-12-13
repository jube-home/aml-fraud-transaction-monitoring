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
using Jube.Service.Query.CaseTriage;
using Xunit;

namespace Jube.Test.Service.Query.CaseTriage
{
    [Trait("Category", "Unit")]
    public sealed class ReplayRecommendationTests
    {
        private static readonly ReplayThresholds thresholds = ReplayThresholds.Default;

        private static List<CaseAgentReplayRecommendation> Kinds(ReplayMetrics metrics, int awaiting = 0, int right = 0,
            ReplayThresholds? with = null)
        {
            return
            [
                .. ReplayRecommendation.Compute(metrics, with ?? thresholds, awaiting, right)
                    .Select(r => r.Recommendation)
            ];
        }

        [Fact]
        public void ARunInsideEveryThresholdSaysSoAndNothingElse()
        {
            Kinds(new ReplayMetrics(100, 0, 90, 0, 5, 5)).Should()
                .Equal(CaseAgentReplayRecommendation.WithinThresholds);
        }

        [Fact]
        public void TooFewScoredCasesIsReportedWithTheCountAndTheMinimum()
        {
            var found = ReplayRecommendation.Compute(new ReplayMetrics(29, 0, 29, 0, 0, 0), thresholds, 0, 0);

            found.Should().ContainSingle();
            (found[0].Recommendation, found[0].Cases, found[0].Value, found[0].Threshold)
                .Should().Be((CaseAgentReplayRecommendation.TooFewScored, 29, 29d, 30d));
        }

        [Fact]
        public void ASingleMissedRiskIsReportedBecauseTheDefaultToleratesNone()
        {
            var found = ReplayRecommendation.Compute(new ReplayMetrics(100, 0, 99, 1, 0, 0), thresholds, 0, 0);

            found.Should().ContainSingle(r => r.Recommendation == CaseAgentReplayRecommendation.MissedRisk)
                .Which.Value.Should().BeApproximately(0.01, 1e-12);
        }

        [Fact]
        public void EachRateIsHeldAgainstItsOwnThresholdAndAFigureOnTheThresholdPasses()
        {
            Kinds(new ReplayMetrics(100, 0, 80, 0, 20, 0)).Should()
                .Equal(CaseAgentReplayRecommendation.WithinThresholds);
            Kinds(new ReplayMetrics(100, 0, 80, 0, 21, 0)).Should()
                .Contain(CaseAgentReplayRecommendation.OverEscalation);
            Kinds(new ReplayMetrics(100, 0, 80, 0, 0, 25)).Should()
                .NotContain(CaseAgentReplayRecommendation.Inconclusive);
            Kinds(new ReplayMetrics(100, 0, 80, 0, 0, 26)).Should().Contain(CaseAgentReplayRecommendation.Inconclusive);
            Kinds(new ReplayMetrics(100, 0, 79, 0, 0, 0)).Should().Contain(CaseAgentReplayRecommendation.LowAgreement);
            Kinds(new ReplayMetrics(90, 10, 90, 0, 0, 0)).Should()
                .NotContain(CaseAgentReplayRecommendation.UnusableAnswers);
            Kinds(new ReplayMetrics(89, 11, 89, 0, 0, 0)).Should()
                .Contain(CaseAgentReplayRecommendation.UnusableAnswers);
        }

        [Fact]
        public void NothingScoredReportsTooFewAndUnusableWithoutDividingByZero()
        {
            Kinds(new ReplayMetrics(0, 0, 0, 0, 0, 0)).Should().Equal(CaseAgentReplayRecommendation.TooFewScored);

            Kinds(new ReplayMetrics(0, 4, 0, 0, 0, 0)).Should().Equal(CaseAgentReplayRecommendation.TooFewScored,
                CaseAgentReplayRecommendation.UnusableAnswers);
        }

        [Fact]
        public void TheAuditAddsItsOwnRecommendationsBesideTheFigures()
        {
            Kinds(new ReplayMetrics(100, 0, 90, 0, 5, 5), 7, 2).Should().Equal(
                CaseAgentReplayRecommendation.WithinThresholds, CaseAgentReplayRecommendation.AuditOutstanding,
                CaseAgentReplayRecommendation.AnalystQuestioned);
        }

        [Fact]
        public void TheThresholdsInForceAreTheOnesGiven()
        {
            var lenient = new ReplayThresholds(1, 1, 1, 1, 1, 0);

            Kinds(new ReplayMetrics(4, 6, 0, 2, 2, 2), with: lenient).Should()
                .Equal(CaseAgentReplayRecommendation.WithinThresholds);
        }
    }
}