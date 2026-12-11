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
using Jube.Engine.Exhaustive.Preparation;
using Xunit;

namespace Jube.Test.Audit.Features.Exhaustive
{
    [Trait("Category", "Unit")]
    public sealed class NumericSanitiserTests
    {
        [Theory]
        [InlineData(double.NaN, 0d)]
        [InlineData(double.PositiveInfinity, 0d)]
        [InlineData(double.NegativeInfinity, 0d)]
        [InlineData(double.MaxValue, double.MaxValue)]
        [InlineData(1.5, 1.5)]
        public void NanAndInfinityBecomeZeroAndEveryFiniteValueIsKept(double value, double expected)
        {
            NumericSanitiser.SwapNanInfinityToZero(value).Should().Be(expected);
        }

        [Fact]
        public void NegativeZeroKeepsItsSign()
        {
            double.IsNegative(NumericSanitiser.SwapNanInfinityToZero(-0.0)).Should().BeTrue();
        }
    }
}
