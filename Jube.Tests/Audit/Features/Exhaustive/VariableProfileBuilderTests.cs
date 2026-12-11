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
using Jube.Engine.Exhaustive.Statistics;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Features.Exhaustive
{
    [Trait("Category", "Unit")]
    public sealed class VariableProfileBuilderTests
    {
        [Fact]
        public void TheProfileOfASmallSampleCarriesItsMomentsExtremesAndDistinctCount()
        {
            double[] data = [1, 2, 2, 3, 10];

            var profile = new VariableProfileBuilder(TestLog.NoOp).Build(data, data.Length);

            profile.Mean.Should().BeApproximately(3.6, 1e-9);
            profile.Mode.Should().Be(2);
            profile.Minimum.Should().Be(1);
            profile.Maximum.Should().Be(10);
            profile.DistinctValues.Should().Be(4);
            profile.StandardDeviation.Should().BeApproximately(3.6469, 1e-3);
            profile.Iqr.Should().BeGreaterThan(0);
            profile.Skewness.Should().BeGreaterThan(0);
        }

        [Fact]
        public void AConstantColumnHasNoNanOrInfinityAnywhereInItsProfile()
        {
            double[] data = [5, 5, 5, 5];

            var profile = new VariableProfileBuilder(TestLog.NoOp).Build(data, data.Length);

            profile.Mean.Should().Be(5);
            profile.StandardDeviation.Should().Be(0);
            profile.DistinctValues.Should().Be(1);
            profile.Kurtosis.Should().Be(0);
            profile.Skewness.Should().Be(0);
            profile.Iqr.Should().Be(0);
        }
    }
}
