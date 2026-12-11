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
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder;
using Xunit;

namespace Jube.Test.Service.Query.FirstResponder
{
    [Trait("Category", "Unit")]
    public sealed class FirstResponderEvaluatorTests
    {
        [Theory]
        [InlineData(FirstResponderComparison.Above, 5.0001, 5, true)]
        [InlineData(FirstResponderComparison.Above, 5, 5, false)]
        [InlineData(FirstResponderComparison.Above, 4, 5, false)]
        [InlineData(FirstResponderComparison.Below, 0, 1, true)]
        [InlineData(FirstResponderComparison.Below, 1, 1, false)]
        [InlineData(FirstResponderComparison.Below, 2, 1, false)]
        [InlineData(FirstResponderComparison.AtOrAbove, 3, 3, true)]
        [InlineData(FirstResponderComparison.AtOrAbove, 2.999, 3, false)]
        [InlineData(FirstResponderComparison.AtOrBelow, 3, 3, true)]
        [InlineData(FirstResponderComparison.AtOrBelow, 3.001, 3, false)]
        public void AValueIsComparedWithItsThresholdTheWayTheCheckSays(FirstResponderComparison comparison,
            double value, double threshold, bool expected)
        {
            FirstResponderEvaluator.Matches(comparison, value, threshold).Should().Be(expected);
        }

        [Fact]
        public void AValueThatIsNotANumberNeverMatches()
        {
            FirstResponderEvaluator.Matches(FirstResponderComparison.Above, double.NaN, 0).Should().BeFalse();
            FirstResponderEvaluator.Matches(FirstResponderComparison.Below, double.NaN, 0).Should().BeFalse();
            FirstResponderEvaluator.Matches(FirstResponderComparison.Above, 1, double.NaN).Should().BeFalse();
        }

        [Fact]
        public void AnUnknownComparisonNeverMatches()
        {
            FirstResponderEvaluator.Matches((FirstResponderComparison)99, 10, 1).Should().BeFalse();
        }

        [Fact]
        public void AShareIsAPercentageAndIsNotANumberWithoutAWhole()
        {
            FirstResponderEvaluator.Share(1, 4).Should().Be(25);
            double.IsNaN(FirstResponderEvaluator.Share(1, 0)).Should().BeTrue();
            double.IsNaN(FirstResponderEvaluator.Share(null, 4)).Should().BeTrue();
            double.IsNaN(FirstResponderEvaluator.Share(1, null)).Should().BeTrue();
        }
    }
}
