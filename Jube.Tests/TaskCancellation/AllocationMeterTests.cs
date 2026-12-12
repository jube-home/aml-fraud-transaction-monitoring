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

using System.Threading.Tasks;
using FluentAssertions;
using Jube.TaskCancellation.TaskHelper;
using Xunit;

namespace Jube.Test.TaskCancellation
{
    [Trait("Category", "Unit")]
    public sealed class AllocationMeterTests
    {
        private const int Block = 1_000_000;

        [Fact]
        public async Task AllocatedBytesFollowsTheFlowAcrossThreadsAsync()
        {
            AllocationMeter.Begin();
            var before = AllocationMeter.AllocatedBytes();

            for (var i = 0; i < 20; i++)
            {
                await Task.Delay(1).ConfigureAwait(false);
                new byte[Block / 20].Should().NotBeNull();
            }

            (AllocationMeter.AllocatedBytes() - before).Should().BeInRange(Block, Block * 2);
        }

        [Fact]
        public async Task AnIsolatedFlowIsNotCountedAgainstItsParentAsync()
        {
            AllocationMeter.Begin();
            var before = AllocationMeter.AllocatedBytes();

            var child = await Task.Run(async () =>
            {
                AllocationMeter.Isolate();
                var start = AllocationMeter.AllocatedBytes();
                await Task.Yield();
                new byte[Block * 4].Should().NotBeNull();

                return AllocationMeter.AllocatedBytes() - start;
            });

            child.Should().BeInRange(Block * 4, Block * 5);
            (AllocationMeter.AllocatedBytes() - before).Should().BeInRange(0, Block);
        }
    }
}