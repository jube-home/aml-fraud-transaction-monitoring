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
    public sealed class DatasetShaperAppendTests
    {
        [Fact]
        public void ExistingRowsComeFirstLabelledZeroThenClassificationRowsLabelledOne()
        {
            double[][] existing = [[1], [2], [3]];
            double[][] classification = [[4], [5]];

            DatasetShaper.Append(existing, classification, out var data, out var outputs);

            data.Should().HaveCount(5);
            data[0].Should().BeSameAs(existing[0]);
            data[2].Should().BeSameAs(existing[2]);
            data[3].Should().BeSameAs(classification[0]);
            data[4].Should().BeSameAs(classification[1]);
            outputs.Should().Equal(0, 0, 0, 1, 1);
        }

        [Fact]
        public void AnEmptyExistingSetYieldsOnlyClassificationRows()
        {
            double[][] classification = [[4], [5]];

            DatasetShaper.Append([], classification, out var data, out var outputs);

            data.Should().Equal(classification);
            outputs.Should().Equal(1, 1);
        }

        [Fact]
        public void TwoEmptySetsYieldEmptyArrays()
        {
            DatasetShaper.Append([], [], out var data, out var outputs);

            data.Should().BeEmpty();
            outputs.Should().BeEmpty();
        }
    }
}