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
using FluentAssertions;
using Jube.Analytics.Aggregation;
using Xunit;

namespace Jube.Test.Analytics.Aggregation
{
    [Trait("Category", "Unit")]
    public sealed class AggregationMathTests
    {
        [Fact]
        public void SumAddsTheValuesAndIsZeroWhenThereAreNone()
        {
            AggregationMath.Sum([1.5, 2.5, -1.0]).Should().Be(3.0);
            AggregationMath.Sum([]).Should().Be(0.0);
        }

        [Fact]
        public void MeanIsTheAverageAndNotANumberWhenThereAreNoValues()
        {
            AggregationMath.Mean([2.0, 4.0, 6.0]).Should().Be(4.0);
            double.IsNaN(AggregationMath.Mean([])).Should().BeTrue();
        }

        [Fact]
        public void SortedReturnsACopyInAscendingOrderAndLeavesTheInputAlone()
        {
            double[] input = [3.0, 1.0, 2.0];

            AggregationMath.Sorted(input).Should().Equal(1.0, 2.0, 3.0);
            input.Should().Equal(3.0, 1.0, 2.0);
        }

        [Fact]
        public void MedianIsTheMiddleValueOrTheMeanOfTheMiddlePairAndNotANumberWhenEmpty()
        {
            AggregationMath.Median([5.0, 1.0, 3.0]).Should().Be(3.0);
            AggregationMath.Median([4.0, 1.0, 3.0, 2.0]).Should().Be(2.5);
            double.IsNaN(AggregationMath.Median([])).Should().BeTrue();
        }

        [Fact]
        public void VarianceDividesByTheCountOrByTheCountLessOneWhenUnbiased()
        {
            double[] values = [2.0, 4.0, 4.0, 4.0, 5.0, 5.0, 7.0, 9.0];

            AggregationMath.Variance(values, false).Should().BeApproximately(4.0, 1e-12);
            AggregationMath.Variance(values, true).Should().BeApproximately(32.0 / 7.0, 1e-12);
        }

        [Fact]
        public void VarianceIsNotANumberWhenTheDivisorWouldBeZeroOrNegative()
        {
            double.IsNaN(AggregationMath.Variance([], false)).Should().BeTrue();
            double.IsNaN(AggregationMath.Variance([1.0], true)).Should().BeTrue();
            double.IsNaN(AggregationMath.Variance([], true)).Should().BeTrue();
            AggregationMath.Variance([1.0], false).Should().Be(0.0);
        }

        [Fact]
        public void RawMedianAbsoluteDeviationIsTheMedianDistanceFromTheMedian()
        {
            AggregationMath.RawMedianAbsoluteDeviation([1.0, 1.0, 2.0, 2.0, 4.0, 6.0, 9.0]).Should().Be(1.0);
            AggregationMath.RawMedianAbsoluteDeviation([5.0, 5.0, 5.0]).Should().Be(0.0);
            double.IsNaN(AggregationMath.RawMedianAbsoluteDeviation([])).Should().BeTrue();
        }

        [Fact]
        public void AllButLastDropsTheFinalValueAndIsEmptyForOneOrNoValues()
        {
            AggregationMath.AllButLast([1.0, 2.0, 3.0]).Should().Equal(1.0, 2.0);
            AggregationMath.AllButLast([1.0]).Should().BeEmpty();
            AggregationMath.AllButLast([]).Should().BeEmpty();
        }

        [Fact]
        public void TheNormalConsistencyConstantIsTheReciprocalOfTheNormalThirdQuartile()
        {
            (1.0 / AggregationMath.NormalConsistencyConstant).Should().BeApproximately(0.6744897501960817, 1e-12);
        }
    }
}
