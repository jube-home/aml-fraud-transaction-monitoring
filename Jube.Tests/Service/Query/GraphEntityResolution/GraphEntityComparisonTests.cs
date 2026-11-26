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

using FluentAssertions;
using Jube.Service.Query.Graph.Resolution;
using Xunit;

namespace Jube.Test.Service.Query.GraphEntityResolution
{
    [Trait("Category", "Unit")]
    public sealed class GraphEntityComparisonTests
    {
        [Fact]
        public void FoldingIgnoresCasePunctuationAndAccents()
        {
            GraphEntityResolutionJob.Fold("  José  A. Smith-Jones ").Should()
                .Be(GraphEntityResolutionJob.Fold("JOSE A SMITH JONES"));
        }

        [Fact]
        public void ValuesThatFoldTheSameAreAnExactAgreementWeightedByHowCommonTheyAre()
        {
            var rare = GraphEntityResolutionJob.Compare("john smith", "john smith", 0.0001, 0.92)!.Value;
            var common = GraphEntityResolutionJob.Compare("john smith", "john smith", 0.05, 0.92)!.Value;

            rare.Level.Should().Be("Exact");
            rare.Similarity.Should().Be(1);
            rare.Weight.Should().BeGreaterThan(common.Weight);
        }

        [Fact]
        public void NearValuesAreAClosenessAgreementAndFarOnesAreNotACandidate()
        {
            var close = GraphEntityResolutionJob.Compare("john smith", "jon smith", 0.0001, 0.92);
            var reordered = GraphEntityResolutionJob.Compare("smith john", "john smith", 0.0001, 0.92);

            close!.Value.Level.Should().Be("Close");
            reordered.Should().NotBeNull();
            GraphEntityResolutionJob.Compare("john smith", "maria garcia", 0.0001, 0.92).Should().BeNull();
            GraphEntityResolutionJob.Compare("", "john", 0.0001, 0.92).Should().BeNull();
        }

        [Fact]
        public void AShareOfEvidenceFromOneNameAloneIsNeverCertain()
        {
            var exact = GraphEntityResolutionJob.Compare("john smith", "john smith", 0.0001, 0.92)!.Value;
            var posterior = FellegiSunter.Posterior(1e-4, [exact.Weight]);

            posterior.Should().BeLessThan(0.99);
            GraphEntityResolutionJob.HardPosterior.Should().BeGreaterThan(posterior);
        }

        [Theory]
        [InlineData(100)]
        [InlineData(1000)]
        [InlineData(20000)]
        public void ARareValueSharedByTwoNodesOnlyIsRankedAboveACloseAgreementOfTheSameKey(int nodes)
        {
            var frequency = GraphEntityResolutionJob.ExactValueFrequency(2, nodes);
            var exact = GraphEntityResolutionJob.Compare("zbigniew kowalczyk", "zbigniew kowalczyk", frequency, 0.92)!
                .Value;
            var close = GraphEntityResolutionJob.Compare("zbigniew kowalczyk", "zbigniew kowalczyk x", 0, 0.5)!.Value;
            var prior = 1d / nodes;

            exact.Level.Should().Be("Exact");
            close.Level.Should().Be("Close");
            FellegiSunter.Posterior(prior, [exact.Weight]).Should()
                .BeGreaterThan(FellegiSunter.Posterior(prior, [close.Weight]));
        }

        [Fact]
        public void TheTwoNodesBeingComparedAreNotCountedAsEvidenceThatTheValueIsCommon()
        {
            GraphEntityResolutionJob.ExactValueFrequency(2, 100).Should().Be(GraphEntityResolutionJob.CloseAgreementU);
            GraphEntityResolutionJob.ExactValueFrequency(3, 100).Should().BeApproximately(1d / 98, 1e-12);
            GraphEntityResolutionJob.ExactValueFrequency(12, 102).Should().BeApproximately(10d / 100, 1e-12);
        }

        [Fact]
        public void ARareExactPairClearsTheDefaultMinimumPosteriorAndIsNoLongerCappedBelowHalf()
        {
            var frequency = GraphEntityResolutionJob.ExactValueFrequency(2, 100);
            var weight = GraphEntityResolutionJob.Compare("a b", "a b", frequency, 0.92)!.Value.Weight;

            FellegiSunter.Posterior(1d / 100, [weight]).Should().BeGreaterThan(0.5);
        }

        [Fact]
        public void AValueSharedByManyNodesFallsBelowTheDefaultMinimumPosterior()
        {
            var frequency = GraphEntityResolutionJob.ExactValueFrequency(30, 100);
            var weight = GraphEntityResolutionJob.Compare("a b", "a b", frequency, 0.92)!.Value.Weight;

            FellegiSunter.Posterior(1d / 100, [weight]).Should().BeLessThan(0.2);
        }
    }
}
