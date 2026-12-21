/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.Helpers;
using Xunit;

namespace Jube.Test.Engine.Helpers
{
    [Trait("Category", "Unit")]
    public sealed class InterlockedSumTests
    {
        [Fact]
        public void AddsToTheTotal()
        {
            var total = 1.5;

            InterlockedSum.Add(ref total, 2.25);

            total.Should().Be(3.75);
        }

        [Fact]
        public void LosesNoAdditionUnderContention()
        {
            var total = 0d;

            Parallel.For(0, 100_000, _ => InterlockedSum.Add(ref total, 0.5));

            total.Should().Be(50_000);
        }
    }
}
