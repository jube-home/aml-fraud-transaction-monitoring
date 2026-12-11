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
using Jube.Engine.InboundQueue;
using Xunit;

namespace Jube.Test.Audit.Ingestion.InboundQueue
{
    [Trait("Category", "Unit")]
    public sealed class InboundQueueBackoffAuditTests
    {
        [Theory]
        [InlineData(-5, 5)]
        [InlineData(0, 5)]
        [InlineData(1, 5)]
        [InlineData(2, 10)]
        [InlineData(3, 20)]
        [InlineData(4, 40)]
        [InlineData(5, 80)]
        [InlineData(6, 160)]
        [InlineData(7, 300)]
        [InlineData(8, 300)]
        [InlineData(100, 300)]
        [InlineData(int.MaxValue, 300)]
        public void TheBackoffDoublesFromFiveSecondsAndIsCappedAtTheMaximum(int attempts, int expected)
        {
            InboundQueueConsumer.BackoffSeconds(attempts).Should().Be(expected);
        }
    }
}
