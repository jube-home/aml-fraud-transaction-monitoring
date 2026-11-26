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
using Jube.Service.Query.InboundQueue;
using Xunit;

namespace Jube.Test.InboundQueue
{
    [Trait("Category", "Unit")]
    public sealed class InboundQueueSafeErrorTests
    {
        [Theory]
        [InlineData("ModelNotFound")]
        [InlineData("ModelNotStarted")]
        [InlineData("NoResponse")]
        [InlineData("Cancelled")]
        [InlineData("Gave up after the node stopped while processing it.")]
        public void AKnownReasonCodePassesThrough(string stored)
        {
            InboundQueueAdminService.SafeLastError(stored).Should().Be(stored);
        }

        [Theory]
        [InlineData("Exception InvalidOperationException")]
        [InlineData("Exception NullReferenceException")]
        [InlineData("Exception NpgsqlException")]
        public void AnExceptionReasonNeverReturnsTheExceptionTypeName(string stored)
        {
            InboundQueueAdminService.SafeLastError(stored).Should().Be("Exception");
        }

        [Theory]
        [InlineData("Host=db;Password=hunter22;")]
        [InlineData("SELECT * FROM \"User\"")]
        [InlineData("at /home/x/y.cs:line 3")]
        public void AnyOtherStoredTextIsReturnedAsFailed(string stored)
        {
            InboundQueueAdminService.SafeLastError(stored).Should().Be("Failed");
        }

        [Fact]
        public void NothingStoredStaysNothing()
        {
            InboundQueueAdminService.SafeLastError(null).Should().BeNull();
            InboundQueueAdminService.SafeLastError(string.Empty).Should().BeEmpty();
        }
    }
}
